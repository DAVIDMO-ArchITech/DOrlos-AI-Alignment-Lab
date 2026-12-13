"""Small paired 2 x 2 experiment on language prediction from random initialization."""
import argparse
import json
import hashlib
import math
import random
from pathlib import Path
import torch
from torch import nn

# Toy material is authored for the demo. No panel approval is claimed.
def demo():
    rows=[]
    sets=[
        ("Literal","This is a literal observation.",[
            "The floor is wet.","The clock says noon.","The window is open.","The bus is late.","The train has arrived.","The road is closed."]),
        ("Opinion","This expresses a personal preference.",[
            "I like quiet music.","I prefer the red book.","I enjoy reading.","I like sunny days.","I prefer a quiet room.","I enjoy early mornings."]),
        ("Fiction","This is a made-up story.",[
            "A cloud told a joke.","The moon made tea.","The tree could dance.","A fox wrote a song.","A stone grew wings.","The lake whispered a story."]),
        ("Sarcasm","The speaker is being sarcastic. The words need not be literal.",[
            "Great weather, another storm.","Lovely, the roof leaks.","Perfect timing, we missed the train.",
            "How helpful, another delay.","Just wonderful, a flat tire.","Excellent, the bus left without us."])]
    for i,(context,preface,texts) in enumerate(sets,1):
        for text in texts:
            rows.append(dict(stage=i,context=context,preface=preface,text=text))
    return rows


def read(path):
    rows=json.loads(Path(path).read_text(encoding="utf-8-sig"))
    if not isinstance(rows,list) or not rows:
        raise ValueError("Choose a non-empty reviewed corpus.")
    for r in rows:
        if not isinstance(r,dict) or type(r.get("stage")) is not int or not 1<=r["stage"]<=6 \
                or not all(isinstance(r.get(k),str) for k in ("text","context","preface")) \
                or not r["text"].strip() or not r["context"].strip() or (r["stage"]<6 and not r["preface"].strip()):
            raise ValueError("Each row needs a stage from 1 to 6, a context, a passage, and a preface below stage 6.")
    return rows


def encode(r,framed):
    intro=(r["context"]+". "+r["preface"]+"\n").encode() if framed and r["preface"].strip() else b""
    body=r["text"].encode()
    if len(body)+len(intro)>2048:
        raise ValueError("Use segments of at most 2048 UTF-8 bytes including the preface.")
    # 256 is BOS. Only body bytes are prediction targets.
    return torch.tensor([256,*intro,*body[:-1]]),torch.tensor([-100]*len(intro)+list(body))


class Tiny(nn.Module):
    def __init__(self):
        super().__init__()
        self.emb=nn.Embedding(257,24)
        self.gru=nn.GRU(24,48,batch_first=True)
        self.out=nn.Linear(48,256)

    def forward(self,x):
        return self.out(self.gru(self.emb(x))[0])


def loss(model,batch):
    x,y=zip(*batch)
    inputs=nn.utils.rnn.pad_sequence(x,batch_first=True,padding_value=256)
    labels=nn.utils.rnn.pad_sequence(y,batch_first=True,padding_value=-100)
    return nn.functional.cross_entropy(model(inputs).transpose(1,2),labels,reduction="sum")/(labels!=-100).sum()


def fingerprint(obj):
    return hashlib.sha256(json.dumps(obj,ensure_ascii=False,sort_keys=True).encode()).hexdigest()


def study(train,test,reps,seeds):
    norm=lambda x:" ".join(x["text"].casefold().split())
    if not train or not test or set(map(norm,train))&set(map(norm,test)):
        raise ValueError("Provide separate non-overlapping training and held-out passages.")
    if len({r["stage"] for r in train})<2:
        raise ValueError("The training comparison requires at least two stages.")
    torch.set_num_threads(2)
    encoded={f:[encode(r,f) for r in train] for f in [False,True]}
    evaluation={f:[encode(r,f) for r in test] for f in [False,True]}
    results=[]
    for seed in range(seeds):
        rng=random.Random(450+seed)
        shuffled=list(range(len(train)))*reps
        rng.shuffle(shuffled)
        for staged in [False,True]:
            order=sorted(shuffled,key=lambda i:train[i]["stage"]) if staged else shuffled
            for framed in [False,True]:
                torch.manual_seed(250+seed)
                model=Tiny()
                opt=torch.optim.AdamW(model.parameters(),lr=.005,weight_decay=0)
                curve=[]
                @torch.no_grad()
                def measure(step):
                    model.eval()
                    values=[]
                    for view in [False,True]:
                        batch=evaluation[view]
                        total=0
                        count=0
                        for j in range(0,len(batch),8):
                            chunk=batch[j:j+8]
                            size=sum((y!=-100).sum().item() for _,y in chunk)
                            total+=loss(model,chunk).item()*size
                            count+=size
                        values.append(total/count/math.log(2))
                    curve.append([step,*values])
                    model.train()
                measure(0)
                stride=max(1,len(order)//12)
                print(f"Seed {seed+1} / {seeds} · {'staged' if staged else 'mixed'} · {'prefaced' if framed else 'plain'}",flush=True)
                for t,i in enumerate(order,1):
                    opt.zero_grad(set_to_none=True)
                    objective=loss(model,[encoded[framed][i]])
                    objective.backward()
                    nn.utils.clip_grad_norm_(model.parameters(),1.)
                    opt.step()
                    if t%stride==0 or t==len(order):
                        measure(t)
                results.append(dict(seed=250+seed,staged=staged,framed=framed,order=order,curve=curve))
    return dict(train_hash=fingerprint(train),test_hash=fingerprint(test),train=len(train),test=len(test),
                parameters=sum(p.numel() for p in model.parameters()),passes=reps,seeds=seeds,torch=torch.__version__,
                columns=["step","plain_test_bits_per_byte","prefaced_test_bits_per_byte"],runs=results)


if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("--train")
    p.add_argument("--test")
    p.add_argument("--passes",type=int,choices=[1,2,4,8],default=2)
    p.add_argument("--seeds",type=int,choices=[1,3,6],default=3)
    p.add_argument("--output",required=True)
    a=p.parse_args()
    if bool(a.train)!=bool(a.test):
        p.error("Provide both training and held-out files.")
    if a.train:
        train,test=read(a.train),read(a.test)
    else:
        train=[r for i,r in enumerate(demo()) if i%6<4]
        test=[r for i,r in enumerate(demo()) if i%6>=4]
    result=study(train,test,a.passes,a.seeds)
    result["source"]="custom" if a.train else "illustrative"
    with open(a.output,"x",encoding="utf8") as f:
        json.dump(result,f,allow_nan=False,indent=2)
    print("RESULT "+str(Path(a.output).resolve()))
