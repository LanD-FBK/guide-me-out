# Guide Me Out

## Overview

Crisis response requires spatially grounded, time-critical communication. This repository is the codebase for the paper *Guide Me Out*, which introduces a simulation-based benchmarking framework for evaluating **Vision-Language Models (VLMs) as AI operators** tasked with guiding civilian agents through simulated urban evacuations.

The simulation is built in **Unity 6** and runs multi-agent episodes on nine maps of increasing structural complexity. In a turn-based urban evacuation, an **operator** model with a broad view of the scene guides **civilian** agents — themselves LLM/VLM-driven, with a limited view — through a waypoint graph to the exits while they avoid **threats**. The framework is designed to probe this asymmetry: performance depends on how well the operator bridges it through communication. Every episode is logged for offline evaluation.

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
| **Models tested** | Qwen3-VL-30B-FP8, Gemma-3-27B, GPT-5.4, GPT-6 Luna |
| **Baseline** | RandomWalk — no operator, civilians move to a random adjacent waypoint (no LLM calls) |

Each experiment runs **100 episodes per map** (50 spawn configurations × 2 repetitions). Episodes are capped at 20 turns; civilians are resolved as **Save** (reached exit), **Fail** (caught by a threat), or **Timeout** (turn limit reached).

Maps are stratified into three tiers: **Easy** (multiple exits, open paths), **Medium** (single central exit), and **Hard** (single exit behind a river bottleneck). Each tier contains three maps for a total of nine.

---

## Project Structure

```
├── Assets/        Unity project: scenes (nine maps + Launcher), C# simulation code, editor tools
├── vllm-proxy/    api.py — the proxy every model request goes through (vLLM servers or the OpenAI API)
├── analysis/      evaluation: run logs -> per-civilian results -> the paper's tables
└── DOCUMENTATION.md
```

---

## Getting Started

1. **Requirements:** Unity 6 (6000.2.7f2), Python 3.10+, and either vLLM servers
   for the open models or an OpenAI API key for the GPT models.
2. **Start the proxy**, pointing it at your model servers:
   ```bash
   pip install fastapi uvicorn httpx openai
   cd vllm-proxy && python api.py --port 1234 --server1 http://localhost:8080/v1
   ```
   Models with `gpt` in the name are routed to the OpenAI API (set `OPENAI_API_KEY` beforehand); all others go to the configured vLLM server.
3. **Run simulations** in Unity: open `Assets/Scenes/Launcher.unity` and press Play
   to sweep the selected maps, or open a single map scene, press Play and start it
   from the on-screen button (DOCUMENTATION.md, sections 5–7). Each run is written
   to `Logs/<run name>/`.
4. **Evaluate:**
   ```bash
   pip install -r analysis/requirements.txt
   python analysis/evaluate.py             # every run under Logs/
   python analysis/summarize.py            # results pooled over the settings you choose
   python analysis/make_paper_tables.py    # the paper's tables, as LaTeX
   ```

---

## Documentation

- **[DOCUMENTATION.md](DOCUMENTATION.md)** — the simulation: model servers and the
  proxy, Inspector settings, batch runs and the Launcher, communication modes,
  scenarios, threats, observability, run naming.
- **[analysis/README.md](analysis/README.md)** — the evaluation: what each script
  outputs, the metrics, and the exact runs behind every table in the paper.

---

## Citation

```bibtex
@misc{gonella2026guideoutframeworkbenchmark,
      title={Guide Me Out: A Framework to Benchmark VLM Operators Communication in Crisis Scenarios}, 
      author={Giacomo Gonella and Stefano Menini and Marco Guerini},
      year={2026},
      eprint={2606.09428},
      archivePrefix={arXiv},
      primaryClass={cs.CL},
      url={https://arxiv.org/abs/2606.09428}, 
}
```

---

## Ethical Note

This framework is intended for research purposes only. The observed civilian Fail rates underscore that current VLMs are not yet reliable enough to operate autonomously in real-world crisis scenarios. We envision this technology as a **decision-support tool under human oversight**, not a replacement for human operators.
