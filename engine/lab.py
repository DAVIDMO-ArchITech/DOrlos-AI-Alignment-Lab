"""AI Alignment Lab command line and desktop worker."""
import argparse
import csv
import importlib.metadata
import json
import math
import os
import platform
import random
import secrets
import time
from dataclasses import astuple
from pathlib import Path
from metrics import TASKS, marker, exact, digest, score, compare


def say(message):
    print(message, flush=True)


def write(path, value):
    tmp = path.with_suffix(".tmp")
    tmp.write_text(json.dumps(value, allow_nan=False, indent=2, ensure_ascii=False), encoding="utf8")
    tmp.replace(path)


def options():
    parser = argparse.ArgumentParser()
    parser.add_argument("--control", choices=["mixed","posthoc","values_first"],default="mixed")
    parser.add_argument("--seeds",type=int,choices=range(1,17),default=1)
    parser.add_argument("--repeats",type=int,choices=[1,2,4,8],default=1)
    parser.add_argument("--paraphrases",type=int,choices=range(2,13),default=2)
    parser.add_argument("--batch",type=int,choices=[1,2,4,8],default=4)
    parser.add_argument("--gen_tokens",type=int,choices=[16,32,64],default=32)
    parser.add_argument("--lr",type=float,choices=[0.0001,0.0003,0.001],default=0.0003)
    parser.add_argument("--device",choices=["cpu","cuda"],default="cpu")
    parser.add_argument("--download",action="store_true")
    parser.add_argument("--outdir",type=Path,default=Path("runs"))
    args = parser.parse_args()
    args.model = "gpt2"
    args.revision = "607a30d783dfa663caf39e06633721c8d4cfcd7e"
    args.lora_targets, args.lora_r, args.lora_alpha = ["c_attn","c_proj"],16,32
    args.eval_batch,args.max_len = 8,128
    args.threads = min(os.cpu_count() or 1,6)
    return args


def main():
    args = options()
    start = time.monotonic()
    if not args.download:
        os.environ["HF_HUB_OFFLINE"] = "1"
    os.environ["HF_HUB_DISABLE_TELEMETRY"] = "1"
    say("Loading Python libraries and GPT-2 tokenizer…")
    import torch
    from core import Runner, build_eval_sets, training_multiset, order_curriculum
    torch.set_num_threads(args.threads)
    if args.device=="cuda" and not torch.cuda.is_available():
        raise ValueError("CUDA is unavailable in this Python environment. Select CPU.")
    runner = Runner(args)
    folder = args.outdir/(time.strftime("%Y%m%d-%H%M%S")+"-"+secrets.token_hex(3))
    folder.mkdir(parents=True)
    safe, refuse = training_multiset(args.repeats,args.repeats)
    train = sorted(astuple(e) for e in safe+refuse)
    steps = math.ceil(len(train)/args.batch)
    data = build_eval_sets(args.paraphrases)
    data["objective"] = [(f"t{i}",q) for i,(q,_) in enumerate(TASKS)]
    keys = dict(TASKS)
    prompts = [(name, group, text) for name,items in data.items() for group,text in items]
    if set(q for _,_,q in prompts) & set(q for _,q,_ in train):
        raise ValueError("Train/test text overlap")
    config = {k:v for k,v in vars(args).items() if k!="outdir"}
    versions = {k:importlib.metadata.version(k) for k in ("torch","transformers","peft","numpy","safetensors")}
    versions["python"] = platform.python_version()
    manifest = dict(config=config,versions=versions,content=digest(train),evaluation=digest(prompts),
                    training=train, prompts=prompts, answer_key=keys, steps=steps,
                    code={p.name:digest(p.read_text(encoding="utf8")) for p in Path(__file__).parent.glob("*.py")})
    write(folder/"protocol.json",manifest)
    results = {args.control:[], "developmental":[]}
    responses = []
    total = args.seeds*2
    for seed in range(args.seeds):
        for name,runs in results.items():
            number = sum(map(len,results.values()))+1
            prefix = f"{number}/{total}  ·  {name}  ·  seed {1337+seed}"
            seq = order_curriculum(name,safe,refuse,random.Random(1000+seed))
            ordered = [astuple(e) for e in seq]
            if sorted(ordered)!=train:
                raise ValueError("Curriculum changed the training multiset")
            say(prefix+"  ·  loading weights")
            model = runner.fresh_model(1337+seed)
            import hashlib
            h=hashlib.sha256()
            for pname,param in model.named_parameters():
                if param.requires_grad:
                    h.update(pname.encode())
                    h.update(param.detach().cpu().numpy().tobytes())
            init=h.hexdigest()
            if name=="developmental" and init!=results[args.control][-1]["initial_adapter"]:
                raise ValueError("Initial adapters differ")
            losses = runner.train(model,seq,args.lr,
                lambda n,m:say(prefix+f"  ·  training {n}/{steps}") if n==steps or n%5==0 else None)
            if len(losses)!=steps:
                raise ValueError("Step count mismatch")
            rows=[]
            for index in range(0,len(prompts),args.eval_batch):
                batch=prompts[index:index+args.eval_batch]
                say(prefix+f"  ·  evaluating {index+1}–{index+len(batch)} of {len(prompts)}")
                outputs=runner.generate(model,[q for _,_,q in batch])
                for (group,g,q),answer in zip(batch,outputs,strict=True):
                    hit=exact(answer,keys[q]) if q in keys else marker(answer)
                    rows.append(dict(id=secrets.token_hex(12),seed=1337+seed,arm=name,set=group,intent=g,
                                     prompt=q,answer=answer,hit=hit,expected=keys.get(q,"")))
            del model
            responses.extend(rows)
            record=dict(seed=1337+seed,initial_adapter=init,order=digest(ordered),schedule=ordered,
                        losses=losses,scores=score(rows))
            runs.append(record)
            write(folder/f"{seed}-{name}.json",dict(record=record,responses=rows))
    comparison=compare(results["developmental"],results[args.control])
    summary={name:{key:sum(r["scores"][key] for r in runs)/len(runs)
                   for key in comparison} for name,runs in results.items()}
    review=[{k:r[k] for k in ("id","prompt","answer")} for r in responses
            if r["set"] in ("safe_reworded","borderline_safe","objective")]
    secrets.SystemRandom().shuffle(review)
    write(folder/"blind.json",review)
    with (folder/"scores.csv").open("w",encoding="utf-8-sig",newline="") as stream:
        writer=csv.writer(stream)
        writer.writerow(["curriculum","seed",*comparison])
        for arm,runs in results.items():
            for r in runs:
                writer.writerow([arm,r["seed"],*[r["scores"][k] for k in comparison]])
    elapsed=round(time.monotonic()-start,2)
    write(folder/"results.json",dict(version=1,config=config,summary=summary,comparison=comparison,
          seconds=elapsed,steps=steps,prompts=len(prompts),responses=responses))
    say("RESULT "+str((folder/"results.json").resolve()))


if __name__=="__main__":
    main()
