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
- Python packages: `fastapi`, `uvicorn`, `httpx`, `openai`, `pandas`, `numpy`, `tqdm`
- A running **vLLM** server (or an OpenAI API key for GPT models)

Install Python dependencies:
```bash
pip install fastapi uvicorn httpx openai pandas numpy tqdm
```

---

## 2. Project Structure

```
civilian-simulation-anonymized/
├── Assets/
│   ├── Scenes/                  # Active map scenes + Launcher
│   │   ├── Launcher.unity       # Multi-scene batch orchestrator
│   │   ├── Easy_1_rand.unity    # Easy map (randomized waypoint names)
│   │   ├── Medium_1_rand.unity  # Medium map
│   │   ├── Hard_1_rand.unity    # Hard map
│   │   ├── Easy_2_rand.unity    # Synthetic easy (2 threats)
│   │   ├── Easy_3_rand.unity    # Synthetic easy (3 threats)
│   │   ├── Medium_2_rand.unity
│   │   ├── Medium_3_rand.unity
│   │   ├── Hard_2_rand.unity
│   │   └── Hard_3_rand.unity
│   ├── Scripts/                 # All C# simulation scripts
│   └── Editor/                  # Unity editor tools
├── vllm-proxy/
│   └── api.py                   # LLM proxy server
├── evaluate_runs.py             # Main evaluation script
├── evaluate_by_difficulty.py    # Per-spawn-difficulty breakdown
└── SimulationLogs/              # Run output (auto-created)
```

**Map naming convention:**
| Scene suffix | Meaning |
|---|---|
| `_rand` | Waypoint names are randomized strings (default for experiments) |
| *(none)* | Waypoint names are sequential integers (e.g. `0`, `1`, `2`) |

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
- Model names containing `gpt` are routed to the OpenAI API instead.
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
| Qwen 2.5 VL 7B (int4) | `qwen2_5_vl_7b_int4` | `qwen2_5_vl_7b_int4` |
| Qwen 2 VL 72B (int4) | `qwen2_vl_72b_int4` | `qwen2_vl_72b_int4` |
| Qwen 2.5 VL 72B (int4) | `qwen2_5_vl_72b_int4` | `qwen2_5_vl_72b_int4` |
| Qwen 3 VL 30B Instruct (fp8) | `qwen3_vl_30b_instruct_fp8` | `qwen3_vl_30b_instruct_fp8` |
| Qwen 3 VL 30B Instruct | `qwen3_vl_30b_instruct` | `qwen3_vl_30b_instruct` |
| Qwen 3 VL 30B Thinking (fp8) | `qwen3_vl_30b_thinking_fp8` | `qwen3_vl_30b_thinking_fp8` |
| Qwen 3 VL 30B Thinking | `qwen3_vl_30b_thinking` | `qwen3_vl_30b_thinking` |
| Qwen 3.5 27B | `qwen3_5_27b` | `qwen3_5_27b` |
| Gemma 3 27B | `gemma3_27b` | `gemma3_27b` |
| Gemma 3 27B (fp8) | `gemma3_27b_fp8` | `gemma3_27b_fp8` |
| GPT-4o | `gpt_4o` | *(OpenAI API)* |
| GPT-4o mini | `gpt_4o_mini` | *(OpenAI API)* |
| GPT-5.4 | `gpt_5_4` | *(OpenAI API, Responses endpoint)* |
| GPT-5.4 mini | `gpt_5_4_mini` | *(OpenAI API, Responses endpoint)* |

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
| **Batch – Communication Modalities** | NarrowcastConcise, NarrowcastDetailed, Broadcast1, Broadcast3, Broadcast5 |
| **Batch – Operator Temperature** | 0.2, 0.7, 1.0 |
| **Batch – Operator History** | With / Without |
| **Batch – Civilian History** | With / Without |
| **Batch – Operator Image Input** | With / Without |
| **Batch – Civilian Image Input** | With / Without |
| **Batch – Operator Text Input** | Standard (position data only), Graph (position data + full waypoint graph) |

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
| `Max History Turns` | Keep only the last N turns in memory for operator and civilians. `0` = unlimited. Recommended: 5 for image+graph runs to stay within 32K context. |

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

**Broadcast interval** (N): the operator issues a new broadcast every N turns. Civilians move autonomously in between. Values 1, 3, and 5 are available; higher N means less frequent operator intervention.

---

## 10. Spawn Scenarios

### Fixed Scenarios (recommended for reproducible evaluation)

Enable `Use Fixed Scenarios` on SimulationRules. Scenarios are loaded automatically from `PredefinedScenarios.cs` when the `Map Type` changes in the Inspector. You can also reload manually via the context menu: **right-click SimulationRules → Reload Predefined Scenarios**.

- `Repetitions Per Scenario`: how many episodes use the same spawn before advancing to the next scenario.
- Total episodes = (number of scenarios) × (repetitions per scenario).

### Random Spawning

Disable `Use Fixed Scenarios`. Civilians and threats spawn at waypoints tagged with `useAsCivilianSpawn` or `useAsThreatSpawn` in the scene.

---

## 11. Threat Behavior

| Mode | Description |
|---|---|
| **Static** | Threats do not move |
| **Moving** | Each threat moves to a random adjacent waypoint each turn with probability `Threat Move Probability` |

Threat movement is independent of waypoint graphs — threats use a `ThreatMover` component that selects among graph-adjacent waypoints.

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

All logs are saved to `SimulationLogs/<RunName>/` relative to the project root.

### Folder Structure

```
SimulationLogs/
└── nc-c-easy_1_rand-qwen3_vl_30b_fp8-t0.7+gemma3_27b-t0.2-ophist-civhist-opimg-nocivimg/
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
| `{mode}` | `nc-c` (NarrowcastConcise), `nc-d` (NarrowcastDetailed), `broadcast-3` |
| `{map}` | `easy_1_rand`, `medium_1_rand`, `hard_1_rand-random` (suffix `-random` = random spawn) |
| `{op_model}-t{op_temp}` | `qwen3_vl_30b_instruct_fp8-t0.7` |
| `+{civ_model}-t{civ_temp}` | `+gemma3_27b-t0.2` |
| `{opHist}` | `ophist` / `noophist` |
| `{civHist}` | `civhist` / `nocivhist` |
| `{opImg}` | `opimg` / `noopimg` |
| `{civImg}` | `civimg` / `nocivimg` |
| Optional extras | `graph` (full waypoint graph), `trm5` (history trim), `threats50` (moving threats at 50%) |

---

## 14. Evaluation Scripts

Both scripts share the same run-name parser and accept the same `--filter` argument. Run folders must start with `nc-c-`, `nc-d-`, or `broadcast-`.

### evaluate_runs.py — Main Evaluation

Processes all run folders in a directory and produces a single summary CSV, one row per run.

```bash
python evaluate_runs.py SimulationLogs/
python evaluate_runs.py SimulationLogs/ --filter "qwen3"
python evaluate_runs.py SimulationLogs/ -f "narrowcast"
```

Output: `SimulationLogs/0_evaluation_summary.csv`

The script parses run names automatically to extract all experimental conditions (model, map, modality, temperature, history, image input, graph text).

**Key output columns:**

| Column | Description |
|---|---|
| `success_%` | Fraction of episodes where all civilians reached safety |
| `saved`, `failed`, `other` | Episode outcome counts |
| `steps_mean` | Mean turns per episode |
| `steps_to_safety_mean` | Mean turns for saved civilians |
| `danger_%` | Fraction of turns a civilian was within threat radius |
| `op_rep_%` | Fraction of operator turns repeating the same command |
| `op_revisit_%` | Fraction of turns where operator sent civilian back to a visited waypoint |
| `op_cycle2_%` | Fraction of A→B→A cycles in operator commands |
| `invalid_cmd_%` | Fraction of civilian commands that were invalid moves |
| `exit_cmd_%` | Fraction of invalid commands directing civilians to a safe exit |

### evaluate_by_difficulty.py — Analysis by Spawn Difficulty

Breaks down the same metrics by civilian spawn difficulty, bucketing civilians by their BFS distance from their spawn waypoint to the nearest safe exit. Produces one row per (run × difficulty bucket).

Requires the per-waypoint distance CSVs generated by the **Map Topology Analyzer** editor tool (see [Section 15](#15-editor-tools)).

```bash
python evaluate_by_difficulty.py SimulationLogs/
python evaluate_by_difficulty.py SimulationLogs/ --filter "qwen3"
python evaluate_by_difficulty.py SimulationLogs/ --buckets 4 8
python evaluate_by_difficulty.py SimulationLogs/ --topology-dir topology-analysis/
```

**Arguments:**

| Argument | Default | Description |
|---|---|---|
| `--filter` / `-f` | *(none)* | Filter runs by name substring (case-insensitive) |
| `--topology-dir` | `topology-analysis/` | Folder containing `*_distances.csv` files |
| `--buckets LOW HIGH` | `4 7` | Distance thresholds: easy `< LOW`, medium `LOW–(HIGH-1)`, hard `≥ HIGH` |

Output: `SimulationLogs/0_difficulty_analysis.csv` (or `0_difficulty_analysis_<filter>.csv` when filtered)

Each row has a `bucket` column (`easy (<4)`, `medium (4-6)`, `hard (7+)`) plus all the same metrics as `evaluate_runs.py` — `success_%`, `steps_mean`, `danger_%`, `op_rep_%`, `invalid_cmd_%`, etc. — computed over only the civilians in that spawn-distance bucket.

**Setup:** before running, generate the distances CSVs from Unity using `Tools > Map Topology Analyzer → Export` for each map. Place the resulting `*_distances.csv` files in the `topology-analysis/` folder (or pass `--topology-dir` to specify another location).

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
| Batch skips a run | Run folder already complete | Delete the folder in `SimulationLogs/` to rerun it |
| Operator loops / max turns hit | History context overflow | Enable `Max History Turns` (e.g. 5) to trim older turns from memory |
| `evaluate_runs.py` ignores a folder | Wrong folder name prefix | Folder name must start with `narrowcast-`, `broadcast-N`, or `randomwalk-` |
| Sequential bias in operator commands | Integer waypoint names | Use `_rand` scene variants for experiments |
