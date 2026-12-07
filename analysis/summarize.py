#!/usr/bin/env python3
"""
Pool the civilians of evaluate.py's per_civilian.csv over any grouping of settings.

    python analysis/summarize.py                                  # default grouping
    python analysis/summarize.py --by strategy,op_model,map_difficulty
    python analysis/summarize.py --by strategy,map --where threat_setting=static --where modality=image
    python analysis/summarize.py --by strategy -o pooled.csv

Each output row pools every civilian whose settings match that group, across all
runs, maps and episodes in it -- so leaving a setting out of --by pools over it.

COLUMNS
  civilians         civilians pooled
  S, F, T           saved / failed / timed out
  SRR_%             100 * S / (S + F)          Safe Resolution Rate
  TO_%              100 * T / (S + F + T)      Timeout rate
  S_%, F_%, T_%     outcome rates, shares of all civilians (sum to 100)
  PC_%              Pathfinder Consistency: % of the decisions of RESOLVED (Save/Fail)
                    civilians whose target is a cost-optimal next waypoint
  decisions         decisions behind PC_%
  loop_%, stall_%, prog_%   timeout split, shares of the group's timeouts

GROUPING COLUMNS (any column of per_civilian.csv works)
  strategy  map  map_difficulty  modality  threat_setting  op_model  civ_model
  op_temp  civ_temp  op_hist  civ_hist  op_img  civ_img  op_txt  trim  subsample
  run  episode
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

import pandas as pd

sys.path.insert(0, str(Path(__file__).resolve().parent))
from evaluate import pooled  # noqa: E402

DEFAULT_BY = "threat_setting,modality,strategy,op_model,civ_model,subsample,map_difficulty"


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--input", default="evaluation/per_civilian.csv",
                    help="evaluate.py output (default: evaluation/per_civilian.csv)")
    ap.add_argument("--by", default=DEFAULT_BY,
                    help=f"comma-separated columns to group by (default: {DEFAULT_BY})")
    ap.add_argument("--where", action="append", default=[], metavar="COLUMN=VALUE",
                    help="keep only rows where COLUMN equals VALUE (repeatable)")
    ap.add_argument("-o", "--out", default=None, help="write the table to this CSV")
    args = ap.parse_args()

    d = pd.read_csv(args.input, dtype=str, keep_default_na=False)
    for c in ("n_dec", "n_match"):
        d[c] = pd.to_numeric(d[c], errors="coerce").fillna(0)
    for cond in args.where:
        col, _, val = cond.partition("=")
        if col not in d.columns:
            sys.exit(f"unknown column in --where: {col}")
        d = d[d[col] == val]
    by = [c.strip() for c in args.by.split(",") if c.strip()]
    unknown = [c for c in by if c not in d.columns]
    if unknown:
        sys.exit(f"unknown column(s) in --by: {', '.join(unknown)}")
    if d.empty:
        sys.exit("no civilians match")

    rows = [{**dict(zip(by, key if isinstance(key, tuple) else (key,))), **pooled(g)}
            for key, g in d.groupby(by, sort=True)]
    out = pd.DataFrame(rows).round(2)
    if args.out:
        out.to_csv(args.out, index=False)
        print(f"Wrote {args.out} ({len(out)} rows)")
    else:
        with pd.option_context("display.max_rows", None, "display.max_columns", None,
                               "display.width", 200):
            print(out.to_string(index=False))


if __name__ == "__main__":
    main()
