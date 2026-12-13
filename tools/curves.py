"""Build aggregate comparisons from the public Chang & Bergen TACL data files."""
import csv, json, statistics, collections, urllib.request
from pathlib import Path
from tempfile import TemporaryDirectory

revision="1182df1d388be189214da0184ee04a416dec18cc"
url=f"https://raw.githubusercontent.com/tylerachang/word-acquisition-language-models/{revision}/r_code/tacl_data/"


def build(child,model):
    with open(child,encoding="utf8") as f:
        children={x["definition"]:x for x in csv.DictReader(f)}
    points=collections.defaultdict(dict)
    with open(model,encoding="utf8") as f:
        for row in csv.DictReader(f,delimiter="\t"):
            word=row["Token"].removeprefix("▁")
            if word in children:
                points[int(row["Steps"])][word]=float(row["MeanSurprisal"])
    common=set.intersection(*[set(p) for p in points.values()])
    groups={}
    for category in ["all","animals","action_words","food_drink","people","body_parts","household"]:
        words=sorted(w for w in common if category=="all" or children[w]["category"]==category)
        groups[category]=dict(count=len(words),
            human=[statistics.mean(float(children[w][str(i)]) for w in words) for i in range(16,31)],
            model=[statistics.mean(points[s][w] for w in words) for s in sorted(points)])
    return dict(steps=sorted(points),groups=groups,revision=revision)


if __name__=="__main__":
    with TemporaryDirectory() as tmp:
        paths=[]
        for name in ["child_data/child_american_english_proportions.csv","lm_data/gpt2_surprisals.txt"]:
            paths.append(urllib.request.urlretrieve(url+name,Path(tmp)/Path(name).name)[0])
        Path("src/curves.json").write_text(json.dumps(build(*paths),indent=1),encoding="utf8")
