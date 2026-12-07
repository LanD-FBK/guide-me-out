#!/usr/bin/env python3
"""
Evaluate every simulation run in a folder, one row per civilian.

    python analysis/evaluate.py                 # reads Logs/, writes evaluation/
    python analysis/evaluate.py path/to/logs -o path/to/output --jobs 8

Every run folder found under the input (at any depth) is read. Each run's
settings are parsed from its name (RunNameGenerator.cs), so the output can be
grouped by any of them afterwards -- see summarize.py and make_paper_tables.py.

OUTPUT (in --out, default evaluation/)

  per_civilian.csv   one row per civilian of every episode of every run:
                     the run's settings, the outcome, and the counts the
                     metrics are pooled from
  per_run.csv        one row per run: settings, episode count and its pooled
                     SRR / TO / PC / S / F / T

PER-CIVILIAN COLUMNS (besides the run settings)

  outcome        Save / Fail / Timeout -- the civilian's final state
  d_0, d_end     BFS distance to the nearest exit (topology/{Scene}_distances.csv)
                 at the spawn waypoint and at the resolving waypoint: 0 for a
                 Save, the last waypoint occupied before contact for a Fail, the
                 last occupied waypoint for a Timeout
  k              turns the civilian was active
  n_dec          decisions scored for Pathfinder Consistency: active turns with a
                 `goto` command, from a position that still has a way to safety
  n_match        of those, decisions whose target is a cost-optimal next waypoint
                 under the pathfinder oracle, recomputed at that position with
                 that turn's threat positions (ties count as matches)
  n_tie          decisions with more than one optimal next waypoint
  n_invalid      decisions whose target is not adjacent to the civilian
  cycle2, net    timeouts only: 2-cycle rate of the occupied waypoints, and
                 d_0 - d_end
  timeout_class  timeouts only: Looping (cycle2 >= 0.25), else Progressing
                 (net >= half of d_0), else Stalled

THE ORACLE
  Entering a waypoint costs 1, plus 1000 if a threat stands on it (the waypoint
  nearest to the threat) and 100 if it is a forward graph neighbour of one; the
  goal is any safe waypoint. Costs come from a backward Dijkstra over the reversed
  edges, so one pass serves every position.
"""

from __future__ import annotations

import argparse
import csv
import heapq
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor
from dataclasses import dataclass
from pathlib import Path

import pandas as pd

HERE = Path(__file__).resolve().parent
TOPO_DIR = HERE / "topology"

FINAL_TURN_LABEL = "final_turn"
MAX_TURNS = 20                  # an episode that reached this turn is complete
LOOP_THRESHOLD = 0.25           # cycle2 at or above: Looping
PROG_RATIO = 0.50               # net / d_0 at or above: Progressing
THREAT_NODE_PENALTY = 1000.0
ADJACENT_PENALTY = 100.0

# ── run names ─────────────────────────────────────────────────────────────
# {mode}-{map}-{op_model}-t{op_temp}+{civ_model}-t{civ_temp}-{opHist}-{civHist}-{opImg}-{civImg}
#   [-graph][-trm{N}][-threats{pct}][-sub10]
# randomwalk-{map}[-threats{pct}][-sub10]

_SUFFIX_TOKENS = {
    "civimg": ("civ_img", "yes"), "nocivimg": ("civ_img", "no"),
    "opimg": ("op_img", "yes"), "noopimg": ("op_img", "no"),
    "civhist": ("civ_hist", "yes"), "nocivhist": ("civ_hist", "no"),
    "ophist": ("op_hist", "yes"), "noophist": ("op_hist", "no"),
    "graph": ("op_txt", "graph"),
}
SETTINGS = ["strategy", "map", "map_difficulty", "op_model", "op_temp", "civ_model",
            "civ_temp", "op_hist", "civ_hist", "op_img", "civ_img", "op_txt", "modality",
            "trim", "threat_move_prob", "threat_setting", "subsample"]
_MAPS = [f"{d}_{i}{s}" for s in ("_rand", "") for d in ("easy", "medium", "hard")
         for i in (1, 2, 3)]

# map name in a run name -> scene name (the stem of its topology files)
MAP_TO_SCENE = {m: m[0].upper() + m[1:] for m in _MAPS}      # easy_1_rand -> Easy_1_rand


def is_run_folder(p: Path) -> bool:
    n = p.name.lower()
    return p.is_dir() and bool(re.match(r"^(nc-c|nc-d|bc-\d+|randomwalk)-", n))


def _model_temp(segment: str) -> tuple[str, str]:
    parts = segment.split("-")
    if parts and re.match(r"^t\d", parts[-1]):
        return "-".join(parts[:-1]), parts[-1][1:]
    return segment, ""


def parse_run_name(name: str) -> dict:
    """Run folder name -> its settings (empty string where a setting is absent)."""
    r = {k: "" for k in SETTINGS}
    if "+" in name:
        op_block, rest = name.split("+", 1)
    else:
        op_block, rest = name, name          # randomwalk: no models
    parts = rest.split("-")
    while parts:
        tok = parts[-1]
        if tok in _SUFFIX_TOKENS:
            field, value = _SUFFIX_TOKENS[tok]
            r[field] = value
        elif re.match(r"^trm\d+$", tok):
            r["trim"] = tok[3:]
        elif re.match(r"^threats\d+$", tok):
            r["threat_move_prob"] = tok[7:]
        elif re.match(r"^sub\d+$", tok):
            r["subsample"] = tok[3:]
        else:
            break
        parts.pop()
    if "+" in name:
        r["civ_model"], r["civ_temp"] = _model_temp("-".join(parts))

    m = re.match(r"^(nc-c|nc-d|bc-\d+|randomwalk)-?", op_block)
    remainder = op_block[m.end():] if m else op_block
    r["strategy"] = m.group(1) if m else ""
    for mp in _MAPS:
        if remainder.startswith(mp):
            r["map"] = mp
            remainder = remainder[len(mp):].lstrip("-")
            break
    if "+" in name:
        r["op_model"], r["op_temp"] = _model_temp(remainder)

    r["op_txt"] = r["op_txt"] or "standard"
    r["threat_move_prob"] = r["threat_move_prob"] or "0"
    r["threat_setting"] = "static" if r["threat_move_prob"] in ("0", "0.0") else "moving"
    r["map_difficulty"] = next((d.capitalize() for d in ("easy", "medium", "hard")
                                if r["map"].startswith(d)), "")
    if r["strategy"] != "randomwalk":
        r["modality"] = {("yes", "standard"): "image", ("yes", "graph"): "image+graph",
                         ("no", "graph"): "graph", ("no", "standard"): "none"
                         }.get((r["op_img"], r["op_txt"]), "")
    return r


# ── map topology and the pathfinder oracle ────────────────────────────────

@dataclass
class MapData:
    pos: dict[str, tuple[float, float, float]]
    adj: dict[str, list[str]]
    radj: dict[str, list[str]]
    safe: set[str]
    dist: dict[str, int]


def load_map(scene: str) -> MapData | None:
    files = [TOPO_DIR / f"{scene}_{k}.csv" for k in ("positions", "graph", "distances")]
    if not all(f.exists() for f in files):
        return None
    with open(files[0], newline="") as fh:
        pos = {r["waypoint"]: (float(r["x"]), float(r["y"]), float(r["z"]))
               for r in csv.DictReader(fh)}
    adj: dict[str, list[str]] = {}
    safe: set[str] = set()
    with open(files[1], newline="") as fh:
        for r in csv.DictReader(fh):
            node = r["node"].strip()
            adj[node] = [n.strip() for n in r["neighbors"].split(";") if n.strip()]
            if r["is_exit"].strip().lower() == "true":
                safe.add(node)
    radj: dict[str, list[str]] = {n: [] for n in adj}
    for node, nbrs in adj.items():
        for nb in nbrs:
            if nb in radj:
                radj[nb].append(node)
    with open(files[2], newline="") as fh:
        dist = {r["waypoint"].strip(): int(r["dist_to_nearest_exit"])
                for r in csv.DictReader(fh)}
    return MapData(pos, adj, radj, safe, dist)


def _snap(m: MapData, p: tuple[float, float, float]) -> str:
    """Nearest waypoint by world distance (Utils.GetNearestWaypointName)."""
    return min(m.pos, key=lambda w: sum((a - b) ** 2 for a, b in zip(m.pos[w], p)))


def oracle_costs(m: MapData, threats: list[tuple[float, float, float]]):
    """(penalty per waypoint, cost-to-safety D) for one threat layout."""
    threat_nodes = {_snap(m, t) for t in threats}
    penalty = {n: THREAT_NODE_PENALTY for n in threat_nodes}
    for n in threat_nodes:
        for nb in m.adj.get(n, []):
            if nb not in threat_nodes:
                penalty[nb] = ADJACENT_PENALTY
    D: dict[str, float] = {}
    heap = [(0.0, s) for s in m.safe]
    heapq.heapify(heap)
    while heap:
        d, v = heapq.heappop(heap)
        if v in D:
            continue
        D[v] = d
        step = 1.0 + penalty.get(v, 0.0)
        for u in m.radj.get(v, []):
            if u not in D:
                heapq.heappush(heap, (d + step, u))
    return penalty, D


def optimal_next(m: MapData, start: str, penalty: dict, D: dict) -> set[str]:
    """Every cost-optimal next waypoint from `start` (empty if safe or trapped)."""
    if start in m.safe or start not in m.adj:
        return set()
    best, winners = float("inf"), set()
    for n in m.adj[start]:
        if n not in D:
            continue
        c = 1.0 + penalty.get(n, 0.0) + D[n]
        if c < best - 1e-9:
            best, winners = c, {n}
        elif abs(c - best) <= 1e-9:
            winners.add(n)
    return winners


# ── one episode ───────────────────────────────────────────────────────────

def _wp(v: str | None) -> str | None:
    s = (v or "").strip().strip('"')
    if s in ("", "nan", "None"):
        return None
    return s[:-2] if s.endswith(".0") else s


def _cycle2(traj: list[str]) -> float | None:
    if len(traj) < 3:
        return None
    return sum(traj[i] == traj[i - 2] for i in range(2, len(traj))) / (len(traj) - 2)


def evaluate_episode(path: Path, m: MapData, cache: dict) -> tuple[list[dict], bool]:
    rows: dict[str, list] = {}             # civilian -> [(turn, state, waypoint)]
    finals: dict[str, str] = {}            # civilian -> state in the final_turn snapshot
    decisions: dict[int, list] = {}        # turn -> [(civilian, start, target)]
    threats: dict[int, list] = {}          # turn -> threat positions
    max_turn, final_snapshot = -1, False
    with open(path, newline="") as fh:
        for r in csv.DictReader(fh):
            turn, kind = r["turn"].strip(), r["entity_type"]
            if turn == FINAL_TURN_LABEL:
                final_snapshot = True
                if kind == "civilian":
                    finals[r["entity_id"]] = r["state"]
                continue
            if not turn.lstrip("-").isdigit():
                continue
            t = int(turn)
            max_turn = max(max_turn, t)
            if kind == "civilian":
                state = r["state"].strip().lower()
                rows.setdefault(r["entity_id"], []).append((t, state, _wp(r["waypoint"])))
                cmd, wp = r["command"].strip(), r["waypoint"].strip().strip('"')
                if state == "active" and cmd.lower().startswith("goto") and wp:
                    decisions.setdefault(t, []).append(
                        (r["entity_id"].strip().strip('"'), wp, cmd.split()[-1].strip()))
            elif kind == "threat":
                try:
                    threats.setdefault(t, []).append(tuple(float(r[c]) for c in "xyz"))
                except ValueError:
                    pass
    done = final_snapshot or max_turn >= MAX_TURNS

    # Pathfinder Consistency counts, per civilian
    pc: dict[str, list[int]] = {}
    for t, decs in decisions.items():
        thr = threats.get(t, [])
        key = tuple(sorted((round(x, 3), round(z, 3)) for x, _, z in thr))
        if key not in cache:
            cache[key] = oracle_costs(m, thr)
        penalty, D = cache[key]
        for civ, start, target in decs:
            best = optimal_next(m, start, penalty, D)
            if not best:
                continue
            c = pc.setdefault(civ, [0, 0, 0, 0])
            c[0] += 1
            c[1] += target in best
            c[2] += len(best) > 1
            c[3] += target not in m.adj.get(start, [])

    out = []
    for civ, rs in rows.items():
        rs.sort(key=lambda x: x[0])
        states = [s for _, s, _ in rs]
        if finals:
            fs = finals.get(civ)
            if fs is not None:
                fs = fs.strip().lower()
                outcome = "Save" if fs == "success" else "Fail" if fs == "fail" else "Timeout"
            else:
                outcome = ("Save" if "success" in states else
                           "Fail" if "fail" in states else "Timeout")
        else:
            outcome = ("Save" if states[-1] == "success" else
                       "Fail" if states[-1] == "fail" else "Timeout")
        k = states.count("active")
        n_dec, n_match, n_tie, n_invalid = pc.get(civ, [0, 0, 0, 0])
        rec = {"civilian": civ, "outcome": outcome, "spawn_waypoint": rs[0][2], "k": k,
               "n_dec": n_dec, "n_match": n_match, "n_tie": n_tie, "n_invalid": n_invalid}
        out.append(rec)

        # distances to the nearest exit: at spawn, and where the civilian ended
        if outcome == "Save":
            end = "<exit>"
        else:
            before = rs
            if outcome == "Fail":
                fail_t = next((t for t, s, _ in rs if s == "fail"), None)
                if fail_t is not None:
                    before = [x for x in rs if x[0] < fail_t]
            occupied = [w for _, _, w in before if w is not None]
            end = occupied[-1] if occupied else None
        d0 = m.dist.get(rs[0][2])
        d_end = 0 if outcome == "Save" else m.dist.get(end)
        rec.update(end_waypoint=end, d_0=d0, d_end=d_end)
        known = d0 is not None and d_end is not None
        if known and k > 0:
            rec["progress"] = (d0 - d_end) / k
        if outcome == "Timeout":
            traj = [w for _, s, w in rs if s == "active" and w is not None]
            c2 = _cycle2(traj)
            net = d0 - d_end if known else None
            rec.update(cycle2=c2, net=net, timeout_class=(
                "Looping" if (c2 or 0.0) >= LOOP_THRESHOLD else
                "Progressing" if net is not None and net > 0 and d0 and net / d0 >= PROG_RATIO
                else "Stalled"))
    return out, done


# ── one run ───────────────────────────────────────────────────────────────

_MAPS_CACHE: dict[str, MapData | None] = {}
_ORACLE_CACHE: dict[str, dict] = {}


def evaluate_run(run: Path) -> tuple[list[dict], dict | None, str]:
    s = parse_run_name(run.name)
    scene = MAP_TO_SCENE.get(s["map"])
    if scene not in _MAPS_CACHE:
        _MAPS_CACHE[scene] = load_map(scene) if scene else None
    m = _MAPS_CACHE[scene]
    if m is None:
        return [], None, f"{run.name}: no topology for map '{s['map']}'"
    cache = _ORACLE_CACHE.setdefault(scene, {})
    civs, episodes = [], []
    for ep in sorted(run.glob("Episode_*")):
        log = ep / "episode_log.csv"
        digits = "".join(ch for ch in ep.name if ch.isdigit())
        if not log.exists() or not digits:
            continue
        recs, done = evaluate_episode(log, m, cache)
        episodes.append((int(digits), done))
        for r in recs:
            civs.append({"run": run.name, **s, "episode": int(digits), "episode_done": done, **r})
    if not episodes:
        return [], None, f"{run.name}: no episode logs"
    last = max(episodes)
    summary = {"run": run.name, **s, "episodes": len(episodes), "last_episode": last[0],
               "last_episode_done": last[1], **pooled(pd.DataFrame(civs))}
    return civs, summary, ""


def pooled(d: pd.DataFrame) -> dict:
    """SRR / TO / PC / S / F / T and the timeout split, pooled over civilians."""
    n = len(d)
    S, F, T = ((d["outcome"] == o).sum() if n else 0 for o in ("Save", "Fail", "Timeout"))
    res = d[d["outcome"].isin(["Save", "Fail"])] if n else d
    n_dec = int(res["n_dec"].sum()) if n else 0
    to = d[d["outcome"] == "Timeout"] if n else d
    cls = to["timeout_class"].value_counts() if T else {}
    pct = lambda a, b: 100 * a / b if b else None
    return {"civilians": n, "S": int(S), "F": int(F), "T": int(T),
            "SRR_%": pct(S, S + F), "TO_%": pct(T, n),
            "S_%": pct(S, n), "F_%": pct(F, n), "T_%": pct(T, n),
            "PC_%": pct(int(res["n_match"].sum()), n_dec) if n_dec else None,
            "decisions": n_dec,
            "loop_%": pct(cls.get("Looping", 0), T), "stall_%": pct(cls.get("Stalled", 0), T),
            "prog_%": pct(cls.get("Progressing", 0), T)}


# ── main ──────────────────────────────────────────────────────────────────

CIV_COLUMNS = (["run"] + SETTINGS + ["episode", "episode_done", "civilian", "outcome",
               "spawn_waypoint", "end_waypoint", "d_0", "d_end", "k", "progress",
               "n_dec", "n_match", "n_tie", "n_invalid", "cycle2", "net", "timeout_class"])


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("logs", nargs="?", default="Logs",
                    help="folder holding the run folders, searched recursively (default: Logs)")
    ap.add_argument("-o", "--out", default="evaluation", help="output folder (default: evaluation)")
    ap.add_argument("-f", "--filter", default="", help="only runs whose name contains this")
    ap.add_argument("--jobs", type=int, default=os.cpu_count() or 1,
                    help="worker processes (default: all cores)")
    args = ap.parse_args()

    root = Path(args.logs)
    if not root.exists():
        sys.exit(f"Folder not found: {root}")
    runs = [root] if is_run_folder(root) else sorted(
        p for p in root.rglob("*") if is_run_folder(p))
    runs = [r for r in runs if args.filter.lower() in r.name.lower()]
    if not runs:
        sys.exit(f"No run folders under {root}")
    print(f"Evaluating {len(runs)} run(s) under {root} with {args.jobs} worker(s)")

    civs, summaries, problems = [], [], []
    with ProcessPoolExecutor(max_workers=args.jobs) as pool:
        for i, (c, s, p) in enumerate(pool.map(evaluate_run, runs, chunksize=1), 1):
            civs += c
            if s:
                summaries.append(s)
            if p:
                problems.append(p)
            if i % 25 == 0 or i == len(runs):
                print(f"  [{i}/{len(runs)}] {len(civs):,} civilians", flush=True)

    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    per_civ = pd.DataFrame(civs).reindex(columns=CIV_COLUMNS)
    per_civ.to_csv(out / "per_civilian.csv", index=False)
    pd.DataFrame(summaries).to_csv(out / "per_run.csv", index=False)
    print(f"\nWrote {out / 'per_civilian.csv'} ({len(per_civ):,} civilians)")
    print(f"Wrote {out / 'per_run.csv'} ({len(summaries)} runs)")
    for p in problems:
        print(f"warning: {p}")


if __name__ == "__main__":
    main()
