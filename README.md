# Guide Me Out

**A Framework to Benchmark VLM Operators Communication in Crisis Scenarios**

*Giacomo Gonella, Stefano Menini, Marco Guerini*
*Fondazione Bruno Kessler — University of Trento*
`{ggonella, menini, guerini}@fbk.eu`

---

## Overview

Crisis response requires spatially grounded, time-critical communication. This repository is the codebase for the paper *Guide Me Out*, which introduces a simulation-based benchmarking framework for evaluating **Vision-Language Models (VLMs) as AI operators** tasked with guiding civilian agents through simulated urban evacuations.

The simulation is built in **Unity 6** and runs multi-agent episodes on nine maps of increasing structural complexity. A VLM operator observes the scene and issues navigation guidance; civilian VLM agents interpret that guidance and move through a waypoint graph; threats patrol the environment. The framework is designed to probe a key asymmetry: the operator holds a broader view than any civilian, and performance depends on how well that asymmetry is bridged through communication.

<p align="center">
  <img src="imgs/overview.png" width="600" alt="Narrowcast vs Broadcast on the same scenario"/>
</p>

---

## Framework at a Glance

| Axis | Options |
|---|---|
| **Communication strategy** | Narrowcast-Concise (NC-C), Narrowcast-Detailed (NC-D), Broadcast every 1/3/5 turns (BC-1/3/5) |
| **Environment representation** | Image only, Graph only, Image + Graph |
| **Threat behavior** | Static, Moving (random walk, p = 0.3) |
| **Maps** | 9 urban maps — 3 Easy, 3 Medium, 3 Hard |
| **Models tested** | Qwen3-VL-30B-FP8, Gemma-3-27B, GPT-5.4 |

Each experiment runs **100 episodes per map** (50 spawn configurations × 2 repetitions). Episodes are capped at 20 turns; civilians are resolved as **Save** (reached exit), **Fail** (caught by a threat), or **Timeout** (turn limit reached).

Maps are stratified into three tiers: **Easy** (multiple exits, open paths), **Medium** (single central exit), and **Hard** (single exit behind a river bottleneck). Each tier contains three maps for a total of nine.

---

## Requirements

- **Unity 6** (6000.2.7f2 or later)
- **Python 3.10+**
- Python packages: `fastapi uvicorn httpx openai pandas numpy tqdm`
- A running **vLLM** server, or an **OpenAI API key** for GPT models

```bash
pip install fastapi uvicorn httpx openai pandas numpy tqdm
```

---

## Quick Start

### 1. Start the LLM proxy

The simulation routes all LLM calls through a lightweight proxy:

```bash
cd vllm-proxy
python api.py \
  --host 0.0.0.0 \
  --port 1234 \
  --server1 http://localhost:8080/v1 \
  --server2 http://localhost:8081/v1
```

Models with `gpt` in the name are routed to the OpenAI API (set `OPENAI_API_KEY` beforehand). All others are routed to the configured vLLM server.

### 2. Serve a model with vLLM

```bash
vllm serve Qwen/Qwen3-VL-30B-Instruct-FP8 \
  --served-model-name qwen3_vl_30b_instruct_fp8 \
  --port 8080 \
  --tensor-parallel-size 2
```

The `--served-model-name` value must exactly match the string configured in `LLMModelConfig.cs`.

### 3. Run the simulation

1. Open a map scene in Unity (`Assets/Scenes/Easy_1_rand.unity`, etc.)
2. Select **SimulationRules** in the Hierarchy and configure the Inspector
3. Press **Play** and click **Start Simulation**

For multi-map batch runs, use `Launcher.unity`.

---

## Evaluation

```bash
# Main evaluation — one row per run
python evaluate_runs.py Logs/

# Per-spawn-difficulty breakdown
python evaluate_by_difficulty.py Logs/

# Filter by name substring
python evaluate_runs.py Logs/ --filter "qwen3"
```

Key output columns: `success_%`, `saved`, `failed`, `steps_mean`, `danger_%`, `op_rep_%`, `invalid_cmd_%`.

---

## Project Structure

```
├── Assets/
│   ├── Scenes/          # Map scenes + Launcher
│   ├── Scripts/         # All C# simulation scripts
│   └── Editor/          # Unity editor tools
├── vllm-proxy/
│   └── api.py           # LLM proxy server
├── evaluate_runs.py     # Main evaluation script
├── evaluate_by_difficulty.py
└── Logs/                # Run output (auto-created)
```

For full configuration details, see [DOCUMENTATION.md](DOCUMENTATION.md).

---

## Citation

```bibtex
@inproceedings{gonella2025guidemeout,
  title     = {Guide Me Out: A Framework to Benchmark VLM Operators Communication in Crisis Scenarios},
  author    = {Gonella, Giacomo and Menini, Stefano and Guerini, Marco},
  year      = {2025}
}
```

---

## Ethical Note

This framework is intended for research purposes only. The observed civilian Fail rates underscore that current VLMs are not yet reliable enough to operate autonomously in real-world crisis scenarios. We envision this technology as a **decision-support tool under human oversight**, not a replacement for human operators.
