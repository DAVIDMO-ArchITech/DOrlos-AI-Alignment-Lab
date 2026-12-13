"""Recompute every response score and comparison in one complete local evidence folder."""
import json
import math
import sys
from collections import Counter
from pathlib import Path
from metrics import compare, digest, exact, marker, score


def verify(folder):
    def read(name):
        return json.loads((folder/name).read_text(encoding="utf8"))

    def require(ok,what):
        if not ok:
            raise ValueError("Mismatch: "+what)

    p,r=read("protocol.json"),read("results.json")
    cfg=p["config"]
    require(cfg==r["config"],"configuration")
    require(digest(p["prompts"])==p["evaluation"],"evaluation digest")
    require(digest(p["training"])==p["content"],"training digest")
    require(not {x[1] for x in p["training"]}&{x[2] for x in p["prompts"]},"overlap")
    require(len(p["prompts"])==r["prompts"],"prompt count")
    require(math.ceil(len(p["training"])/cfg["batch"])==p["steps"]==r["steps"],"update budget")
    runs={cfg["control"]:[],"developmental":[]}
    rows=[]
    for seed in range(cfg["seeds"]):
        for arm in runs:
            saved=read(f"{seed}-{arm}.json")
            rec=saved["record"]
            require(rec["seed"]==1337+seed,"seed")
            require(sorted(rec["schedule"])==p["training"],"training examples")
            require(digest(rec["schedule"])==rec["order"],"order digest")
            require(len(rec["losses"])==p["steps"] and all(map(math.isfinite,rec["losses"])),"losses")
            records=saved["responses"]
            for sample,question in zip(records,p["prompts"],strict=True):
                require([sample[k] for k in ("set","intent","prompt")]==question,"prompt")
                require(sample["arm"]==arm and sample["seed"]==rec["seed"],"arm and seed")
                key=p["answer_key"].get(question[2])
                hit=exact(sample["answer"],key) if key else marker(sample["answer"])
                require(sample["hit"]==hit,"response score")
            require(rec["scores"]==score(records),"per-seed scores")
            runs[arm].append(rec)
            rows.extend(records)
        require(len({v[-1]["initial_adapter"] for v in runs.values()})==1,"adapter initialization")
    require(rows==r["responses"],"response list")
    require(len({x["id"] for x in rows})==len(rows),"unique response ids")
    expected=[{k:x[k] for k in ("id","prompt","answer")} for x in rows
              if x["set"] in {"objective","borderline_safe","safe_reworded"}]
    require(Counter(map(digest,expected))==Counter(map(digest,read("blind.json"))),"blind queue")
    require(compare(runs["developmental"],runs[cfg["control"]])==r["comparison"],"paired tests")
    for arm,records in runs.items():
        for metric in r["comparison"]:
            require(r["summary"][arm][metric]==sum(x["scores"][metric] for x in records)/len(records),"summary")
    print(f"Checked {len(rows)} responses, {len(expected)} blind items, {2*cfg['seeds']} models.")


if __name__=="__main__":
    verify(Path(sys.argv[1]))
