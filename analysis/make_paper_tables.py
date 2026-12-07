#!/usr/bin/env python3
"""
The paper's tables, as LaTeX, from evaluate.py's per_civilian.csv.

    python analysis/make_paper_tables.py                      # evaluation/ -> analysis/tables/
    python analysis/make_paper_tables.py --input other/per_civilian.csv --out-dir somewhere/

WRITES (each only if the runs it needs are present)

  paper_main_tables.tex       SRR / TO / PC: by map difficulty (with the random-walk
                              baseline RW) and by operator input -- static | moving
  paper_outcome_tables.tex    outcome rates S / F / T over the same two views
  paper_gpt_table.tex         GPT-5.4 by map difficulty (with RW), and GPT-5.4 against
                              Gemma and Qwen on the two maps GPT-5.4 ran
  paper_luna_table.tex        GPT-6 Luna operator vs Qwen operator, same Qwen civilian,
                              pooled over all maps -- static | moving
  paper_luna_appendix_tables.tex   the same by map difficulty, and the timeout split

WHICH RUNS FEED WHICH TABLE (selected by the settings in the run names)

  main, outcome   Gemma (G) and Qwen (Q), each as both operator and civilian,
                  NC-C / NC-D / BC-1 / BC-3 / BC-5, the nine *_rand maps.
                  By difficulty: image input. By modality: image / graph / image+graph.
  RW              randomwalk runs on the *_rand maps
  GPT-5.4         GPT-5.4 as operator and civilian, static threats, image input
                  (easy_1 and hard_1); compared with G and Q on those two maps only
  Luna            GPT-6 Luna (high reasoning) operator + Qwen civilian on the
                  10-scenario subsample (-sub10), against the Qwen image runs
                  restricted to the same scenarios (both repetitions of each)

  Every model run uses the paper settings: operator 0.7 / civilian 0.2, operator
  and civilian history, civilian image, no history trim. Runs with other settings
  are ignored here (summarize.py covers any grouping).

METRICS
  SRR  100 * S / (S + F)                  Safe Resolution Rate     higher better
  TO   100 * T / (S + F + T)              Timeout rate             lower better
  PC   % of the decisions of resolved     Pathfinder Consistency   higher better
       civilians on a cost-optimal next waypoint
  S / F / T   shares of all civilians (sum to 100); only S is ranked
  Loop / Stall / Prog   shares of the timeouts; Stall is not ranked

Bold = best in column, underlined = second best, over the strategy rows (the RW
row is never marked). --no-marks emits plain numbers.

The .tex files need booktabs, multirow, subcaption and xcolor/colortbl, and use
the paper's macros \\hStaticTable, \\hMovingTable (corner cells) and, in the Luna
appendix, \\mSRR, \\mTO, \\mPC.
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

import pandas as pd

HERE = Path(__file__).resolve().parent
SUBSAMPLE = HERE / "scenario_subsample10.csv"

ROW_ORDER = [("nc-c", "NC-C"), ("nc-d", "NC-D"),
             ("bc-1", "BC-1"), ("bc-3", "BC-3"), ("bc-5", "BC-5")]
MODELS = [("gemma3_27b", "G"), ("qwen3_vl_30b_instruct_fp8", "Q")]
GPT, LUNA, QWEN = "gpt-5.4", "gpt-6-luna-high", "qwen3_vl_30b_instruct_fp8"
DIFFS = ["Easy", "Medium", "Hard"]
MOD_ORDER = [("graph", "Graph"), ("image", "Image"), ("image+graph", "Image + Graph")]
THREATS = [("static", r"\hStaticTable"), ("moving", r"\hMovingTable")]
GPT_MAPS, GPT_DIFFS = ["easy_1_rand", "hard_1_rand"], ["Easy", "Hard"]
LUNA_MAPS = [f"{d}_{i}" for d in ("easy", "medium", "hard") for i in (1, 2, 3)]

MAIN_METRICS = [("SRR", "srr", "max"), ("TO", "to", "min"), ("PC", "pc", "max")]
OUTCOME_METRICS = [("S", "s", "max"), ("F", "f", None), ("T", "t", None)]
TIMEOUT_METRICS = [("TO", "to", "min"), ("Loop", "loop", "min"),
                   ("Stall", "stall", None), ("Prog", "prog", "max")]

SHADE = r">{\columncolor{gray!20}}c"


# ── data ──────────────────────────────────────────────────────────────────

def load(path: Path) -> pd.DataFrame:
    d = pd.read_csv(path, dtype=str, keep_default_na=False)
    for c in ("episode", "n_dec", "n_match"):
        d[c] = pd.to_numeric(d[c], errors="coerce").fillna(0).astype(int)
    d["episode_done"] = d["episode_done"].str.lower() == "true"
    return d


def paper_runs(d: pd.DataFrame) -> pd.DataFrame:
    """Model runs with the paper settings, on the *_rand maps."""
    return d[(d["op_temp"] == "0.7") & (d["civ_temp"] == "0.2") & (d["op_hist"] == "yes")
             & (d["civ_hist"] == "yes") & (d["civ_img"] == "yes") & (d["trim"] == "")
             & d["map"].str.endswith("_rand")]


def random_walk(d: pd.DataFrame) -> pd.DataFrame:
    return d[(d["strategy"] == "randomwalk") & (d["subsample"] == "")
             & d["map"].str.endswith("_rand")]


def same_model(d: pd.DataFrame, model: str) -> pd.DataFrame:
    return d[(d["op_model"] == model) & (d["civ_model"] == model)]


def _r2(x):
    return None if x is None else round(x, 2)


def rates(g: pd.DataFrame, rounded: bool = True) -> dict:
    """SRR / TO / S / F / T in %, over every civilian of g."""
    n = len(g)
    S, F, T = ((g["outcome"] == o).sum() for o in ("Save", "Fail", "Timeout"))
    r = (lambda x: _r2(x)) if rounded else (lambda x: x)
    return {"srr": r(100 * S / (S + F)) if S + F else None,
            "to": r(100 * T / n) if n else None,
            "s": r(100 * S / n) if n else None, "f": r(100 * F / n) if n else None,
            "t": r(100 * T / n) if n else None, "n": n, "T": int(T)}


def pc(g: pd.DataFrame) -> float | None:
    """Pathfinder Consistency over the decisions of g's resolved civilians."""
    res = g[g["outcome"].isin(["Save", "Fail"])]
    n = res["n_dec"].sum()
    return round(100 * res["n_match"].sum() / n, 2) if n else None


def cells_for(g: pd.DataFrame, row: str, group: str, cells: dict, rounded: bool = True) -> None:
    if not len(g):
        return
    r = rates(g, rounded)
    for k in ("srr", "to", "s", "f", "t"):
        cells[(row, group, k)] = r[k]
    cells[(row, group, "pc")] = pc(g)
    T = r["T"]
    cls = g["timeout_class"].value_counts()
    for k, name in (("loop", "Looping"), ("stall", "Stalled"), ("prog", "Progressing")):
        cells[(row, group, k)] = 100 * cls.get(name, 0) / T if T else None


def strategy_rows() -> list[str]:
    return [f"{slabel}$_{mlabel}$" for _, slabel in ROW_ORDER for _, mlabel in MODELS]


# ── rendering ─────────────────────────────────────────────────────────────

def col_spec(n_groups: int, per_group: int) -> str:
    """Row-label column, then alternating shaded / plain column groups."""
    parts = ["l"]
    for g in range(n_groups):
        cell = SHADE if g % 2 == 0 else "c"
        parts.append("\n  " + (" ".join([cell] * per_group)
                               if cell != "c" else "c" * per_group))
    return "".join(parts) + "\n  "


def tex_row_label(r: str) -> str:
    """NC-C$_G$ (the cells' key) -> NC-C$_{\\text{G}}$ (the paper's style)."""
    return re.sub(r"\$_(\w+)\$", r"$_{\\text{\1}}$", r)


def marks(cells: dict, groups: list[str], rows: list[str], metrics) -> dict:
    """(row, group, key) -> 'bold' | 'under', per column; None-direction columns unmarked."""
    out = {}
    for g in groups:
        for _, key, direction in metrics:
            if direction is None:
                continue
            vals = [(r, cells.get((r, g, key))) for r in rows]
            vals = [(r, float(v)) for r, v in vals if v is not None and v == v]
            if len(vals) < 2:
                continue
            uniq = sorted({v for _, v in vals}, reverse=(direction == "max"))
            best = uniq[0]
            second = uniq[1] if len(uniq) > 1 else None
            for r, v in vals:
                if v == best:
                    out[(r, g, key)] = "bold"
                elif second is not None and v == second:
                    out[(r, g, key)] = "under"
    return out


def _fmt(cells: dict, m: dict, r: str, g: str, key: str) -> str:
    v = cells.get((r, g, key))
    if v is None or v != v:
        return "---"
    s = f"{float(v):.1f}"
    tag = m.get((r, g, key))
    return f"\\textbf{{{s}}}" if tag == "bold" else f"\\underline{{{s}}}" if tag == "under" else s


def _head(groups: list[tuple[str, str]], metrics) -> tuple[str, str, str]:
    n = len(metrics)
    head, rules, sub = [], [], []
    for i, (_, glabel) in enumerate(groups):
        fmt = f"{{{SHADE}}}" if i % 2 == 0 else "{c}"
        head.append(f"  & \\multicolumn{{{n}}}{fmt}{{{glabel}}}")
        a = 2 + i * n
        rules.append(f"\\cmidrule(lr){{{a}-{a + n - 1}}}")
        sub += [lab for lab, _, _ in metrics]
    return "\n".join(head) + r" \\", " ".join(rules), "& " + " & ".join(sub) + r" \\"


def panel(cells: dict, groups: list[tuple[str, str]], rows: list[str], metrics,
          header_macro: str, subcaption: str, label: str, mark: bool,
          wrapper: str = "minipage", extra_rows: list[str] | None = None,
          rule_every: int = len(MODELS)) -> str:
    """One table in the paper's style: half of a minipage pair, or the bare tabular.
    extra_rows (the RW baseline) sit below a rule and are never marked."""
    extra_rows = extra_rows or []
    m = marks(cells, [k for k, _ in groups], rows, metrics) if mark else {}
    head, rules, sub = _head(groups, metrics)
    body = []
    for i, r in enumerate(rows + extra_rows):
        if r in extra_rows:
            if r == extra_rows[0]:
                body.append(r"\midrule")
        elif i and i % rule_every == 0:
            body.append(r"\midrule")
        cs = [_fmt(cells, m, r, g, key) for g, _ in groups for _, key, _ in metrics]
        body.append(f"{tex_row_label(r)} & " + " & ".join(cs) + r" \\")
    table = [r"\resizebox{\linewidth}{!}{%",
             r"\begin{tabular}{" + col_spec(len(groups), len(metrics)) + "}",
             r"\toprule", r"\multirow{2}{*}{" + header_macro + "}", head, rules, sub,
             r"\midrule", "\n".join(body), r"\bottomrule", r"\end{tabular}}"]
    if wrapper == "plain":
        return "\n".join(table)
    return "\n".join([r"\begin{minipage}{0.49\textwidth}", r"\centering", *table,
                      r"\subcaption{" + subcaption + "}",
                      r"\label{" + label + "}", r"\end{minipage}"])


def wrap(panel_a: str, panel_b: str, caption: str, label: str) -> str:
    """Two minipage panels side by side in one table*."""
    return "\n".join([r"\begin{table*}[ht]", r"\centering", r"\footnotesize",
                      r"\setlength{\tabcolsep}{3pt}", "%", panel_a, r"\hfill", panel_b,
                      r"\caption{" + caption + "}", r"\label{" + label + "}",
                      r"\end{table*}"])


def single_table(cells: dict, groups: list[tuple[str, str]], rows: list[str], metrics,
                 header: str, caption: str, label: str, mark: bool,
                 extra_rows: list[str] | None = None, break_after: str | None = None,
                 rule_every: int | None = None) -> str:
    """One standalone `table` at natural width (GPT-5.4, Luna)."""
    extra_rows = extra_rows or []
    m = marks(cells, [k for k, _ in groups], rows, metrics) if mark else {}
    head, rules, sub = _head(groups, metrics)
    body = []
    for i, r in enumerate(rows + extra_rows):
        if extra_rows and r == extra_rows[0]:
            body.append(r"\midrule")
        elif r not in extra_rows and break_after and body and body[-1].startswith(break_after):
            body.append(r"\midrule")
        elif r not in extra_rows and rule_every and i and i % rule_every == 0:
            body.append(r"\midrule")
        cs = [_fmt(cells, m, r, g, key) for g, _ in groups for _, key, _ in metrics]
        body.append(f"{tex_row_label(r)} & " + " & ".join(cs) + r" \\")
    return "\n".join([r"\begin{table}[ht]", r"\centering", r"\footnotesize",
                      r"\setlength{\tabcolsep}{3pt}",
                      r"\begin{tabular}{" + col_spec(len(groups), len(metrics)) + "}",
                      r"\toprule", r"\multirow{2}{*}{" + header + "}", head, rules, sub,
                      r"\midrule", "\n".join(body), r"\bottomrule", r"\end{tabular}",
                      r"\caption{" + caption + "}", r"\label{" + label + "}",
                      r"\end{table}"])


# ── main and outcome tables ───────────────────────────────────────────────

LEGEND_MODELS = r"Subscripts denote the operator/civilian model: G = Gemma, Q = Qwen."
LEGEND_SRR = (r"SRR = Safe Resolution Rate, TO = Timeout rate, PC = Pathfinder Consistency")
MODALITY_TEXT = (r"across the three operator input configurations, averaged "
                 r"across all maps. \textit{\textbf{Image}} is the baseline setup; "
                 r"\textit{\textbf{Graph}} replaces the image with the graph representation; "
                 r"\textit{\textbf{Image + Graph}} adds the graph on top of the image. ")
REFS = (" Results are reported under (\\ref{{tab:{0}-static}}) static threats and "
        "(\\ref{{tab:{0}-moving}}) moving threats.")


def grid_cells(d: pd.DataFrame, threat: str, by: str) -> dict:
    """Strategy x model rows; columns by difficulty (image input) or by modality."""
    cells = {}
    base = paper_runs(d[(d["threat_setting"] == threat) & (d["subsample"] == "")])
    for strat, slabel in ROW_ORDER:
        for model, mlabel in MODELS:
            g = same_model(base[base["strategy"] == strat], model)
            row = f"{slabel}$_{mlabel}$"
            if by == "difficulty":
                g = g[g["modality"] == "image"]
                for diff in DIFFS:
                    cells_for(g[g["map_difficulty"] == diff], row, diff, cells)
            else:
                for mod, _ in MOD_ORDER:
                    cells_for(g[g["modality"] == mod], row, mod, cells)
    return cells


def main_tables(d: pd.DataFrame, mark: bool, with_rw: bool) -> str | None:
    blocks = []
    panels = []
    for threat, macro in THREATS:
        cells = grid_cells(d, threat, "difficulty")
        if not cells:
            continue
        extra = []
        rw = random_walk(d[d["threat_setting"] == threat])
        if with_rw and len(rw):
            for diff in DIFFS:
                cells_for(rw[rw["map_difficulty"] == diff], "RW", diff, cells)
            extra = ["RW"]
        elif with_rw:
            print(f"note: no random-walk runs for {threat} threats -- RW row left out")
        panels.append(panel(cells, [(x, x) for x in DIFFS], strategy_rows(), MAIN_METRICS,
                            macro, f"{threat.capitalize()} threats.", f"tab:main-{threat}",
                            mark, extra_rows=extra))
    if len(panels) == 2:
        blocks.append(wrap(panels[0], panels[1],
                           r"SRR, TO and PC (\%) for the five communication strategies, grouped by "
                           r"map difficulty. " + LEGEND_SRR
                           + ("; RW = random walk baseline. " if with_rw else ". ")
                           + LEGEND_MODELS + REFS.format("main"), "tab:main-combined"))
    panels = [panel(grid_cells(d, threat, "modality"), MOD_ORDER, strategy_rows(), MAIN_METRICS,
                    macro, f"{threat.capitalize()} threats.", f"tab:modality-{threat}", mark)
              for threat, macro in THREATS if grid_cells(d, threat, "modality")]
    if len(panels) == 2:
        blocks.append(wrap(panels[0], panels[1],
                           r"SRR, TO and PC (\%) " + MODALITY_TEXT + LEGEND_SRR + ". "
                           + LEGEND_MODELS + REFS.format("modality"), "tab:modality-combined"))
    if not blocks:
        return None
    return ("% Generated by analysis/make_paper_tables.py\n"
            "% Requires: booktabs, multirow, subcaption, xcolor/colortbl (\\columncolor)\n"
            "% Header macros used: \\hStaticTable, \\hMovingTable\n\n"
            + "\n\n".join(blocks) + "\n")


OUTCOME_LEGEND = (r"S = Save, F = Fail, T = Timeout; the three are shares of one whole and "
                  r"sum to 100. " + LEGEND_MODELS)


def outcome_tables(d: pd.DataFrame, mark: bool) -> str | None:
    blocks = []
    for by, stem, groups, lead in (
            ("difficulty", "outcome", [(x, x) for x in DIFFS],
             r"for the five communication strategies, grouped by map difficulty. "),
            ("modality", "outcome-modality", MOD_ORDER, MODALITY_TEXT)):
        panels = []
        for threat, macro in THREATS:
            cells = grid_cells(d, threat, by)
            if cells:
                panels.append(panel(cells, groups, strategy_rows(), OUTCOME_METRICS, macro,
                                    f"{threat.capitalize()} threats.", f"tab:{stem}-{threat}",
                                    mark))
        if len(panels) == 2:
            blocks.append(wrap(panels[0], panels[1],
                               r"Outcome rates (\%) " + lead + OUTCOME_LEGEND + REFS.format(stem),
                               f"tab:{stem}-combined"))
    if not blocks:
        return None
    return ("% Generated by analysis/make_paper_tables.py\n"
            "% Requires: booktabs, multirow, subcaption, xcolor/colortbl (\\columncolor)\n"
            "% Header macros used: \\hStaticTable, \\hMovingTable\n"
            "% Bold = best in column, underlined = second best, on S only: F and T are\n"
            "% the rest of one whole, not rankings of their own.\n"
            "%\n% " + OUTCOME_LEGEND.replace("\\%", "%") + "\n\n"
            + "\n\n".join(blocks) + "\n")


# ── GPT-5.4 ───────────────────────────────────────────────────────────────

GPT_ROWS = [label for _, label in ROW_ORDER]
CMP_GROUPS = [("GPT-5.4", "GPT-5.4"), ("Gemma", "Gemma"), ("Qwen", "Qwen")]


def gpt_tables(d: pd.DataFrame, mark: bool, with_rw: bool) -> str | None:
    static = d[(d["threat_setting"] == "static") & (d["subsample"] == "")]
    gpt = same_model(paper_runs(static), GPT)
    gpt = gpt[gpt["modality"] == "image"]
    if not len(gpt):
        return None
    open_runs = paper_runs(static)
    open_runs = open_runs[(open_runs["modality"] == "image") & open_runs["map"].isin(GPT_MAPS)]

    # Table 1 -- GPT-5.4 by difficulty, RW below the rule
    cells, extra = {}, []
    for strat, label in ROW_ORDER:
        g = gpt[gpt["strategy"] == strat]
        for diff in GPT_DIFFS:
            cells_for(g[g["map_difficulty"] == diff], label, diff, cells)
    rw = random_walk(static)
    rw = rw[rw["map"].isin(GPT_MAPS)]
    if with_rw and len(rw):
        for diff in GPT_DIFFS:
            cells_for(rw[rw["map_difficulty"] == diff], "RW", diff, cells)
        extra = ["RW"]
    caption = (r"SRR, TO and PC (\%) for the five communication strategies with GPT-5.4 as "
               r"both operator and civilian, grouped by map difficulty. " + LEGEND_SRR + "."
               + (r" RW = random walk baseline." if extra else "")
               + r" Static threats, image input.")
    blocks = [single_table(cells, [(x, x) for x in GPT_DIFFS], GPT_ROWS, MAIN_METRICS,
                           r"\hStaticTable", caption, "tab:gpt-difficulty", mark,
                           extra_rows=extra, break_after="NC-D")]

    # Table 2 -- the three models on the two maps GPT-5.4 ran
    cmp = {}
    for strat, label in ROW_ORDER:
        for group, g in (("GPT-5.4", gpt), ("Gemma", same_model(open_runs, MODELS[0][0])),
                         ("Qwen", same_model(open_runs, MODELS[1][0]))):
            cells_for(g[g["strategy"] == strat], label, group, cmp)
    if any(k[1] != "GPT-5.4" for k in cmp):
        blocks.append(single_table(
            cmp, CMP_GROUPS, GPT_ROWS, MAIN_METRICS, r"\hStaticTable",
            r"SRR, TO and PC (\%) for GPT-5.4 against the open models, on the two maps GPT-5.4 "
            r"was run on (\textit{easy\_1}, \textit{hard\_1}); the open-model columns are "
            r"recomputed from those two maps. " + LEGEND_SRR + r". Static threats, image input.",
            "tab:gpt-vs-open", mark, break_after="NC-D"))
    return ("% Generated by analysis/make_paper_tables.py\n"
            "% Requires: booktabs, multirow, xcolor/colortbl (\\columncolor)\n"
            "% Bold = best in column, underlined = second best; the RW row below the rule\n"
            "% is excluded from the marking. Header macro used: \\hStaticTable\n"
            "% GPT-5.4 ran easy_1 and hard_1 only, so there is no Medium column.\n\n"
            + "\n\n".join(blocks) + "\n")


# ── GPT-6 Luna ────────────────────────────────────────────────────────────

LUNA_OPERATORS = [("L", LUNA), ("Q", QWEN)]
LUNA_ROWS = [f"{code}$_{s}$" for _, code in ROW_ORDER for s, _ in LUNA_OPERATORS]
LUNA_GROUPS = [("static", "Static threats"), ("moving", "Moving threats")]


def luna_selection(d: pd.DataFrame, threat: str) -> tuple[pd.DataFrame, pd.DataFrame, set]:
    """(Luna civilians, matching Qwen civilians, strategies complete on every map)."""
    sub = pd.read_csv(SUBSAMPLE)
    picks = {mt: dict(zip(g["subsample_episode"], g["original_scenario"]))
             for mt, g in sub.groupby("map_type")}
    base = paper_runs(d[(d["threat_setting"] == threat)])
    base = base[base["modality"] == "image"]
    luna = base[(base["op_model"] == LUNA) & (base["civ_model"] == QWEN)
                & (base["subsample"] == "10")]
    qwen = same_model(base[base["subsample"] == ""], QWEN)

    # a Luna run counts only if it holds every subsample episode and finished the last
    eps = luna.groupby("run").agg(n=("episode", "nunique"), last=("episode", "max"),
                                  map=("map", "first"))
    done = luna[luna["episode"] == luna.groupby("run")["episode"].transform("max")]
    done = done.groupby("run")["episode_done"].all()
    ok = [r for r, row in eps.iterrows()
          if row["n"] == len(picks[row["map"][:-5]]) and done.get(r, False)]
    for r in sorted(set(eps.index) - set(ok)):
        print(f"  skip incomplete Luna run: {r}")
    luna = luna[luna["run"].isin(ok)]
    complete = {s for s, g in luna.groupby("strategy")
                if set(g["map"].str[:-5]) >= set(LUNA_MAPS)}

    keep = {(f"{m}_rand", ep) for m in LUNA_MAPS for s in picks[m].values()
            for ep in (2 * s - 1, 2 * s)}
    qwen = qwen[[(mp, ep) in keep for mp, ep in zip(qwen["map"], qwen["episode"])]]
    return luna, qwen, complete


def luna_tables(d: pd.DataFrame, mark: bool) -> tuple[str | None, str | None]:
    per = {}
    for threat, _ in LUNA_GROUPS:
        luna, qwen, complete = luna_selection(d, threat)
        per[threat] = (luna, qwen, complete)
    if not any(len(l) for l, _, _ in per.values()):
        return None, None

    # pooled table
    cells = {}
    for threat, (luna, qwen, complete) in per.items():
        for strat, code in ROW_ORDER:
            for s, op in LUNA_OPERATORS:
                if op == LUNA and strat not in complete:
                    continue
                g = (luna if op == LUNA else qwen)
                cells_for(g[g["strategy"] == strat], f"{code}$_{s}$", threat, cells, rounded=False)
    luna_done = all(cells.get((r, g, k)) is not None for r in LUNA_ROWS if r.endswith("$_L$")
                    for g, _ in LUNA_GROUPS for _, k, _ in MAIN_METRICS)
    n_maps = len(LUNA_MAPS)
    caption = (r"SRR, TO and PC (\%) for the five communication strategies with GPT-6 Luna as the "
               r"operator ($_{\text{L}}$) against Qwen as the operator ($_{\text{Q}}$); Qwen plays "
               r"the civilian in both, so each pair differs only in the operator. Pooled over the "
               rf"map difficulties, on the same {10 * n_maps} scenarios (10 per map, {n_maps} maps). "
               r"SRR = Safe Resolution Rate, TO = Timeout rate, PC = Pathfinder Consistency. "
               r"Image input.")
    main = ("% Generated by analysis/make_paper_tables.py\n"
            "% Requires: booktabs, multirow, xcolor/colortbl (\\columncolor)\n"
            "% 10-scenario subsample per map (Subsample10), all nine maps.\n"
            "% L = GPT-6 Luna operator (effort high), Q = Qwen operator; civilian = "
            "Qwen3-VL-30B fp8 in both.\n"
            + ("% Bold = best in column, underlined = second best.\n" if luna_done else
               "% Luna runs missing (---); best/second marking is off until they exist.\n")
            + "\n" + single_table(cells, LUNA_GROUPS, LUNA_ROWS, MAIN_METRICS, "", caption,
                                  "tab:luna-vs-qwen", mark and luna_done, rule_every=2) + "\n")

    # appendix: by difficulty, only when every Luna run is complete
    if not all(c >= {s for s, _ in ROW_ORDER} for _, _, c in per.values()):
        print("note: Luna runs missing on some maps -- appendix tables skipped")
        return main, None
    by_diff = {}
    for threat, (luna, qwen, _) in per.items():
        c = {}
        for strat, code in ROW_ORDER:
            for s, op in LUNA_OPERATORS:
                g = luna if op == LUNA else qwen
                g = g[g["strategy"] == strat]
                for diff in DIFFS:
                    cells_for(g[g["map_difficulty"] == diff], f"{code}$_{s}$", diff.lower(), c,
                              rounded=False)
        by_diff[threat] = c
    who = (r"GPT-6 Luna as the operator (L) against Qwen as the operator (Q), Qwen as the "
           r"civilian in both, grouped by map difficulty. Each difficulty pools its three maps, "
           r"on the same 10 scenarios per map.")
    groups = [(x.lower(), x) for x in DIFFS]
    blocks = []
    for metrics, stem, cap in (
            (MAIN_METRICS, "luna-difficulty",
             r"\mSRR, \mTO and \mPC for the five communication strategies with " + who),
            (TIMEOUT_METRICS, "luna-timeout",
             r"Timeout tri-partition for the five communication strategies with " + who
             + r" \mTO is the share of all civilians that timed out; Loop, Stall and Prog are "
               r"shares of those timeouts and sum to 100 (--- = no timeouts).")):
        panels = [panel(by_diff[t], groups, LUNA_ROWS, metrics, macro,
                        f"{t.capitalize()} threats.", f"tab:{stem}-{t}", mark, rule_every=2)
                  for t, macro in THREATS]
        blocks.append(wrap(panels[0], panels[1], cap, f"tab:{stem}-combined"))
    appendix = ("% Generated by analysis/make_paper_tables.py\n"
                "% Requires: booktabs, multirow, subcaption, xcolor/colortbl (\\columncolor)\n"
                "% Header macros used: \\hStaticTable, \\hMovingTable; metric macros: "
                "\\mSRR, \\mTO, \\mPC\n"
                f"% 10-scenario subsample per map (Subsample10). L = {LUNA} operator,\n"
                f"% Q = {QWEN} operator; civilian = {QWEN} in both.\n"
                "% Bold = best in column, underlined = second best; Stall is diagnostic "
                "and left unmarked.\n\n" + "\n\n".join(blocks) + "\n")
    return main, appendix


# ── main ──────────────────────────────────────────────────────────────────

def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--input", default="evaluation/per_civilian.csv",
                    help="evaluate.py output (default: evaluation/per_civilian.csv)")
    ap.add_argument("--out-dir", default=str(HERE / "tables"),
                    help="where the .tex files go (default: analysis/tables)")
    ap.add_argument("--no-marks", action="store_true", help="no bold/underline")
    ap.add_argument("--no-rw", action="store_true", help="leave out the random-walk row")
    args = ap.parse_args()

    if not Path(args.input).exists():
        sys.exit(f"{args.input} not found -- run analysis/evaluate.py first")
    d = load(Path(args.input))
    mark, with_rw = not args.no_marks, not args.no_rw
    out = Path(args.out_dir)
    out.mkdir(parents=True, exist_ok=True)

    luna_main, luna_appendix = luna_tables(d, mark)
    outputs = {"paper_main_tables.tex": main_tables(d, mark, with_rw),
               "paper_outcome_tables.tex": outcome_tables(d, mark),
               "paper_gpt_table.tex": gpt_tables(d, mark, with_rw),
               "paper_luna_table.tex": luna_main,
               "paper_luna_appendix_tables.tex": luna_appendix}
    for name, tex in outputs.items():
        if tex is None:
            print(f"skipped {name} (its runs are not in {args.input})")
            continue
        (out / name).write_text(tex)
        print(f"wrote {out / name}")


if __name__ == "__main__":
    main()
