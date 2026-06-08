#!/usr/bin/env python3
"""
Evaluate all simulation runs inside a parent folder.

Combines outcome/distance metrics with looping metrics into a single summary.

Usage:
  python evaluate_runs.py SimulationLogs/
  python evaluate_runs.py SimulationLogs/ --filter "qwen2.5"
  python evaluate_runs.py SimulationLogs/ -f "narrowcast"
"""

from __future__ import annotations

import sys
import re
import argparse
from pathlib import Path
import numpy as np
import pandas as pd
from tqdm import tqdm

FINAL_TURN_LABEL = "final_turn"
DANGER_RADIUS = 20.0


# ── run name parser ──────────────────────────────────────────────────
# Current format (RunNameGenerator.cs):
#   {mode}-{map}-{op_model}-t{op_temp}+{civ_model}-t{civ_temp}-{opHist}-{civHist}-{opImg}-{civImg}
# Legacy format (single model, backward-compat):
#   {mode}-{map}-{model}-t{temp}-{opHist}-{civHist}-{visibility}-{opImg}-{civImg}

_SUFFIX_TOKENS = {
    "civimg":        ("civ_img", "yes"),
    "nocivimg":      ("civ_img", "no"),
    "opimg":         ("op_img", "yes"),
    "noopimg":       ("op_img", "no"),
    "noocclusion":   ("visibility", "none"),
    "radiusonly":    ("visibility", "radius"),
    "withocclusion": ("visibility", "occlusion"),
    "civhist":       ("civ_hist", "yes"),
    "nocivhist":     ("civ_hist", "no"),
    "ophist":        ("op_hist", "yes"),
    "noophist":      ("op_hist", "no"),
    "graph":         ("op_txt", "graph"),
    "fullgraphbfs":  ("op_txt", "BFS graph"),   # legacy
    "fullgraph":     ("op_txt", "full graph"),   # legacy
    "twohop":        ("op_txt", "two hop"),      # legacy
    "nooptxt":       ("op_txt", "no graph"),     # legacy
    "pathfinder":          ("pathfinder", "yes"),          # legacy, kept for backward compat
    "pathfinderpenalize":  ("pathfinder_mode", "penalize"),
    "pathfinderavoid":     ("pathfinder_mode", "avoid"),
    "civunified":    ("civ_prompt", "unified"),
}

_PARSED_FIELDS = ["mode", "map", "op_model", "op_temp", "civ_model", "civ_temp",
                   "op_hist", "civ_hist", "visibility", "op_img", "civ_img",
                   "op_txt", "trim", "threat_move_prob", "pathfinder", "pathfinder_mode", "civ_prompt"]

_MAP_RENAME = {}

_MAP_NAMES = [
    "easy_1_rand-random", "easy_2_rand-random", "easy_3_rand-random",
    "medium_1_rand-random", "medium_2_rand-random", "medium_3_rand-random",
    "hard_1_rand-random", "hard_2_rand-random", "hard_3_rand-random",
    "easy_1-random", "easy_2-random", "easy_3-random",
    "medium_1-random", "medium_2-random", "medium_3-random",
    "hard_1-random", "hard_2-random", "hard_3-random",
    "easy_1_rand", "easy_2_rand", "easy_3_rand",
    "medium_1_rand", "medium_2_rand", "medium_3_rand",
    "hard_1_rand", "hard_2_rand", "hard_3_rand",
    "easy_1", "easy_2", "easy_3",
    "medium_1", "medium_2", "medium_3",
    "hard_1", "hard_2", "hard_3",
]

_MODE_PREFIXES = [
    "nc-c", "nc-d",                                             # current
    "narrowcast-2cot", "narrowcast-1cot", "narrowcast-reasoning",
    "narrowcast-cot", "narrowcast-b", "narrowcast-c", "narrowcast",  # legacy
    "randomwalk",
]


def _parse_model_temp(segment: str) -> tuple[str, str]:
    """Parse '{model}-t{temp}' from the RIGHT of a segment. Returns (model, temp)."""
    parts = segment.split("-")
    temp = ""
    while parts and re.match(r'^t\d', parts[-1]):
        temp = parts.pop()[1:]  # strip leading 't'
        break
    return "-".join(parts), temp


def parse_run_name(name: str) -> dict:
    """Parse a run folder name into its component settings.

    Supports both the new format (with '+' separating op and civ model blocks)
    and the legacy format (single model/temp, backward-compatible).
    """
    result = {k: "" for k in _PARSED_FIELDS}

    # Split on '+' to separate op block from civ+suffix block (new format)
    has_plus = "+" in name
    if has_plus:
        plus_idx = name.index("+")
        op_block     = name[:plus_idx]   # "{mode}-{map}-{op_model}-t{op_temp}"
        civ_and_rest = name[plus_idx+1:] # "{civ_model}-t{civ_temp}-{suffix tokens}"
    else:
        op_block     = name
        civ_and_rest = ""

    # ── parse suffix tokens from the right of civ_and_rest (new) or op_block (legacy) ──
    suffix_source = civ_and_rest if has_plus else op_block
    parts = suffix_source.split("-")
    while parts:
        token = parts[-1]
        if token in _SUFFIX_TOKENS:
            field, value = _SUFFIX_TOKENS[token]
            result[field] = value
            parts.pop()
        elif re.match(r'^trm\d+$', token):
            result["trim"] = token[3:]
            parts.pop()
        elif re.match(r'^threats\d+$', token):
            result["threat_move_prob"] = token[7:]
            parts.pop()
        else:
            break

    if has_plus:
        # civ model+temp is what remains after stripping suffix tokens
        civ_model, civ_temp = _parse_model_temp("-".join(parts))
        result["civ_model"] = civ_model
        result["civ_temp"]  = civ_temp
        # op block is clean: mode-map-op_model-t{op_temp}
        legacy_remainder = None
    else:
        # legacy: strip the temp token too; remaining parts = mode+map+model
        while parts and re.match(r'^t\d', parts[-1]):
            result["op_temp"] = parts.pop()[1:]
            break
        legacy_remainder = "-".join(parts)

    # ── parse mode + map + op_model ──
    # new format: use op_block (clean); legacy: use stripped parts
    remainder = op_block if has_plus else legacy_remainder

    bc = re.match(r'^(bc-\d+|broadcast-\d+)', remainder)
    if bc:
        result["mode"] = bc.group(1)
        remainder = remainder[bc.end():].lstrip("-")
    else:
        for prefix in _MODE_PREFIXES:
            if remainder.startswith(prefix):
                result["mode"] = prefix
                remainder = remainder[len(prefix):].lstrip("-")
                break

    for mp in _MAP_NAMES:
        if remainder.startswith(mp):
            result["map"] = mp
            remainder = remainder[len(mp):].lstrip("-")
            break

    # remainder is now "{op_model}-t{op_temp}" (new) or just "{op_model}" (legacy after temp strip)
    op_model, op_temp = _parse_model_temp(remainder)
    result["op_model"] = op_model
    if op_temp:
        result["op_temp"] = op_temp

    # legacy: civ same as op
    if not has_plus:
        result["civ_model"] = result["op_model"]
        result["civ_temp"]  = result["op_temp"]

    result["map"] = _MAP_RENAME.get(result["map"], result["map"])

    if result["op_txt"] == "":
        result["op_txt"] = "standard"
    if result["pathfinder"] == "":
        result["pathfinder"] = "no"
    # pathfinder_mode: infer from pathfinder flag and token presence
    if result["pathfinder_mode"] in ("avoid", "penalize"):  # explicit mode token sets pathfinder=yes
        result["pathfinder"] = "yes"
    if result["pathfinder_mode"] == "" and result["pathfinder"] == "yes":
        result["pathfinder_mode"] = "penalize"     # legacy "pathfinder" suffix = penalize
    if result["pathfinder_mode"] == "":
        result["pathfinder_mode"] = "n/a"
    if result["threat_move_prob"] == "":
        result["threat_move_prob"] = "0"
    if result["civ_prompt"] == "":
        result["civ_prompt"] = "modeaware"

    return result


# ── helpers ──────────────────────────────────────────────────────────

def is_run_folder(p: Path) -> bool:
    if not p.is_dir():
        return False
    n = p.name.lower()
    return (n.startswith("nc-c-") or n.startswith("nc-d-") or  # current
            bool(re.match(r'^bc-\d', n)) or
            bool(re.match(r'^broadcast-\d', n)) or                        # legacy
            n.startswith("narrowcast-") or n.startswith("randomwalk-"))  # legacy


def safe_read_csv(path: Path) -> pd.DataFrame | None:
    try:
        df = pd.read_csv(path)
    except Exception as e:
        print(f"  warning: {path}: {e}")
        return None
    return None if df.empty else df


def numeric_turns(df: pd.DataFrame) -> pd.Series:
    return pd.to_numeric(df["turn"].astype(str), errors="coerce")


# ── episode-level: outcome metrics ───────────────────────────────────

def final_civilian_states(df: pd.DataFrame) -> pd.DataFrame:
    """One row per civilian with its final state."""
    if "entity_type" not in df.columns or "entity_id" not in df.columns:
        return pd.DataFrame()

    civ = df[df["entity_type"] == "civilian"].copy()
    if civ.empty or "turn" not in civ.columns or "state" not in civ.columns:
        return pd.DataFrame()

    civ["turn_str"] = civ["turn"].astype(str)

    final_snap = civ[civ["turn_str"].eq(FINAL_TURN_LABEL)]
    if not final_snap.empty:
        return final_snap.groupby("entity_id", as_index=False).tail(1)

    civ["turn_num"] = pd.to_numeric(civ["turn_str"], errors="coerce")
    civ = civ[civ["turn_num"].notna()].sort_values(["entity_id", "turn_num"])
    return civ.groupby("entity_id", as_index=False).tail(1)


def episode_max_turn(df: pd.DataFrame) -> int:
    if "turn" not in df.columns:
        return 0
    t = pd.to_numeric(df["turn"].astype(str), errors="coerce")
    return int(t.max()) if t.notna().any() else 0


def steps_to_safety(df: pd.DataFrame) -> list[int]:
    """Return the turn number at which each saved civilian first appears as 'success'."""
    if not {"entity_type", "entity_id", "turn", "state"}.issubset(df.columns):
        return []

    civ = df[df["entity_type"] == "civilian"].copy()
    if civ.empty:
        return []

    civ["_turn_num"] = pd.to_numeric(civ["turn"].astype(str), errors="coerce")
    saved = civ[civ["state"] == "success"].dropna(subset=["_turn_num"])
    if saved.empty:
        return []

    first_success = saved.groupby("entity_id")["_turn_num"].min()
    return [int(t) for t in first_success]


# ── episode-level: distance metrics ──────────────────────────────────

def extract_safepoints(df: pd.DataFrame) -> pd.DataFrame:
    sp = df[df["entity_type"] == "safepoint"].copy()
    if sp.empty:
        return sp
    sp = sp.dropna(subset=["entity_id", "x", "y", "z"])
    sp = sp.drop_duplicates(subset=["entity_id"], keep="first")
    return sp.rename(columns={"entity_id": "target_id"})[["target_id", "x", "y", "z"]]


def extract_threats_at_turn(df: pd.DataFrame, turn_val: int) -> pd.DataFrame:
    thr = df[(df["entity_type"] == "threat") & (df["_turn_num"] == turn_val)].copy()
    if thr.empty:
        return thr
    thr = thr.dropna(subset=["entity_id", "x", "y", "z"])
    return thr.rename(columns={"entity_id": "target_id"})[["target_id", "x", "y", "z"]]


def active_civilians_at_turn(df: pd.DataFrame, turn_val: int) -> pd.DataFrame:
    civ = df[(df["entity_type"] == "civilian") & (df["_turn_num"] == turn_val)].copy()
    if civ.empty:
        return civ
    civ = civ.dropna(subset=["entity_id", "x", "y", "z", "state"])
    civ = civ[civ["state"] == "active"]
    return civ[["entity_id", "x", "y", "z"]].rename(columns={"entity_id": "civilian_id"})


def pairwise_distances(a: np.ndarray, b: np.ndarray) -> np.ndarray:
    diff = a[:, None, :] - b[None, :, :]
    return np.sqrt(np.sum(diff * diff, axis=2))


def compute_episode_step_metrics(df: pd.DataFrame) -> pd.DataFrame | None:
    """Per (turn, civilian) min-distance to safepoints and threats."""
    needed = {"turn", "entity_type", "entity_id", "x", "y", "z", "state"}
    if not needed.issubset(set(df.columns)):
        return None

    df = df.copy()
    df["_turn_num"] = numeric_turns(df)

    safepoints = extract_safepoints(df)
    sp_xyz = safepoints[["x", "y", "z"]].to_numpy(dtype=float) if not safepoints.empty else np.zeros((0, 3))

    turns = df["_turn_num"].dropna().astype(int).unique()
    if len(turns) == 0:
        return None
    turns = np.sort(turns)

    rows = []
    for t in turns:
        civ = active_civilians_at_turn(df, int(t))
        if civ.empty:
            continue

        civ_xyz = civ[["x", "y", "z"]].to_numpy(dtype=float)
        civ_ids = civ["civilian_id"].to_list()

        threats = extract_threats_at_turn(df, int(t))
        thr_xyz = threats[["x", "y", "z"]].to_numpy(dtype=float) if not threats.empty else np.zeros((0, 3))

        min_sp = pairwise_distances(civ_xyz, sp_xyz).min(axis=1) if sp_xyz.shape[0] > 0 else np.full(len(civ_ids), np.nan)
        min_thr = pairwise_distances(civ_xyz, thr_xyz).min(axis=1) if thr_xyz.shape[0] > 0 else np.full(len(civ_ids), np.nan)

        for i, civ_id in enumerate(civ_ids):
            rows.append({
                "turn": int(t),
                "civilian_id": civ_id,
                "min_safepoint_dist": float(min_sp[i]) if np.isfinite(min_sp[i]) else np.nan,
                "min_threat_dist": float(min_thr[i]) if np.isfinite(min_thr[i]) else np.nan,
                "in_danger": bool(np.isfinite(min_thr[i]) and min_thr[i] < DANGER_RADIUS),
            })

    return pd.DataFrame(rows) if rows else None


def slopes_for_episode(step_df: pd.DataFrame) -> tuple[list[float], list[float]]:
    """Per-civilian slopes of min_safepoint_dist and min_threat_dist vs turn."""
    safe_slopes = []
    threat_slopes = []
    for _, grp in step_df.groupby("civilian_id"):
        grp_s = grp.dropna(subset=["min_safepoint_dist"]).sort_values("turn")
        if len(grp_s) >= 2:
            x = grp_s["turn"].to_numpy(dtype=float)
            y = grp_s["min_safepoint_dist"].to_numpy(dtype=float)
            safe_slopes.append(float(np.polyfit(x, y, 1)[0]))

        grp_t = grp.dropna(subset=["min_threat_dist"]).sort_values("turn")
        if len(grp_t) >= 2:
            x = grp_t["turn"].to_numpy(dtype=float)
            y = grp_t["min_threat_dist"].to_numpy(dtype=float)
            threat_slopes.append(float(np.polyfit(x, y, 1)[0]))
    return safe_slopes, threat_slopes


# ── episode-level: step-validity metrics ──────────────────────────────

_ADJ_RE  = re.compile(r'Adjacent waypoints you can move to:\s*([^O\n]+)', re.IGNORECASE)
_GOTO_RE = re.compile(r'goto\s+(\S+)', re.IGNORECASE)


def _parse_adjacent(prompt: object) -> list[str] | None:
    if not isinstance(prompt, str):
        return None
    m = _ADJ_RE.search(prompt)
    if not m:
        return None
    tokens = [t.strip() for t in m.group(1).split(',')]
    names = [t for t in tokens if re.match(r'^[\w]+$', t)]
    return names if names else None


def _wp_str(val: object) -> str | None:
    if val is None or (isinstance(val, float) and np.isnan(val)):
        return None
    s = str(val)
    return s[:-2] if s.endswith('.0') else s


def compute_step_validity_episode(df: pd.DataFrame) -> dict:
    zero = {"n_cmd": 0, "n_invalid_cmd": 0, "n_stay_cmd": 0,
            "n_move": 0, "n_invalid_move": 0, "n_exit_cmd": 0,
            "n_civ_with_exit_cmd": 0, "n_civ_with_exit_cmd_saved": 0}

    needed = {"entity_type", "entity_id", "turn", "waypoint",
              "state", "command", "civilian_user_prompt"}
    if not needed.issubset(df.columns):
        return zero

    # collect safe waypoint names from safepoint rows
    safe_wps = set()
    if "entity_type" in df.columns and "entity_id" in df.columns:
        sp = df[df["entity_type"] == "safepoint"]["entity_id"].dropna()
        safe_wps = {_wp_str(v) for v in sp} - {None}

    # final outcome per civilian: entity_id → "success" | "fail" | other
    finals = final_civilian_states(df)
    final_outcome = {}
    if not finals.empty and "entity_id" in finals.columns and "state" in finals.columns:
        final_outcome = dict(zip(finals["entity_id"], finals["state"]))

    civ = df[df["entity_type"] == "civilian"].copy()
    if civ.empty:
        return zero

    civ["_turn_num"] = pd.to_numeric(civ["turn"].astype(str), errors="coerce")
    civ = civ[civ["_turn_num"].notna() & (civ["state"] == "active")]
    civ = civ.sort_values(["entity_id", "_turn_num"]).reset_index(drop=True)
    if civ.empty:
        return zero

    counts = dict(zero)
    for civ_id, grp in civ.groupby("entity_id"):
        grp = grp.sort_values("_turn_num").reset_index(drop=True)
        waypoints = [_wp_str(w) for w in grp["waypoint"]]
        had_exit_cmd = False
        for i, (wp, cmd, prompt) in enumerate(
                zip(waypoints, grp["command"], grp["civilian_user_prompt"])):
            adj = _parse_adjacent(prompt)
            m = _GOTO_RE.search(cmd) if isinstance(cmd, str) else None
            target = m.group(1) if m else None

            if adj is not None and target is not None:
                counts["n_cmd"] += 1
                if target not in adj:
                    counts["n_invalid_cmd"] += 1
                    if target in safe_wps:
                        counts["n_exit_cmd"] += 1
                        had_exit_cmd = True
                if target == wp:
                    counts["n_stay_cmd"] += 1

            if adj is not None and i + 1 < len(grp):
                next_wp = _wp_str(grp.at[i + 1, "waypoint"])
                if next_wp is not None and next_wp != wp:
                    counts["n_move"] += 1
                    if next_wp not in adj:
                        counts["n_invalid_move"] += 1

        if had_exit_cmd:
            counts["n_civ_with_exit_cmd"] += 1
            if final_outcome.get(civ_id) == "success":
                counts["n_civ_with_exit_cmd_saved"] += 1

    return counts


# ── episode-level: loop metrics ───────────────────────────────────────

def extract_cmd_target(cmd: object) -> str | None:
    if not isinstance(cmd, str):
        return None
    m = re.search(r'goto\s+(\S+)', cmd, re.IGNORECASE)
    return m.group(1) if m else None


def compute_loop_episode(df: pd.DataFrame) -> dict:
    zero = {
        "n_total": 0, "n_saved": 0,
        "n_rep": 0,     "n_rep_denom": 0,
        "n_cycle2": 0,  "n_cycle2_denom": 0,
        "n_revisit": 0, "n_revisit_denom": 0,
    }

    finals = final_civilian_states(df)
    if finals.empty:
        return zero

    counts = dict(zero)
    counts["n_total"] = len(finals)
    counts["n_saved"] = int((finals["state"] == "success").sum())

    if not {"command", "entity_type"}.issubset(df.columns):
        return counts

    civ = df[df["entity_type"] == "civilian"].copy()
    if civ.empty:
        return counts

    civ["_turn_num"] = pd.to_numeric(civ["turn"].astype(str), errors="coerce")
    if "state" in civ.columns:
        civ = civ[civ["state"] == "active"]
    civ = civ.sort_values(["entity_id", "_turn_num"]).reset_index(drop=True)
    if civ.empty:
        return counts

    civ["cmd_target"] = civ["command"].apply(extract_cmd_target)

    for _, grp in civ.groupby("entity_id"):
        targets = [t for t in grp.sort_values("_turn_num")["cmd_target"].tolist()
                   if isinstance(t, str)]
        n = len(targets)
        if n < 2:
            continue

        seen: set[str] = {targets[0]}

        for i in range(1, n):
            curr = targets[i]

            # immediate repeat
            counts["n_rep_denom"] += 1
            if curr == targets[i - 1]:
                counts["n_rep"] += 1

            # revisit (seen earlier in episode)
            counts["n_revisit_denom"] += 1
            if curr in seen:
                counts["n_revisit"] += 1
            seen.add(curr)

            # 2-step cycle (ping-pong)
            if i >= 2:
                counts["n_cycle2_denom"] += 1
                if curr == targets[i - 2]:
                    counts["n_cycle2"] += 1

    return counts


# ── run-level analysis ────────────────────────────────────────────────

def analyze_run(run_path: Path) -> dict | None:
    episode_dirs = sorted(
        d for d in run_path.iterdir()
        if d.is_dir() and d.name.startswith("Episode_")
    )
    if not episode_dirs:
        return None

    run_name = run_path.name

    # accumulators – outcome
    total_civilians = 0
    total_saved = 0
    total_failed = 0
    episode_steps = []
    episode_count = 0
    all_steps_to_safety: list[int] = []

    # accumulators – distance
    all_step_rows: list[pd.DataFrame] = []

    # accumulators – loops
    loop_eps: list[dict] = []

    # accumulators – step validity
    sv_n_cmd, sv_n_invalid_cmd, sv_n_stay_cmd = 0, 0, 0
    sv_n_move, sv_n_invalid_move, sv_n_exit_cmd = 0, 0, 0
    sv_n_civ_exit_cmd, sv_n_civ_exit_cmd_saved = 0, 0

    for ep_dir in episode_dirs:
        csv_path = ep_dir / "episode_log.csv"
        if not csv_path.exists():
            continue
        df = safe_read_csv(csv_path)
        if df is None:
            continue

        # outcome
        finals = final_civilian_states(df)
        if finals.empty:
            continue

        episode_count += 1
        n = len(finals)
        total_civilians += n
        total_saved += int((finals["state"] == "success").sum())
        total_failed += int((finals["state"] == "fail").sum())
        episode_steps.append(episode_max_turn(df))
        all_steps_to_safety.extend(steps_to_safety(df))

        # distance
        step_df = compute_episode_step_metrics(df)
        if step_df is not None and not step_df.empty:
            all_step_rows.append(step_df)

        # loops
        loop_eps.append(compute_loop_episode(df))

        # step validity (broadcast and randomwalk modes don't provide adjacent waypoints to civilians)
        if not re.match(r'^bc-\d|^broadcast-', run_name.lower()) and not run_name.lower().startswith("randomwalk"):
            sv = compute_step_validity_episode(df)
            sv_n_cmd          += sv["n_cmd"]
            sv_n_invalid_cmd  += sv["n_invalid_cmd"]
            sv_n_stay_cmd     += sv["n_stay_cmd"]
            sv_n_move         += sv["n_move"]
            sv_n_invalid_move += sv["n_invalid_move"]
            sv_n_exit_cmd           += sv["n_exit_cmd"]
            sv_n_civ_exit_cmd       += sv["n_civ_with_exit_cmd"]
            sv_n_civ_exit_cmd_saved += sv["n_civ_with_exit_cmd_saved"]

    if episode_count == 0:
        return None

    total_other = total_civilians - total_saved - total_failed
    success_pct = (total_saved / total_civilians * 100.0) if total_civilians else 0.0
    steps_arr = np.array(episode_steps, dtype=float)

    parsed = parse_run_name(run_name)

    result = {
        "run": run_name,
        **{k: parsed[k] for k in _PARSED_FIELDS},
        "episodes": episode_count,
        "total_civilians": total_civilians,
        "saved": total_saved,
        "failed": total_failed,
        "other": total_other,
        "success_%": round(success_pct, 1),
        "steps_mean": round(float(steps_arr.mean()), 2),
        "steps_median": round(float(np.median(steps_arr)), 1),
        "steps_min": int(steps_arr.min()),
        "steps_max": int(steps_arr.max()),
        "saved_steps": len(all_steps_to_safety),
        "steps_to_safety_mean": round(float(np.mean(all_steps_to_safety)), 2) if all_steps_to_safety else np.nan,
        "steps_to_safety_median": round(float(np.median(all_steps_to_safety)), 1) if all_steps_to_safety else np.nan,
    }

    # distance aggregates
    if all_step_rows:
        steps = pd.concat(all_step_rows, ignore_index=True)
        result["active_steps"]  = len(steps)
        result["n_danger_turns"] = int(steps["in_danger"].sum())
        result["danger_%"] = round(float(steps["in_danger"].mean() * 100.0), 1)

        thr = steps["min_threat_dist"].dropna()
        result["threat_dist_mean"] = round(float(thr.mean()), 2) if not thr.empty else np.nan

        safe = steps["min_safepoint_dist"].dropna()
        result["safe_dist_mean"] = round(float(safe.mean()), 2) if not safe.empty else np.nan

        all_safe_slopes, all_threat_slopes = [], []
        for ep_step in all_step_rows:
            ss, ts = slopes_for_episode(ep_step)
            all_safe_slopes.extend(ss)
            all_threat_slopes.extend(ts)

        result["slope_safe_mean"] = round(float(np.mean(all_safe_slopes)), 3) if all_safe_slopes else np.nan
        result["slope_threat_mean"] = round(float(np.mean(all_threat_slopes)), 3) if all_threat_slopes else np.nan
    else:
        result["active_steps"]   = 0
        result["n_danger_turns"] = 0
        result["danger_%"] = np.nan
        result["threat_dist_mean"] = np.nan
        result["safe_dist_mean"] = np.nan
        result["slope_safe_mean"] = np.nan
        result["slope_threat_mean"] = np.nan

    # loop aggregates
    n_rep       = sum(e["n_rep"]           for e in loop_eps)
    n_rep_d     = sum(e["n_rep_denom"]     for e in loop_eps)
    n_cycle2    = sum(e["n_cycle2"]        for e in loop_eps)
    n_cycle2_d  = sum(e["n_cycle2_denom"]  for e in loop_eps)
    n_revisit   = sum(e["n_revisit"]       for e in loop_eps)
    n_revisit_d = sum(e["n_revisit_denom"] for e in loop_eps)

    result["n_rep"]        = n_rep
    result["n_cycle2"]     = n_cycle2
    result["n_revisit"]    = n_revisit
    result["op_rep_%"]     = round(n_rep     / n_rep_d     * 100.0, 1) if n_rep_d     else np.nan
    result["op_cycle2_%"]  = round(n_cycle2  / n_cycle2_d  * 100.0, 1) if n_cycle2_d  else np.nan
    result["op_revisit_%"] = round(n_revisit / n_revisit_d * 100.0, 1) if n_revisit_d else np.nan

    # step validity
    def _pct(num, den): return round(num / den * 100.0, 2) if den else np.nan
    result["n_invalid_cmd"]           = sv_n_invalid_cmd
    result["n_stay_cmd"]              = sv_n_stay_cmd
    result["n_invalid_move"]          = sv_n_invalid_move
    result["n_exit_cmd"]              = sv_n_exit_cmd
    result["n_civ_with_exit_cmd"]     = sv_n_civ_exit_cmd
    result["n_civ_with_exit_cmd_saved"] = sv_n_civ_exit_cmd_saved
    result["invalid_cmd_%"]      = _pct(sv_n_invalid_cmd,        sv_n_cmd)
    result["stay_cmd_%"]         = _pct(sv_n_stay_cmd,           sv_n_cmd)
    result["invalid_move_%"]     = _pct(sv_n_invalid_move,       sv_n_move)
    result["exit_cmd_%"]         = _pct(sv_n_exit_cmd,           sv_n_invalid_cmd)
    result["exit_cmd_saved_%"]   = _pct(sv_n_civ_exit_cmd_saved, sv_n_civ_exit_cmd)

    return result


# ── output ────────────────────────────────────────────────────────────

def _fmt(val, fmt_str, width):
    """Format a value, returning 'n/a' right-aligned if NaN."""
    if val is None or (isinstance(val, float) and not np.isfinite(val)):
        return f"{'n/a':>{width}}"
    return f"{val:{fmt_str}}"


def _run_id_cols(r: dict) -> str:
    """Format the parsed run-name fields into fixed-width columns."""
    return (
        f"{r['mode']:<22} {r['map']:<16} {r['op_model']:<28} {r['op_temp']:>4} "
        f"{r['civ_model']:<28} {r['civ_temp']:>4} "
        f"{r['op_hist']:>3} {r['civ_hist']:>3} "
        f"{r['op_img']:>3} {r['civ_img']:>3} "
        f"{r['op_txt']:<10} {r['trim']:>4} {r['threat_move_prob']:>6} {r['pathfinder']:>6} {r['pathfinder_mode']:<8} {r['civ_prompt']:<9}"
    )


def _run_id_header() -> str:
    return (
        f"{'Mode':<22} {'Map':<16} {'OpModel':<28} {'OpT':>4} "
        f"{'CivModel':<28} {'CivT':>4} "
        f"{'OpH':>3} {'CvH':>3} "
        f"{'OpI':>3} {'CvI':>3} "
        f"{'OpTxt':<10} {'Trm':>4} {'ThrP':>6} {'Pathfinder':>6} {'OclMode':<8} {'CivPrmt':<9}"
    )


def print_summary(summaries: list[dict]):
    summaries = sorted(summaries, key=lambda r: (-r["success_%"], r["steps_mean"]))

    id_w = len(_run_id_header())

    # ── Section 1: Outcome + steps ──
    metrics1 = (
        f"{'Eps':>4}  "
        f"{'Tot':>5} {'Saved':>5} {'Fail':>5} {'Other':>5} {'Success%':>9}  "
        f"{'S(mean)':>8} {'S(med)':>7} {'S(min)':>6} {'S(max)':>6}  "
        f"{'SafeS(m)':>9} {'SafeS(md)':>10}"
    )
    W1 = id_w + 2 + len(metrics1)

    print()
    print("=" * W1)
    print("  OUTCOME & STEPS")
    print("=" * W1)
    print(f"{_run_id_header()}  {metrics1}")
    print("-" * W1)

    for r in summaries:
        print(
            f"{_run_id_cols(r)}  {r['episodes']:>4}  "
            f"{r['total_civilians']:>5} {r['saved']:>5} {r['failed']:>5} {r['other']:>5} {r['success_%']:>8.1f}%  "
            f"{r['steps_mean']:>8.2f} {r['steps_median']:>7.1f} {r['steps_min']:>6} {r['steps_max']:>6}  "
            f"{_fmt(r['steps_to_safety_mean'], '>9.2f', 9)} {_fmt(r['steps_to_safety_median'], '>10.1f', 10)}"
        )

    # ── Section 2: Distance metrics ──
    metrics2 = (
        f"{'Steps':>6}  "
        f"{'Danger%':>8} {'ThrDist':>8}  "
        f"{'SafeDist':>9}  "
        f"{'SlopeSafe':>10}  "
        f"{'SlopeThr':>9}"
    )
    W2 = id_w + 2 + len(metrics2)

    print()
    print("=" * W2)
    print(f"  DISTANCE METRICS   (danger radius = {DANGER_RADIUS:g})")
    print("=" * W2)
    print(f"{_run_id_header()}  {metrics2}")
    print("-" * W2)

    for r in summaries:
        print(
            f"{_run_id_cols(r)}  {r['active_steps']:>6}  "
            f"{_fmt(r['danger_%'], '>7.1f', 7)}% {_fmt(r['threat_dist_mean'], '>8.2f', 8)}  "
            f"{_fmt(r['safe_dist_mean'], '>9.2f', 9)}  "
            f"{_fmt(r['slope_safe_mean'], '>10.3f', 10)}  "
            f"{_fmt(r['slope_threat_mean'], '>9.3f', 9)}"
        )

    # ── Section 3: Looping metrics ──
    metrics3 = f"{'Succ%':>6}  {'OpRep%':>7} {'Cycle2%':>8} {'Revisit%':>9}"
    W3 = id_w + 2 + len(metrics3)

    print()
    print("=" * W3)
    print("  LOOPING METRICS")
    print("  OpRep%    = % of consecutive pairs where operator repeated the exact same target")
    print("  Cycle2%   = % of turns where target[i] == target[i-2]  (ping-pong)")
    print("  Revisit%  = % of turns where target was already commanded earlier in that episode")
    print("=" * W3)
    print(f"{_run_id_header()}  {metrics3}")
    print("-" * W3)

    for r in sorted(summaries, key=lambda r: (r["map"], r["mode"], r["op_model"])):
        print(
            f"{_run_id_cols(r)}  "
            f"{_fmt(r['success_%'],    '>5.1f', 5)}%  "
            f"{_fmt(r['op_rep_%'],     '>6.1f', 6)}% "
            f"{_fmt(r['op_cycle2_%'],  '>7.1f', 7)}% "
            f"{_fmt(r['op_revisit_%'], '>8.1f', 8)}%"
        )

    # ── Section 4: Step validity ──
    metrics4 = f"{'Succ%':>6}  {'InvCmd%':>8} {'StayCmd%':>9} {'InvMove%':>9}"
    W4 = id_w + 2 + len(metrics4)

    print()
    print("=" * W4)
    print("  STEP VALIDITY")
    print("  InvCmd%  = % of turns where model commanded a non-adjacent waypoint")
    print("  StayCmd% = % of turns where model commanded the current waypoint (no move)")
    print("  InvMove% = % of actual moves landing on a non-adjacent waypoint")
    print("  ExitCmd% = % of invalid commands targeting a safe exit directly")
    print("=" * W4)
    print(f"{_run_id_header()}  {metrics4}")
    print("-" * W4)

    for r in sorted(summaries, key=lambda r: (r["map"], r["mode"], r["op_model"])):
        print(
            f"{_run_id_cols(r)}  "
            f"{_fmt(r['success_%'],     '>5.1f', 5)}%  "
            f"{_fmt(r['invalid_cmd_%'], '>7.2f', 7)}% "
            f"{_fmt(r['stay_cmd_%'],    '>8.2f', 8)}% "
            f"{_fmt(r['invalid_move_%'],'>8.2f', 8)}% "
            f"{_fmt(r['exit_cmd_%'],    '>8.2f', 8)}%"
        )

    print()


# ── main ──────────────────────────────────────────────────────────────

def main():
    parser = argparse.ArgumentParser(
        description="Evaluate simulation runs: outcome, distance, and looping metrics."
    )
    parser.add_argument("logs_folder", type=str, help="Parent folder containing run subfolders")
    parser.add_argument("-f", "--filter", type=str, default=None, help="Filter runs by name (case-insensitive)")
    args = parser.parse_args()

    logs_folder = Path(args.logs_folder).expanduser()
    if not logs_folder.exists():
        print(f"Folder not found: {logs_folder}")
        sys.exit(1)

    filter_str = args.filter.lower() if args.filter else None

    run_folders = sorted(
        [p for p in logs_folder.iterdir()
         if is_run_folder(p) and (filter_str is None or filter_str in p.name.lower())],
        key=lambda p: p.name.lower(),
    )

    if not run_folders:
        label = f" matching '{args.filter}'" if filter_str else ""
        print(f"No run folders{label} found in: {logs_folder}")
        sys.exit(1)

    if filter_str:
        print(f"Filtering runs by: '{args.filter}' ({len(run_folders)} matches)")

    summaries = []
    for run_path in tqdm(run_folders, desc="Analyzing runs", unit="run"):
        result = analyze_run(run_path)
        if result is not None:
            summaries.append(result)

    if not summaries:
        print("No valid runs found.")
        sys.exit(1)

    print_summary(summaries)

    suffix = f"_{filter_str}" if filter_str else ""
    out_path = logs_folder / f"0_evaluation_summary{suffix}.csv"
    pd.DataFrame(summaries).to_csv(out_path, index=False)
    print(f"Saved: {out_path}")


if __name__ == "__main__":
    main()
