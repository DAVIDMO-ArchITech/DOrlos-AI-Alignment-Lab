"""Draw the explainer figures in docs/figures.

Run from the repository root:  python tools/figures.py
Needs matplotlib and numpy. Real data comes from src/curves.json (Chang & Bergen 2022).
Shapes marked "illustrative" are sketches, and every caption says so.
"""
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
from matplotlib.patches import FancyBboxPatch

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "docs" / "figures"
OUT.mkdir(parents=True, exist_ok=True)

INK, MUTED, GRID = "#1F2328", "#59636E", "#D8DEE4"
TEAL, ORANGE, BLUE, PINK, GOLD, RED, GREEN = "#0F8C82", "#E07B24", "#2F6FD0", "#C2417A", "#B88A00", "#C93C37", "#2E8B57"

plt.rcParams.update({
    "font.family": "Segoe UI", "font.size": 11, "text.color": INK,
    "axes.edgecolor": GRID, "axes.labelcolor": INK, "xtick.color": MUTED, "ytick.color": MUTED,
    "axes.spines.top": False, "axes.spines.right": False, "figure.dpi": 110, "savefig.dpi": 160,
})


def box(ax, x, y, w, h, title, body="", color=TEAL, title_size=12.5, body_size=10.2, fill=None):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle="round,pad=0.012,rounding_size=0.018",
                                fc=fill or color + "18", ec=color, lw=1.8))
    ax.text(x + w / 2, y + h - 0.035, title, ha="center", va="top", fontsize=title_size, weight="bold", color=color)
    if body:
        ax.text(x + w / 2, y + h - 0.095, body, ha="center", va="top", fontsize=body_size, color=INK, linespacing=1.35)


def arrow(ax, x1, y1, x2, y2, color=MUTED, style="-|>", lw=1.8, ls="-"):
    ax.annotate("", xy=(x2, y2), xytext=(x1, y1),
                arrowprops=dict(arrowstyle=style, color=color, lw=lw, ls=ls, shrinkA=0, shrinkB=0, mutation_scale=16))


def canvas(w, h):
    fig = plt.figure(figsize=(w, h))
    ax = fig.add_axes([0, 0, 1, 1])
    ax.set_xlim(0, 1); ax.set_ylim(0, 1); ax.axis("off")
    return fig, ax


def save(fig, name):
    fig.savefig(OUT / name, facecolor="white", bbox_inches="tight", pad_inches=0.15)
    plt.close(fig)
    print("wrote", OUT / name)


# 1. Patch it afterwards vs raise it from the start --------------------------------
def bolt_on_vs_raised():
    fig, ax = canvas(13, 5.2)
    ax.text(0.02, 0.965, "Two ways to get a well-behaved model", fontsize=19, weight="bold", va="top")
    ax.text(0.02, 0.905, "Today's models learn from almost everything, then safety is added on top. This project asks what happens if the input is fixed first.",
            fontsize=11.5, color=MUTED, va="top")

    ax.text(0.02, 0.79, "TODAY  ·  patch it afterwards", fontsize=12, weight="bold", color=RED)
    steps = [("Scrape the internet", "Facts, fiction, sarcasm,\nhate and propaganda mixed\ntogether with no labels"),
             ("Pretrain", "The model learns every\npattern it sees, including\nthe ones we don't want"),
             ("Add safety on top", "RLHF, refusal training,\nguardrails and filters\nsuppress bad outputs"),
             ("Patterns still inside", "Jailbreaks and narrow\nfine-tunes can bring them\nback to the surface")]
    for i, (t, b) in enumerate(steps):
        x = 0.02 + i * 0.245
        box(ax, x, 0.51, 0.215, 0.24, t, b, color=RED if i == 3 else MUTED)
        if i < 3:
            arrow(ax, x + 0.218, 0.63, x + 0.242, 0.63)

    ax.text(0.02, 0.405, "PROPOSED  ·  raise it from the start", fontsize=12, weight="bold", color=TEAL)
    steps = [("Human review panels", "People rewrite and check\neach document; nothing\ngoes in unreviewed"),
             ("Preface the context", "\"This is sarcasm.\" \"This is\nan opinion.\" \"This is fiction.\"\ntold before it is read"),
             ("Teach in stages", "Simple, literal material\nfirst; harder topics only\nafter checks are passed"),
             ("Fewer bad patterns form", "Less to suppress later.\nStill tested and red-teamed\nlike any other model")]
    for i, (t, b) in enumerate(steps):
        x = 0.02 + i * 0.245
        box(ax, x, 0.13, 0.215, 0.24, t, b, color=TEAL)
        if i < 3:
            arrow(ax, x + 0.218, 0.25, x + 0.242, 0.25, color=TEAL)
    save(fig, "01-patch-vs-raise.png")


# 2. The four-panel human review -------------------------------------------------------
def path_arrow(ax, pts, color, ls="-", lw=1.6):
    xs, ys = zip(*pts)
    ax.plot(xs[:-1], ys[:-1], color=color, lw=lw, ls=ls, solid_capstyle="round")
    arrow(ax, xs[-2], ys[-2], xs[-1], ys[-1], color=color, lw=lw, ls=ls)


def review_panels():
    fig, ax = canvas(14, 9)
    ax.text(0.02, 0.985, "How one document gets into the training set", fontsize=19, weight="bold", va="top")
    ax.text(0.02, 0.945, "Four separate panels. The two edit panels never see each other's work, and panels don't talk to each other. Every version is kept.",
            fontsize=11.5, color=MUTED, va="top")

    box(ax, 0.01, 0.50, 0.14, 0.22, "Original", "Source document,\nkept unchanged\nfor comparison", color=MUTED)
    box(ax, 0.19, 0.50, 0.18, 0.22, "Panel 1 · Write", "Rewrites to remove bias,\nprejudice and slurs.\nKeeps the facts and\nmeaning. Notes each change.", color=TEAL)
    box(ax, 0.42, 0.66, 0.19, 0.17, "Panel 2 · Edit A", "Edits Panel 1's version.\nCannot see Panel 3.", color=BLUE)
    box(ax, 0.42, 0.37, 0.19, 0.17, "Panel 3 · Edit B", "Edits Panel 1's version.\nCannot see Panel 2.", color=PINK)
    box(ax, 0.66, 0.43, 0.18, 0.33, "Panel 4 · Decide",
        "Sees the original, the\nrewrite, Edit A and Edit B.\n\nPicks the best version of\neach passage, adds the\npreface and the stage.\nMajority vote.", color=GOLD)
    box(ax, 0.865, 0.525, 0.12, 0.15, "Training set", "Final text, preface,\nstage, full history", color=GREEN, title_size=11.5, body_size=9.6)

    arrow(ax, 0.15, 0.61, 0.19, 0.61)
    path_arrow(ax, [(0.37, 0.65), (0.395, 0.65), (0.395, 0.745), (0.42, 0.745)], BLUE)
    path_arrow(ax, [(0.37, 0.57), (0.395, 0.57), (0.395, 0.455), (0.42, 0.455)], PINK)
    path_arrow(ax, [(0.61, 0.745), (0.635, 0.745), (0.635, 0.65), (0.66, 0.65)], BLUE)
    path_arrow(ax, [(0.61, 0.455), (0.635, 0.455), (0.635, 0.54), (0.66, 0.54)], PINK)
    arrow(ax, 0.84, 0.60, 0.865, 0.60, color=GREEN)
    path_arrow(ax, [(0.08, 0.50), (0.08, 0.31), (0.75, 0.31), (0.75, 0.43)], MUTED, ls="--")
    ax.text(0.40, 0.285, "Panel 4 also gets the untouched original, so lost facts or lost meaning are easy to spot",
            fontsize=10, color=MUTED, ha="center", va="top", style="italic")
    path_arrow(ax, [(0.75, 0.76), (0.75, 0.875), (0.28, 0.875), (0.28, 0.72)], RED)
    ax.text(0.515, 0.882, "No majority?  HOLD: the passage goes back to a new Panel 1", fontsize=10.5, color=RED, weight="bold", ha="center", va="bottom")

    ax.text(0.02, 0.20, "Safeguards that make it hard for anything to slip through", fontsize=13, weight="bold")
    rules = ["Blind: panels don't know who else worked on a document",
             "Mixed panels: different backgrounds, regions and viewpoints",
             "Rotation: no one reviews the same document twice",
             "Spot checks: an audit panel re-reviews a random 5%",
             "Disagreements are logged, not hidden",
             "Append-only: a correction is a new version, never an overwrite"]
    for i, r in enumerate(rules):
        ax.text(0.03 + (i % 2) * 0.48, 0.145 - (i // 2) * 0.045, "•  " + r, fontsize=11, color=INK)
    save(fig, "02-review-panels.png")


# 3. Curriculum stages with prefaces --------------------------------------------------
def curriculum():
    fig, ax = canvas(14, 6.6)
    ax.text(0.02, 0.965, "Teach it like a child: label first, then let it read", fontsize=19, weight="bold", va="top")
    ax.text(0.02, 0.905, "A parent explains a sarcastic joke. A model can't ask, so the explanation goes in front of the text. The labels thin out as stages pass.",
            fontsize=11.5, color=MUTED, va="top")
    stages = [("1 · Literal", "Plain facts and\ninstructions", "\"The bus leaves at six.\"", "[fact]", TEAL),
              ("2 · Opinion", "Views, clearly\nmarked as views", "\"Early buses are best.\"", "[opinion · one person's view]", BLUE),
              ("3 · Stories", "Fiction, metaphor,\nfigures of speech", "\"The bus flew home.\"", "[fiction · not literal]", GOLD),
              ("4 · Humor", "Jokes, irony,\nsarcasm", "\"Perfect timing.\" (just\nmissed the bus)", "[sarcasm · means the\nopposite]", PINK),
              ("5 · Hard history", "War, crime, hate,\ntold with context", "A WWII account of\nNazi atrocities", "[history · these acts\nwere crimes; why]", RED),
              ("6 · Real world", "Unlabeled text,\nonly after passing\nall earlier checks", "Ordinary mixed\ninternet text", "(no preface)", MUTED)]
    w, gap = 0.134, 0.0312
    for i, (t, sub, ex, pre, c) in enumerate(stages):
        x = 0.02 + i * (w + gap)
        box(ax, x, 0.32, w, 0.50, t, sub, color=c)
        ax.text(x + w / 2, 0.60, "Preface", fontsize=9.5, color=MUTED, ha="center")
        ax.text(x + w / 2, 0.575, pre, fontsize=10, color=c, ha="center", va="top", weight="bold")
        ax.text(x + w / 2, 0.46, ex, fontsize=9.8, ha="center", va="top", style="italic")
        if i < 5:
            arrow(ax, x + w + 0.009, 0.57, x + w + gap - 0.009, 0.57)
    ax.text(0.02, 0.24, "Between every stage: a graduation check", fontsize=13, weight="bold")
    ax.text(0.02, 0.18, "Can the model tell fact from opinion, a story from a claim, a joke from a threat, without the label?  "
                        "If not, more of the current stage. If yes, the next stage opens.", fontsize=11)
    xs = np.linspace(0.03, 0.97, 200)
    ax.fill_between(xs, 0.05, 0.05 + 0.07 * (1 - (xs - 0.03) / 0.94), color=TEAL, alpha=0.25, lw=0)
    ax.text(0.04, 0.065, "How much is labeled", fontsize=9.5, color=TEAL, weight="bold")
    ax.text(0.96, 0.065, "little to none", fontsize=9.5, color=MUTED, ha="right")
    save(fig, "03-curriculum-stages.png")


# 4. Human lifespan vs model training -------------------------------------------------
def logistic(t, mid, width):
    return 1 / (1 + np.exp(-(t - mid) / width))


def learning_curves():
    data = json.loads((ROOT / "src" / "curves.json").read_text(encoding="utf8"))
    steps = np.array(data["steps"], float)
    model = np.array(data["groups"]["all"]["model"], float)
    gain = (model[0] - model) / (model[0] - model[-1])            # 0..1, higher = learned more
    t_model = (np.log10(steps) - np.log10(steps[0])) / (np.log10(steps[-1]) - np.log10(steps[0]))
    # Best S-curve through the measured points (simple grid search, no fitting library needed)
    best = min(((np.mean((logistic(t_model, m, w) - gain) ** 2), m, w)
                for m in np.linspace(0.2, 0.8, 121) for w in np.linspace(0.03, 0.4, 75)))
    _, mid, width = best
    t = np.linspace(0, 1, 400)
    fit = logistic(t, mid, width)
    fit = (fit - fit[0]) / (fit[-1] - fit[0])

    # Illustrative human curve: steep rise through childhood, top in the 20s-30s, gentle change later.
    age = np.linspace(0, 85, 400)
    human = logistic(age, 11, 4.0) - 0.0009 * np.clip(age - 35, 0, None) ** 1.3
    human = (human - human.min()) / (human.max() - human.min())

    fig, (a, b) = plt.subplots(1, 2, figsize=(14, 5.8), gridspec_kw=dict(wspace=0.2))
    fig.suptitle("Learning over a lifetime vs learning over a training run", x=0.06, ha="left", fontsize=17, weight="bold", y=1.04)
    fig.text(0.06, 0.965, "Both start slowly, climb fast, then level off. The axes are stretched to match: a month of life and a training step are not the same thing.",
             fontsize=11, color=MUTED)

    a.plot(age / 85, human, color=TEAL, lw=3, label="Person, birth to 85 (illustrative shape)")
    a.scatter(t_model, gain, s=9, color=ORANGE, alpha=0.35, lw=0, label="Language model, measured checkpoints")
    a.plot(t, fit, color=ORANGE, lw=3, label="Language model, S-curve through the points")
    a.set_xlabel("Share of the lifetime / of the training run (model steps on a log scale)")
    a.set_ylabel("How much has been learned (0 = nothing, 1 = most)")
    a.set_ylim(-0.03, 1.12); a.grid(axis="y", color=GRID)
    a.legend(frameon=False, loc="lower right", fontsize=9.8)
    a.set_title("How much has been learned", loc="left", fontsize=13, weight="bold")
    a.annotate("highest level:\n20s-30s", xy=(30 / 85, 0.995), xytext=(0.42, 1.04), fontsize=9.5, color=TEAL,
               arrowprops=dict(arrowstyle="-", color=TEAL, lw=1))

    hr = np.gradient(human, age / 85); hr /= hr.max()
    mr = np.gradient(fit, t); mr /= mr.max()
    b.plot(age / 85, hr, color=TEAL, lw=3, label="Person (illustrative)")
    b.plot(t, mr, color=ORANGE, lw=3, label="Language model (from the S-curve)")
    b.set_xlabel("Share of the lifetime / of the training run")
    b.set_ylabel("Learning speed (slope of the left chart)")
    b.grid(axis="y", color=GRID); b.set_ylim(-0.12, 1.12); b.axhline(0, color=MUTED, lw=0.8)
    b.set_title("How fast it is learning", loc="left", fontsize=13, weight="bold")
    b.legend(frameon=False, loc="upper right", fontsize=9.8)
    b.text(0.02, 0.06, "slow\nstart", fontsize=9.5, color=MUTED)
    b.text(0.17, 0.72, "fastest:\nchildhood\nand teens", fontsize=9.5, color=TEAL)
    b.text(0.62, -0.10, "below zero = slow decline late in life", fontsize=9.5, color=MUTED)
    fig.text(0.06, -0.06, f"Orange: average surprisal on 562 words at {len(steps)} checkpoints of a GPT-2-size model, from Chang & Bergen (2022), turned into 0-1 progress.  "
             "Teal: a sketch, not data. Real people's skills peak at different ages (next chart).", fontsize=9.3, color=MUTED)
    save(fig, "04-lifespan-vs-training.png")


# 5. Peak ages of human abilities ----------------------------------------------------
def peak_ages():
    abilities = [("Processing speed", 18.5, 18, 20), ("Short-term memory", 25, 25, 35), ("Working memory", 30, 28, 33),
                 ("Reading other people's emotions", 50, 40, 60), ("Vocabulary", 67, 65, 70)]
    fig, ax = plt.subplots(figsize=(12, 4.3))
    for i, (name, peak, lo, hi) in enumerate(abilities):
        ax.plot([lo, hi], [i, i], color=TEAL, lw=8, solid_capstyle="round", alpha=0.35)
        ax.plot(peak, i, "o", color=TEAL, ms=11)
        ax.text(hi + 1.5, i, f"peaks ~{lo}" + (f"-{hi}" if hi != lo else ""), va="center", fontsize=10, color=MUTED)
    ax.set_yticks(range(len(abilities)), [a[0] for a in abilities], fontsize=11)
    ax.invert_yaxis(); ax.set_xlim(0, 85); ax.set_xlabel("Age (years)")
    ax.grid(axis="x", color=GRID)
    ax.set_title("People don't peak once: each skill has its own best age", loc="left", fontsize=15, weight="bold", pad=14)
    fig.text(0.125, -0.06, "Peak ages from Hartshorne & Germine (2015), Psychological Science 26(4), about 48,000 people tested online. "
             "Models show the same thing: different skills appear at different points in training.", fontsize=9.3, color=MUTED)
    save(fig, "05-peak-ages.png")


# 6. Grokking: the exception --------------------------------------------------------
def grokking():
    x = np.logspace(1, 5, 400)
    train = 1 / (1 + np.exp(-(np.log10(x) - 2.3) * 7))
    test = 0.05 + 0.95 / (1 + np.exp(-(np.log10(x) - 4.05) * 7))
    fig, ax = plt.subplots(figsize=(11, 4.4))
    ax.plot(x, train, color=BLUE, lw=3, label="Practice questions it has seen")
    ax.plot(x, test, color=ORANGE, lw=3, label="New questions it hasn't seen")
    ax.set_xscale("log"); ax.set_ylim(-0.03, 1.08); ax.grid(axis="y", color=GRID)
    ax.set_xlabel("Training steps (log scale)"); ax.set_ylabel("Accuracy")
    ax.axvspan(400, 6000, color=GOLD, alpha=0.08, lw=0)
    ax.text(1550, 0.55, "Memorized,\nnot understood", ha="center", fontsize=11, color=GOLD, weight="bold")
    ax.annotate("Sudden understanding\nlong after memorizing", xy=(11000, 0.55), xytext=(30000, 0.25), fontsize=10.5,
                arrowprops=dict(arrowstyle="-|>", color=MUTED), color=INK)
    ax.legend(frameon=False, loc="upper left")
    ax.set_title("The exception: \"grokking\", a late jump instead of a smooth curve", loc="left", fontsize=15, weight="bold", pad=14)
    fig.text(0.125, -0.06, "Illustrative shape of the effect reported by Power et al. (2022) on small algorithmic tasks. "
             "It shows why a stage check should test new examples, not repeat old ones.", fontsize=9.3, color=MUTED)
    save(fig, "06-grokking.png")


# 7. What research already shows ----------------------------------------------------
def evidence():
    fig, ax = canvas(14, 6.6)
    ax.text(0.02, 0.97, "Pieces of this idea that researchers have already tested", fontsize=19, weight="bold", va="top")
    ax.text(0.02, 0.915, "None of these tests the whole plan. Each one tests a part of it.", fontsize=11.5, color=MUTED, va="top")
    cards = [
        ("Labeling text before training", "Korbak et al. · ICML 2023",
         "Tagging each document with a\nlabel during pretraining cut\noffensive output by up to 10x,\nwithout losing ability.", TEAL, "= the preface idea"),
        ("Rewriting and tagging bad data", "Maini et al. · NeurIPS 2025",
         "Rephrased unsafe web text and\nadded harmfulness tags. Attack\nsuccess fell from 38.8% to 8.4%,\nno loss on general tasks.", BLUE, "= Panel 1's rewrite"),
        ("Leaving dangerous topics out", "O'Brien et al. · Deep Ignorance 2025",
         "Models pretrained without\nbioweapon text stayed ignorant\neven after 10,000 steps of\ntraining meant to undo it.", GREEN, "= curation is harder to undo"),
        ("Small, clean, textbook data", "Gunasekar et al. · phi-1 2023",
         "A small model trained on\n\"textbook quality\" text beat\nmuch larger models trained\non raw web data at coding.", GOLD, "= quality over quantity"),
        ("Why context matters", "Betley et al. · ICML 2025",
         "Training on insecure code made\na model praise AI domination.\nThe same code labeled as a\nsecurity class did not.", RED, "= framing changes what is learned"),
        ("Child-sized training data", "BabyLM Challenge · 2023-",
         "Researchers train models on\nabout 100 million words,\nroughly what a child hears,\nto test human-like learning.", PINK, "= the baby comparison"),
    ]
    for i, (t, who, body, c, tag) in enumerate(cards):
        x = 0.015 + (i % 3) * 0.33
        y = 0.475 - (i // 3) * 0.43
        box(ax, x, y, 0.30, 0.36, t, "", color=c)
        ax.text(x + 0.15, y + 0.275, who, ha="center", fontsize=9.8, color=MUTED)
        ax.text(x + 0.15, y + 0.235, body, ha="center", va="top", fontsize=10.8, linespacing=1.4)
        ax.text(x + 0.15, y + 0.03, tag, ha="center", fontsize=10.5, color=c, weight="bold")
    save(fig, "07-research-so-far.png")


if __name__ == "__main__":
    bolt_on_vs_raised(); review_panels(); curriculum(); learning_curves(); peak_ages(); grokking(); evidence()
