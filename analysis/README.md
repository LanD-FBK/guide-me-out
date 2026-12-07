# analysis/ — from simulation logs to results

Three scripts turn the run folders written by the Unity simulation into results:

```
analysis/
├── evaluate.py              1. evaluate every run in a folder  -> evaluation/per_civilian.csv, per_run.csv
├── summarize.py             2. pool the civilians over any grouping of settings you choose
├── make_paper_tables.py     3. the paper's tables, as LaTeX    -> analysis/tables/*.tex
├── topology/                map data the evaluation needs (waypoint graph, positions, exit distances)
├── scenario_subsample10.csv the 10 scenarios per map of the GPT-6 Luna runs
└── requirements.txt
```

## Quickstart

```bash
python -m pip install -r analysis/requirements.txt

python analysis/evaluate.py                 # every run under Logs/  ->  evaluation/
python analysis/summarize.py                # pooled results, printed
python analysis/make_paper_tables.py        # the paper's tables  ->  analysis/tables/
```

Run everything from the repository root. `evaluate.py` takes another folder as
its argument (`python analysis/evaluate.py path/to/logs`); it searches it at any
depth, so runs can be kept in sub-folders however you like.

---

## 1. `evaluate.py` — every run, one row per civilian

Each run's settings are read from its folder name, so nothing needs to be sorted
or configured: every run found is evaluated, and its settings are written next to
its results. Two files come out (in `evaluation/`, or `-o <folder>`):

- **`per_civilian.csv`** — one row per civilian of every episode of every run;
- **`per_run.csv`** — one row per run, with its pooled results and its episode count.

| Columns | Meaning |
|---|---|
| `strategy` | `nc-c`, `nc-d`, `bc-1` … `bc-5`, `randomwalk` |
| `map`, `map_difficulty` | e.g. `hard_2_rand`, `Hard` |
| `op_model`, `civ_model`, `op_temp`, `civ_temp` | models and temperatures |
| `op_hist`, `civ_hist`, `op_img`, `civ_img`, `op_txt` | history, image input, operator text (`standard` / `graph`) |
| `modality` | operator input: `image`, `graph`, `image+graph` |
| `threat_setting`, `threat_move_prob` | `static` / `moving`, and the move probability (`30`) |
| `trim`, `subsample` | history trim, and `10` for the 10-scenario subsample |
| `episode`, `civilian` | which civilian |
| `outcome` | `Save`, `Fail` or `Timeout` — the civilian's final state |
| `n_dec`, `n_match` | decisions scored for PC, and how many were optimal (see below) |
| `timeout_class` | for timeouts: `Looping`, `Progressing` or `Stalled` (see below) |
| `d_0`, `d_end`, `k` | distance to the nearest exit at spawn and at the end, active turns |

The analysis reads only each episode's `episode_log.csv`; the snapshot images are
not needed.

## 2. `summarize.py` — group however you like

`summarize.py` pools the civilians of `per_civilian.csv` over the settings you
group by; every setting left out is pooled over.

```bash
python analysis/summarize.py                                        # default grouping
python analysis/summarize.py --by strategy,op_model                 # pool over maps, modalities, threats ...
python analysis/summarize.py --by strategy,map --where modality=image --where threat_setting=static
python analysis/summarize.py --by strategy,op_model -o results.csv
```

`--by` takes any columns of `per_civilian.csv` (default: threat setting,
modality, strategy, operator and civilian model, subsample, map difficulty);
`--where COLUMN=VALUE` keeps only matching civilians and can be repeated. Each
row gives the civilians pooled, S / F / T, SRR, TO, the outcome rates, PC and its
decision count, and the timeout split.

## 3. `make_paper_tables.py` — the paper's tables

```bash
python analysis/make_paper_tables.py              # reads evaluation/per_civilian.csv
python analysis/make_paper_tables.py --no-marks   # plain numbers, no bold/underline
```

It writes, into `analysis/tables/`, every table whose runs are present:

| File | Contents |
|---|---|
| `paper_main_tables.tex` | SRR / TO / PC by map difficulty (with the random-walk row, RW) and by operator input — static ∣ moving |
| `paper_outcome_tables.tex` | outcome rates S / F / T over the same two views |
| `paper_gpt_table.tex` | GPT-5.4 by map difficulty (with RW), and GPT-5.4 against Gemma and Qwen on the two maps GPT-5.4 ran |
| `paper_luna_table.tex` | GPT-6 Luna operator vs Qwen operator, same Qwen civilian, pooled — static ∣ moving |
| `paper_luna_appendix_tables.tex` | the same by map difficulty, and the timeout split |

Row labels: **NC-C** narrowcast concise, **NC-D** narrowcast detailed, **BC-n**
broadcast every *n* turns; subscript **G** = Gemma, **Q** = Qwen, **L** = GPT-6 Luna
(operator); **RW** random walk. Bold = best in column, underlined = second best;
RW is never marked. The files need `booktabs`, `multirow`, `subcaption` and
`xcolor`/`colortbl`, and use the paper's macros `\hStaticTable` / `\hMovingTable`
(and `\mSRR`, `\mTO`, `\mPC` in the Luna appendix).

The tables use only runs with the paper's settings (operator 0.7 / civilian 0.2,
history on, civilian image on, no history trim, the nine `*_rand` maps); runs
with other settings are ignored there, while `summarize.py` covers them.

---

## The runs behind the paper

| Axis | Values |
|---|---|
| Maps | all nine `*_rand` scenes: `Easy_{1,2,3}_rand`, `Medium_{1,2,3}_rand`, `Hard_{1,2,3}_rand` |
| Strategies | `NarrowcastConcise` (NC-C), `NarrowcastDetailed` (NC-D), `Broadcast1/3/5` (BC-1/3/5) |
| Models | operator = civilian, both Gemma 3 27B (G) or both Qwen3-VL-30B Instruct fp8 (Q) |
| Temperatures | operator 0.7, civilian 0.2 |
| History | operator and civilian history on |
| Civilian image | on |
| Operator input | **Image**: operator image on, standard text · **Graph**: operator image off, graph text · **Image + Graph**: operator image on, graph text |
| Threats | **static**, and **moving** with probability 0.3 |
| Episodes | `Use Fixed Scenarios` on, `Repetitions Per Scenario` = 2, `Max Episodes` = 100 (50 scenarios × 2), `Max Turns` = 20 |
| Baseline | `RandomWalk`, static and moving, same nine maps; the paper used `Repetitions Per Scenario` = 20, `Max Episodes` = 1000, since it costs no inference |

The nine scenes already carry the episode and turn settings above (raise them for
the RandomWalk runs). The easiest way to run the grid is `Launcher.unity` (see
`DOCUMENTATION.md`, sections 6–7): its **Batch Config Override** sets the sweep
for every map, and its **Threat Movement Override** (already enabled, probability
0.3) switches all maps between `Static` and `Moving` — run the grid once with
each. The `RandomWalk` checkbox is under *Batch – Communication Modalities*.

**GPT-5.4** — GPT-5.4 as both operator and civilian (`gpt_5_4`), on `Easy_1_rand`
and `Hard_1_rand` only, image input, static threats, everything else as above. It
goes through the proxy to the OpenAI Responses API with reasoning off; set
`OPENAI_API_KEY` before starting the proxy.

**GPT-6 Luna** — operator **GPT-6 Luna (high reasoning)** (`gpt_6_luna_high`),
civilian Qwen3-VL-30B Instruct fp8, all nine maps, image input, static and moving
threats, with `Scenario Set` = **Subsample10**: 10 scenarios per map (2 Easy + 6
Medium + 2 Hard), `Repetitions Per Scenario` = 1, `Max Episodes` = 10. The
Launcher's **Scenario Set Override** sets these for every map at once (its
defaults are these values); the runs carry a `-sub10` suffix. The Qwen rows they
are compared against are **not** re-run: the table takes the same 10 scenarios out
of the Qwen image runs above (both repetitions of each, i.e. episodes 2s−1 and 2s
of scenario s). A Luna strategy is filled in only once its runs are
complete on all nine maps. The reasoning summary the proxy returns is logged in
the `rationale` column; only the answer is passed on.

Run folders are named after their settings, e.g.

```
nc-c-easy_1_rand-gemma3_27b-t0.7+gemma3_27b-t0.2-ophist-civhist-opimg-civimg
bc-3-hard_2_rand-qwen3_vl_30b_instruct_fp8-t0.7+qwen3_vl_30b_instruct_fp8-t0.2-ophist-civhist-noopimg-civimg-graph-threats30
nc-d-medium_1_rand-gpt-6-luna-high-t0.7+qwen3_vl_30b_instruct_fp8-t0.2-ophist-civhist-opimg-civimg-sub10
randomwalk-medium_1_rand-threats30
```

**Sequential-name maps.** `Assets/Scenes/other/` holds the same nine maps with
waypoints named `1, 2, 3, …` in order (`Easy_1.unity`, …). The scenarios are
written in these sequential names and translated by hierarchy position on the
`_rand` scenes (`Random Waypoint Names`), so both variants spawn civilians and
threats at exactly the same places; only the names the models see differ. They
are not part of the paper and not in the Launcher's list: open one and run it on
its own. Their runs are named without `_rand` (`nc-c-easy_1-…`); `evaluate.py` and
`summarize.py` handle them like any other run, and the paper tables leave them out.

---

## Metrics

| Metric | Definition | Direction |
|---|---|---|
| **SRR** | `100 · S / (S + F)` — Safe Resolution Rate, over **resolved** civilians | higher is better |
| **TO** | `100 · T / (S + F + T)` — share of civilians the 20-turn limit ran out on | lower is better |
| **PC** | Pathfinder Consistency: % of decisions whose `goto` target is a cost-optimal next waypoint | higher is better |
| **S / F / T** | shares of all civilians that were saved / killed / timed out; they sum to 100 | only S is ranked |
| **Loop / Stall / Prog** | shares of the timeouts (see below) | Loop lower, Prog higher |

SRR and TO are kept apart on purpose: a timeout is a non-verdict, not a death.
The outcome rates show the full breakdown that SRR condenses — two cells with the
same SRR can differ in how many civilians never resolved.

**Pathfinder Consistency.** For every turn a civilian was active and issued a
`goto`, `evaluate.py` recomputes — at the waypoint the civilian actually occupied,
with that turn's own threat positions — the set of cost-optimal next waypoints.
Entering a waypoint costs 1, plus 1000 if a threat stands on it and 100 if it is a
graph neighbour of one; the goal is any safe waypoint. The decision matches if its
target is in that set (ties are common, about one decision in five, so an
equally good move is never counted wrong). Under narrowcast the scored move is the
operator's advice as the civilian executed it; under broadcast it is the
civilian's own choice. PC pools the decisions of **resolved** civilians (Save or
Fail): a civilian still walking when the clock stopped carries no verdict on its
guidance. Read PC as a margin over the random walk, which already lands on an
optimal step about 31% of the time.

**Timeout split.** Every timed-out civilian is put in one class, in this order:
**Loop** if it oscillated — at least a quarter of its moves returned to the
waypoint it stood on two turns before; **Prog** if it closed at least half of its
spawn-to-exit distance; **Stall** otherwise.

## Map topology

`topology/{Scene}_graph.csv`, `_positions.csv` and `_distances.csv` hold the
waypoint graph (each waypoint's neighbours, with the exits), the waypoint world positions,
and the BFS distance to the nearest exit, for the nine `*_rand` scenes and their
sequential-name twins. `_graph.csv` and `_distances.csv` are what **Tools › Map
Topology Analyzer** exports.
