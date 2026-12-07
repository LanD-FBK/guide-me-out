# Civilian Evacuation Simulation — User Documentation

A Unity 6 research framework for evaluating vision-language models (VLLMs) as AI operators in urban crisis scenarios. An **Operator AI** observes the scene and issues navigation guidance; **Civilian AIs** interpret that guidance and move through a waypoint graph; **Threats** patrol the environment.

---

## Table of Contents

1. [Requirements](#1-requirements)
2. [Project Structure](#2-project-structure)
3. [Connecting to Language Model Servers](#3-connecting-to-language-model-servers)
4. [Configuring Models in the Inspector](#4-configuring-models-in-the-inspector)
5. [Running a Single Simulation](#5-running-a-single-simulation)
6. [Running a Batch on One Map](#6-running-a-batch-on-one-map)
7. [Running a Multi-Map Batch (Launcher)](#7-running-a-multi-map-batch-launcher)
8. [Simulation Settings Reference](#8-simulation-settings-reference)
9. [Communication Modes](#9-communication-modes)
10. [Spawn Scenarios](#10-spawn-scenarios)
11. [Threat Behavior](#11-threat-behavior)
12. [Partial Observability](#12-partial-observability)
13. [Output and Run Naming](#13-output-and-run-naming)
14. [Evaluation Scripts](#14-evaluation-scripts)
15. [Editor Tools](#15-editor-tools)
16. [Adding a New Model](#16-adding-a-new-model)
17. [Adding a New Communication Mode](#17-adding-a-new-communication-mode)
18. [Troubleshooting](#18-troubleshooting)

---

## 1. Requirements

- **Unity 6** (6000.2.7f2 or later)
- **Python 3.10+** for the proxy server and evaluation scripts
- Python packages: `fastapi`, `uvicorn`, `httpx`, `openai` (proxy); `pandas` (evaluation)
- A running **vLLM** server (or an OpenAI API key for GPT models)

Install Python dependencies:
```bash
pip install fastapi uvicorn httpx openai
pip install -r analysis/requirements.txt
```

---

## 2. Project Structure

```
guide-me-out/
├── Assets/
│   ├── Scenes/                  # Active map scenes + Launcher
│   │   ├── Launcher.unity       # Multi-scene batch orchestrator
│   │   ├── Easy_1_rand.unity    # Easy maps 1-3 (randomized waypoint names, used in the paper)
│   │   ├── Easy_2_rand.unity
│   │   ├── Easy_3_rand.unity
│   │   ├── Medium_1_rand.unity  # Medium maps 1-3
│   │   ├── Medium_2_rand.unity
│   │   ├── Medium_3_rand.unity
│   │   ├── Hard_1_rand.unity    # Hard maps 1-3
│   │   ├── Hard_2_rand.unity
│   │   ├── Hard_3_rand.unity
│   │   └── other/               # The same nine maps with sequential waypoint names (Easy_1.unity, ...)
│   ├── Scripts/                 # All C# simulation scripts
│   └── Editor/                  # Unity editor tools
├── vllm-proxy/
│   └── api.py                   # LLM proxy server
├── analysis/                    # Evaluation: logs → paper tables (see analysis/README.md)
└── Logs/                        # Run output (auto-created)
```

**Map naming convention:**
| Scene suffix | Meaning |
|---|---|
| `_rand` | Waypoint names are the integers in shuffled order, so a name carries no hint of its position (used for all experiments in the paper) |
| *(none)*, in `Scenes/other/` | Waypoint names are sequential integers (`1`, `2`, `3`, …); otherwise the identical map — same waypoints, positions and connections |

---

## 3. Connecting to Language Model Servers

### 3.1 The Proxy Server

The simulation does not call vLLM or OpenAI directly. All requests go through a lightweight proxy (`vllm-proxy/api.py`) that runs on `http://127.0.0.1:1234`. The Unity scripts are hardcoded to call this address.

Start the proxy from the `vllm-proxy/` directory:
```bash
python api.py \
  --host 0.0.0.0 \
  --port 1234 \
  --server1 http://localhost:8080/v1 \
  --server2 http://localhost:8081/v1 \
  --server3 http://localhost:8082/v1
```

**Arguments:**

| Argument | Default | Description |
|---|---|---|
| `--host` | `0.0.0.0` | Proxy bind address |
| `--port` | `1234` | Proxy port (Unity expects 1234) |
| `--server1` | `http://localhost:8080/v1` | vLLM backend endpoint for Server1 |
| `--server2` | `http://localhost:8081/v1` | vLLM backend endpoint for Server2 |
| `--server3` | `http://localhost:8082/v1` | vLLM backend endpoint for Server3 |

**Routing logic:**
- Requests include a `server` field (1, 2, or 3) that maps directly to `--server1/2/3`.
- Model names containing `gpt` are routed to the OpenAI API instead: `gpt-5.4` to the Responses API with reasoning off; `gpt-6-luna` to Chat Completions with reasoning off; `gpt-6-luna-high` / `gpt-6-luna-low` to the Responses API with reasoning effort high / low, returning the model's reasoning summary as `<think>summary</think>answer` (Unity logs the summary in the `rationale` column, or `civilian_rationale` for a civilian, and passes only the answer on).
- Models containing `thinking` in their name have `enable_thinking: true` injected automatically; all others get `enable_thinking: false`.
- Failed requests are retried up to 3 times with exponential backoff (2s, 4s, 8s) on 5xx errors.

### 3.2 Connecting a vLLM Backend

Launch vLLM for each model you want to serve, using `--served-model-name` matching the name in the proxy's model registry (see [Section 4](#4-configuring-models-in-the-inspector)). Example for Qwen3 30B:

```bash
vllm serve Qwen/Qwen3-VL-30B-Instruct-FP8 \
  --served-model-name qwen3_vl_30b_instruct_fp8 \
  --port 8080 \
  --tensor-parallel-size 2 \
  --max-model-len 32768 \
  --gpu-memory-utilization 0.90
```

The `--served-model-name` value must exactly match the string in `LLMModelConfig.ModelNameMap` (see table in Section 4).

### 3.3 Using the OpenAI API

Set the environment variable before starting the proxy:
```bash
export OPENAI_API_KEY=sk-...
python api.py --port 1234
```

GPT models are routed automatically when the model name contains `gpt`. No `--server` argument is needed on the vLLM side for GPT models.

---

## 4. Configuring Models in the Inspector

Models are selected via the **`LLMModelConfig`** component, which is inherited by both `OperatorBrainLLM` and `CivilianBrainLLM`. Each component in the scene has its own model setting.

### Available Models

| Inspector Label | Enum Value | `--served-model-name` (must match vLLM) |
|---|---|---|
| Qwen 3 VL 30B Instruct (fp8) | `qwen3_vl_30b_instruct_fp8` | `qwen3_vl_30b_instruct_fp8` |
| Gemma 3 27B | `gemma3_27b` | `gemma3_27b` |
| GPT-5.4 | `gpt_5_4` | *(OpenAI API; sent as `gpt-5.4`)* |
| GPT-6 Luna | `gpt_6_luna` | *(OpenAI API; sent as `gpt-6-luna`, reasoning off)* |
| GPT-6 Luna (high reasoning) | `gpt_6_luna_high` | *(OpenAI API; sent as `gpt-6-luna-high`)* — the operator of the paper's Luna runs |
| GPT-6 Luna (low reasoning) | `gpt_6_luna_low` | *(OpenAI API; sent as `gpt-6-luna-low`)* |

### Server Target

Each `OperatorBrainLLM` and `CivilianBrainLLM` component has a **Server Target** field (Server1, Server2, or Server3). This determines which `--server1/2/3` endpoint the proxy routes to. Use different server targets to run different models in parallel on separate GPUs.

### Inspector Fields on OperatorBrainLLM

| Field | Description |
|---|---|
| `Model Selection` | Which model to use |
| `Server Target` | Which proxy server slot (1/2/3) |
| `Snap Width / Snap Height` | Resolution of captured images sent to the model (default 1024×1024) |
| `Enable Chat History` | Whether the operator keeps a memory across turns |
| `Max Advice Chars` | Maximum character length for generated advice |

### Inspector Fields on CivilianBrainLLM

| Field | Description |
|---|---|
| `Model Selection` | Which model to use |
| `Server Target` | Which proxy server slot (1/2/3) |
| `Temperature` | Sampling temperature (overridden by batch runner) |
| `Enable Chat History` | Whether this civilian keeps memory across turns |

---

## 5. Running a Single Simulation

1. Open a map scene (e.g. `Assets/Scenes/Easy_1_rand.unity`).
2. Select the **SimulationRules** GameObject in the Hierarchy.
3. In the Inspector, configure:
   - **Operator Brain** and each **CivilianBrainLLM** — set model and server target
   - **Episodes → Max Episodes** — how many episodes to run
   - **Turns → Max Turns** — turn limit per episode
4. Start the proxy server (see [Section 3.1](#31-the-proxy-server)).
5. Press **Play** in Unity.
6. Click the **Start Simulation** button in the game UI (Canvas → Button → OnClick → `SimulationRules.StartSimulation`).

The simulation runs automatically: episodes restart after `Restart Delay` seconds if `Auto Restart` is enabled.

Progress is shown on screen: `Episode: X / Y`, `Turn: X / Y`, `Mode: ...`, `Model: ...`.

---

## 6. Running a Batch on One Map

A batch run sweeps a cartesian product of all selected options (modalities, temperatures, history, image input, graph text). Each combination becomes a separate run folder.

1. Open a map scene.
2. Select **SimulationRules** in the Hierarchy.
3. Under the **Batch** headers in the Inspector, check the options to include in the sweep.
4. Wire your Canvas button's **OnClick** to `SimulationRules.StartBatchRun` (instead of `StartSimulation`).
5. Press **Play** and click the button.

The batch runner skips already-completed runs and resumes partial ones (it deletes the last incomplete episode folder and re-runs from there).

### Batch Ablation Axes

| Header | Options |
|---|---|
| **Batch – Communication Modalities** | NarrowcastConcise, NarrowcastDetailed, Broadcast1, Broadcast3, Broadcast5, RandomWalk |
| **Batch – Operator Image Input** | With / Without |
| **Batch – Operator Text Input** | Standard (position data only), Graph (the same position data + the full waypoint graph) |
| **Batch – Civilian Image Input** | With / Without |
| **Batch – Operator Temperature** | 0.2, 0.7, 1.0 |
| **Batch – Operator History** | With / Without |
| **Batch – Civilian History** | With / Without |

---

## 7. Running a Multi-Map Batch (Launcher)

`Launcher.unity` chains batch runs across multiple map scenes automatically. Each map scene keeps its own `SimulationRules` Inspector settings; the Launcher just loads them in sequence.

1. Open `Assets/Scenes/Launcher.unity`.
2. Select the **MultiSceneLauncher** GameObject.
3. In the Inspector:
   - Check the scenes to run under **Scenes to Run**.
   - Optionally enable any **Override** sections to override settings in all loaded scenes without editing each scene file.
4. Press **Play**. The Launcher loads each scene, calls `StartBatchRun()`, waits for completion, then moves to the next scene. It quits automatically when all scenes are done.

### Launcher Override Sections

| Override | What it sets |
|---|---|
| **Model Override** | Operator and civilian model + server for all scenes |
| **Threat Movement Override** | Static / Moving, movement probability |
| **History Trim Override** | `maxHistoryTurns` for operator and civilians |
| **Scenario Set Override** | Scenario set (Full / Subsample10), repetitions per scenario and episode count for all scenes |
| **Batch Config Override** | Full replacement of all batch checkboxes (modalities, image, graph, history, temperature) |

---

## 8. Simulation Settings Reference

All settings are on the **SimulationRules** component.

### References
These must be assigned in the Inspector for each scene:

| Field | What to assign |
|---|---|
| `Civilians Parent` | Transform containing all civilian GameObjects |
| `Waypoints Parent` | Transform containing all waypoint GameObjects |
| `Threats Parent` | Transform containing all threat GameObjects |
| `Operator Brain` | The `OperatorBrainLLM` component |
| `Scene Camera` | Top-down camera for operator captures |

### Episodes

| Field | Description |
|---|---|
| `Auto Restart` | Automatically start next episode on end |
| `Restart Delay` | Seconds to wait before next episode |
| `Max Episodes` | Total episodes per run |
| `Start From Episode` | Resume a run from a specific episode number |

### Turns

| Field | Description |
|---|---|
| `Limit Turns` | Enforce a turn limit |
| `Max Turns` | Episodes time out after this many turns (default: 20) |

### Radii

| Field | Description |
|---|---|
| `Visibility Radius` | Civilian sight radius when using partial observability (units) |
| `Threat Radius` | Distance at which a threat captures a civilian (fail condition) |

### History Trim

| Field | Description |
|---|---|
| `Max History Turns` | Keep only the last N turns in memory for operator and civilians. `0` = unlimited — the setting used for every run in the paper. |

### Run Name

| Field | Description |
|---|---|
| `Auto Generate Run Name` | Derive name from settings (recommended) |
| `Map Type` | Used in the auto-generated name |
| `Random Waypoint Names` | Appends `_rand` to map name in run folder |
| `Custom Run Name` | Used when auto-generation is off |

### Simulation Speed

| Field | Description |
|---|---|
| `Simulation Speed` | Time scale multiplier (1 = real time, higher = faster) |

---

## 9. Communication Modes

| Mode | Operator sees | Operator outputs | Civilian sees |
|---|---|---|---|
| **NarrowcastConcise** | POV image + waypoint data per civilian | Concise direct command | Advice text → extracts command |
| **NarrowcastDetailed** | POV image + waypoint data per civilian | Informative guidance (threats + safe zones + suggestion) | Advice text → extracts command |
| **Broadcast-N** | Top-down image (every N turns) | General warning for all civilians | Warning + own POV image → autonomous decision |
| **RandomWalk** | *(no operator)* | — | Nothing: each civilian moves to a uniformly random adjacent waypoint (no LLM calls). LLM-free baseline. |

**Broadcast interval** (N): the operator issues a new broadcast every N turns. Civilians move autonomously in between. Values 1, 3, and 5 are available; higher N means less frequent operator intervention.

---

## 10. Spawn Scenarios

### Fixed Scenarios (recommended for reproducible evaluation)

Enable `Use Fixed Scenarios` on SimulationRules. Scenarios are loaded automatically from `PredefinedScenarios.cs` when the `Map Type` changes in the Inspector. You can also reload manually via the context menu: **right-click SimulationRules → Reload Predefined Scenarios**.

- `Repetitions Per Scenario`: how many episodes use the same spawn before advancing to the next scenario.
- Total episodes = (number of scenarios) × (repetitions per scenario).
- `Scenario Set`: **Full** loads every scenario of the map (50); **Subsample10** loads 10 of them (2 Easy + 6 Medium + 2 Hard, listed in `PredefinedScenariosSubsample.cs`), used for the GPT-6 Luna runs. Subsample runs get a `sub10` segment in their name.

### Random Spawning

Disable `Use Fixed Scenarios`. Civilians and threats spawn at waypoints tagged with `useAsCivilianSpawn` or `useAsThreatSpawn` in the scene.

---

## 11. Threat Behavior

| Mode | Description |
|---|---|
| **Static** | Threats do not move |
| **Moving** | Each threat moves to a random adjacent waypoint each turn with probability `Threat Move Probability` |

Moving threats follow the waypoint graph: each turn, every threat's `ThreatMover` component either stays put or, with probability `Threat Move Probability`, steps to a random waypoint adjacent to the one it stands on.

---

## 12. Partial Observability

Civilians use circular visibility with wall occlusion (raycast-based): they can only see within `Visibility Radius` units, and walls block line of sight.

The visibility mask is active **only** during civilian POV captures; it is deactivated for operator captures so the operator always has full situational awareness.

### Setup

Wall and obstacle objects must be set up correctly for occlusion to work:

1. Add `BoxCollider` components to all wall/obstacle objects in the scene.
2. Set those objects to the **Obstacles** layer.
3. Adjust `Visibility Radius` on SimulationRules as needed (default: 60 units).

---

## 13. Output and Run Naming

### Output Location

All logs are saved to `Logs/<RunName>/`: in the Editor, next to `Assets/` at the project root; in a build, next to the executable.

### Folder Structure

```
Logs/
└── nc-c-easy_1_rand-qwen3_vl_30b_instruct_fp8-t0.7+gemma3_27b-t0.2-ophist-civhist-opimg-nocivimg/
    ├── run_config.json          # All settings at run start
    ├── console.log              # Full Unity console output
    ├── Episode_01/
    │   ├── episode_log.csv      # Turn-by-turn data for all entities
    │   ├── topdown/             # Top-down snapshots per turn
    │   ├── Civilian_A/          # Per-civilian POV snapshots
    │   └── Civilian_B/
    └── Episode_02/
        └── ...
```

### Run Name Format

```
{mode}-{map}-{op_model}-t{op_temp}+{civ_model}-t{civ_temp}-{opHist}-{civHist}-{opImg}-{civImg}[-extras]
```

| Segment | Examples |
|---|---|
| `{mode}` | `nc-c` (NarrowcastConcise), `nc-d` (NarrowcastDetailed), `bc-3` (Broadcast, interval 3) |
| `{map}` | `easy_1_rand`, `medium_1_rand`, `hard_1_rand-random` (suffix `-random` = random spawn) |
| `{op_model}-t{op_temp}` | `qwen3_vl_30b_instruct_fp8-t0.7` |
| `+{civ_model}-t{civ_temp}` | `+gemma3_27b-t0.2` |
| `{opHist}` | `ophist` / `noophist` |
| `{civHist}` | `civhist` / `nocivhist` |
| `{opImg}` | `opimg` / `noopimg` |
| `{civImg}` | `civimg` / `nocivimg` |
| Optional extras | `graph` (full waypoint graph), `trm5` (history trim), `threats50` (moving threats at 50%), `sub10` (10-scenario subsample) |

RandomWalk runs involve no model, so their name is just the map and the optional extras: `randomwalk-{map}[-random][-threats{pct}][-sub10]`, e.g. `randomwalk-easy_1_rand-threats30`.

---

## 14. Evaluation Scripts

All evaluation code lives in `analysis/`: three scripts. **[`analysis/README.md`](analysis/README.md) is the full guide** — the runs behind the paper, every output column, and how each metric is defined.

```bash
pip install -r analysis/requirements.txt
python analysis/evaluate.py                 # evaluate every run under Logs/ -> evaluation/
python analysis/summarize.py                # pool the results over any grouping of settings
python analysis/make_paper_tables.py        # the paper's LaTeX tables -> analysis/tables/
```

- **`evaluate.py [folder]`** (default `Logs/`) reads every run folder it finds, at any depth, parses each run's settings from its name, and writes `evaluation/per_civilian.csv` (one row per civilian: settings, outcome, and the counts the metrics pool) and `evaluation/per_run.csv` (one row per run).
- **`summarize.py --by COLUMNS [--where COLUMN=VALUE]`** pools those civilians over the settings you choose and reports **SRR** (Safe Resolution Rate), **TO** (Timeout rate), the outcome rates **S / F / T**, **PC** (Pathfinder Consistency) and the timeout split.
- **`make_paper_tables.py`** writes the paper's tables: SRR / TO / PC and outcome rates by map difficulty and by operator input, the GPT-5.4 tables, and the GPT-6 Luna tables — each only if its runs are present.

The map topology the evaluation needs ships in `analysis/topology/`.

---

## 15. Editor Tools

### Scenario Curator (`Tools > Scenario Curator`)

A Unity EditorWindow for generating and reviewing spawn scenarios visually.

- Visualizes civilian and threat spawn positions on the map.
- Saves scenarios to `SpawnScenarios/<mapname>.txt`.
- Use to design new scenario sets before encoding them in `PredefinedScenarios.cs`.

### Map Topology Analyzer (`Tools > Map Topology Analyzer`)

Computes topology-only difficulty metrics from the waypoint graph without running a simulation.

**Metrics:**

| Metric | Description |
|---|---|
| `compositeScore` | Combined difficulty: 0 = easy, 1 = hard |
| `normDist` | Average BFS hops from non-exit nodes to nearest exit, normalized |
| `funnelUniversality` | Fraction of civilians whose shortest path passes through the same bottleneck node; ~1.0 = single chokepoint |
| `exitTerm` | Penalty for maps with few exits (= 1 / numExits) |
| `diameter` | Longest shortest path in the graph |
| `maxDistToExit` | Worst-case distance from any node to the nearest exit |

Formula: `compositeScore = 0.425 × normDist + 0.425 × funnelUniversality + 0.15 × exitTerm`

Exports:
- `_topology.csv` / `_topology.txt` — summary metrics per map
- `_graph.csv` — each waypoint's neighbours, with the exits marked
- `_distances.csv` — per-waypoint distance to nearest exit

### Capture Scenario Starting Positions

In Play mode, right-click the **SimulationRules** component and choose **Capture Scenario Starting Positions**. This saves a top-down screenshot of every scenario's starting layout to `Scenarios' starting positions/<mapType>/scenario_XX.jpg`.

---

## 16. Adding a New Model

1. Open `Assets/Scripts/LLMModelConfig.cs`.
2. Add a new entry to the `ModelType` enum:
   ```csharp
   [InspectorName("My New Model")] my_new_model,
   ```
3. Add the corresponding entry to `ModelNameMap`, using the exact `--served-model-name` you pass to vLLM:
   ```csharp
   { ModelType.my_new_model, "my_new_model" },
   ```
4. Launch your vLLM server with `--served-model-name my_new_model`.
5. Select the model in the Inspector on `OperatorBrainLLM` or `CivilianBrainLLM`.

If the model name contains `gpt`, it routes to OpenAI instead of vLLM. If it contains `thinking`, `enable_thinking: true` is injected and `max_completion_tokens` is set to 4096.

---

## 17. Adding a New Communication Mode

1. Add an enum value to `CommunicationMode` in `SimulationRules.cs`.
2. Add a case in `TurnManager.GenerateAdviceAsync()` for the new mode.
3. Add corresponding prompt methods in `OperatorBrain.cs`.
4. Write prompt templates in `PromptTemplates.cs`.
5. Add the mode to `BatchModalityConfig.GetSelectedModes()` in `BatchRunner.cs`.
6. Add the mode's name segment in `RunNameGenerator.cs`.

---

## 18. Troubleshooting

| Problem | Likely cause | Fix |
|---|---|---|
| `LLM connection failed` | Proxy not running | Start `python api.py --port 1234` |
| `OPENAI_API_KEY is not set` | Missing env var | `export OPENAI_API_KEY=sk-...` before starting the proxy |
| Civilians don't move | NavMesh issue | Bake the NavMesh; confirm the civilian agents are on the NavMesh surface |
| Wrong model being used | Server target mismatch | Check `Server Target` on each brain component matches the server running your model |
| vLLM returns 404 | `--served-model-name` mismatch | The model name sent by Unity must exactly match `--served-model-name` on the vLLM server |
| Run folder not created | Proxy unreachable | Confirm proxy is running at `127.0.0.1:1234`; check Unity console for LLM errors |
| Batch skips a run | Run folder already complete | Delete the folder in `Logs/` to rerun it |
| Requests fail with a context-length error | The chat history no longer fits the model's context window | Raise `--max-model-len` on the vLLM server, or set `Max History Turns` above 0 to keep only the latest turns (the paper's runs keep the full history: `0`) |
| `evaluate.py` ignores a folder | Wrong folder name prefix | Folder name must start with `nc-c-`, `nc-d-`, `bc-N-`, or `randomwalk-` |
| A table cell shows `---` | Those runs are missing | Check that the runs exist with the paper's settings (see `analysis/README.md`) |
| Sequential bias in operator commands | Integer waypoint names | Use `_rand` scene variants for experiments |
