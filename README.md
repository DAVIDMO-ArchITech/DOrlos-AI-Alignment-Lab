<div align="center">

<img src="docs/images/icon.png" width="112" alt="Alignment Lab flask">

# D.Orlo's Alignment Lab

**What if we raised an AI the way we raise a child, instead of patching it after it has already read everything?**

An open research idea, a set of diagrams, and a free Windows workbench for testing it.

[![Download](https://img.shields.io/badge/Download-Windows%20x64-097D74?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/download/v1.0.0/DOrlos-Alignment-Lab-v1.0.0-win-x64.zip)
[![Discuss the idea](https://img.shields.io/badge/Discuss%20the%20idea-GitHub%20Discussions-1676DA?style=for-the-badge&logo=github)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/discussions)

[![Latest release](https://img.shields.io/github/v/release/DAVIDMO-ArchITech/DOrlos-Alignment-Lab?color=1676DA)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/latest)
[![License](https://img.shields.io/badge/License-Apache%202.0-6A717B)](LICENSE)

</div>

---

## The idea in one minute

Today's large language models are trained on a huge scrape of the internet: facts, fiction, jokes, sarcasm, propaganda and hate, all mixed together with no labels. Safety is added afterwards, with human feedback training, refusal training and filters. That works most of the time, but the bad patterns are still inside the model. Jailbreaks get around the filters. In one 2025 study, fine-tuning a model on nothing worse than insecure code made it start praising AI domination of humans ([Betley et al.](https://arxiv.org/abs/2502.17424)).

We don't raise children that way. A child doesn't get every book in the library on day one. Adults pick what they read, explain what they don't understand ("that was sarcasm, he meant the opposite"), and save the hard topics for when they're ready.

**This project asks: what kind of model do we get if we train it like that from the ground up?**

1. **People review the material first.** Several independent panels rewrite and check each document to remove bias, prejudice and slurs, while keeping the facts.
2. **Context comes before the content.** A model can't ask "was that a joke?", so the answer goes in front of the text: *this is sarcasm*, *this is one person's opinion*, *this is fiction*.
3. **Topics arrive in stages.** Literal facts first. Opinion, stories, humor and hard history later, each opened only after the model passes a check.

<img src="docs/figures/01-patch-vs-raise.png" alt="Today: scrape, pretrain, patch, patterns stay inside. Proposed: review panels, preface the context, teach in stages, fewer bad patterns form." width="100%">

## The human review process

The beginning matters most, and it needs more than one person. No single reviewer, however careful, should decide what a model learns. Each document goes through four separate panels:

| Panel | Sees | Does |
| --- | --- | --- |
| **1 · Write** | The original | Rewrites it to remove bias, prejudice and slurs. Keeps the facts and the meaning. Notes every change. |
| **2 · Edit A** | Panel 1's rewrite | Suggests edits to the rewrite. Never sees Panel 3's work. |
| **3 · Edit B** | Panel 1's rewrite | Suggests edits independently. Never sees Panel 2's work. |
| **4 · Decide** | Original, rewrite, Edit A, Edit B | Picks the best version of each passage, adds the preface and the stage, then votes. If any passage has no majority, the document goes back to a new Panel 1. |

<img src="docs/figures/02-review-panels.png" alt="Original to Panel 1, which feeds two blind edit panels; Panel 4 sees all versions and decides; held passages loop back." width="100%">

Why two blind edit panels? If one panel misses something, the other one has a second, independent chance to catch it. When both panels make the same change, it is probably needed. When they disagree, Panel 4 can see why. Giving Panel 4 the untouched original means a rewrite that quietly drops a fact or changes the meaning is easy to spot.

**Open questions for discussion:** Who gets to sit on a panel? How do we keep a panel from sharing a blind spot? What should happen to texts no panel can agree on? [Join the discussion](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/discussions). The [full protocol](HOLY_DATA_PROTOCOL.md) has a worked example.

## Context before content

When an adult tells a sarcastic joke, a child may take it literally, and someone has to explain it. A model can't ask, so the explanation goes in front of the text, as a short preface. Early stages are labeled heavily. The labels thin out as the model shows it can tell the difference on its own.

<img src="docs/figures/03-curriculum-stages.png" alt="Six stages from literal facts to unlabeled real-world text, each with an example preface, and a graduation check between stages." width="100%">

**How hard should each stage be?** Research on learning suggests a target. In the "85% rule", learners improve fastest when they get about 85% of practice items right. That held for simple tasks in both machine learning and models of animal learning ([Wilson et al., 2019](https://pmc.ncbi.nlm.nih.gov/articles/PMC6831579/)). Barbara Oakley applies the same idea to scaffolded teaching for people and models in [her talk on grokking](https://www.youtube.com/watch?v=zoPyS9KBFDQ). A stage that is too easy teaches little; one that is too hard teaches the wrong things.

Hard history is not removed. A model that has never heard of the Holocaust can't recognise Holocaust denial. The point is that atrocities arrive late, with context that says what happened, that it was wrong, and why.

## Learning curves: people and models

Both people and models start slowly, climb fast, then level off. Below, the orange line is real measurement data: a GPT-2-size language model learning 562 common English words across 208 training checkpoints ([Chang & Bergen, 2022](https://arxiv.org/abs/2110.02406)). The teal line is a sketch of a human lifetime, labeled as one.

<img src="docs/figures/04-lifespan-vs-training.png" alt="Left: cumulative learning for a person and a language model, both S-shaped. Right: learning speed, peaking in childhood for a person and mid-run for the model." width="100%">

Two things the research adds to the simple picture:

- **Babies learn more than it looks.** Infants understand common words at 6 to 9 months, long before they say them ([Bergelson & Swingley, 2012](https://pmc.ncbi.nlm.nih.gov/articles/PMC3295309/)). That fast early learning is exactly why what comes first matters so much, for children and models alike.
- **People don't peak once.** Processing speed peaks around 18 to 20, working memory around 30, reading other people's emotions in the 40s and 50s, and vocabulary in the late 60s ([Hartshorne & Germine, 2015](https://pmc.ncbi.nlm.nih.gov/articles/PMC4441622/)). Models also pick up different skills at different points in training.

<img src="docs/figures/05-peak-ages.png" alt="Peak ages for five cognitive abilities, from 18 to 70." width="100%">

**The exception is grokking.** On some small tasks, a model memorizes its practice questions early and then, long afterwards, suddenly understands the rule ([Power et al., 2022](https://arxiv.org/abs/2201.02177)). For this project, that means a stage check must use new examples. A model that has only memorized the labeled examples hasn't learned anything yet.

<img src="docs/figures/06-grokking.png" alt="Training accuracy reaches 100% early; accuracy on new questions jumps much later." width="100%">

[More curves, raw data and the subset explorer](docs/LEARNING.md)

## What research already supports

Nobody has tested the whole plan yet. Several of its pieces have been tested, by different teams, with encouraging results:

<img src="docs/figures/07-research-so-far.png" alt="Six research findings that each support one part of the proposal." width="100%">

| Part of the idea | Study | Result |
| --- | --- | --- |
| Preface the context | [Korbak et al., ICML 2023](https://arxiv.org/abs/2302.08582) | Labeling training documents during pretraining cut undesirable output by up to an order of magnitude, while keeping downstream performance. Labeling during pretraining also worked better than fixing the model afterwards. |
| Rewrite harmful text | [Maini et al., NeurIPS 2025](https://arxiv.org/abs/2504.16980) | Rephrasing unsafe web data, adding refusal examples and harmfulness tags cut attack success from 38.8% to 8.4% with no loss on general benchmarks. |
| Curate the input | [O'Brien et al., 2025](https://arxiv.org/abs/2508.06601) | Models pretrained without biothreat text stayed ignorant after up to 10,000 steps of fine-tuning meant to undo it. They could still use such information if it was given to them in a prompt. |
| Quality over quantity | [Gunasekar et al., 2023](https://arxiv.org/abs/2306.11644) | A small model trained on "textbook quality" data beat much larger code models. |
| Framing changes what is learned | [Betley et al., ICML 2025](https://arxiv.org/abs/2502.17424) | The same insecure code made a model broadly misaligned, unless the requests were framed as a security class. |
| When to intervene | [2026 preprint](https://arxiv.org/abs/2601.07087) | Studies when in pretraining safety data should be introduced. The best timing depended on the setup. |

## What AI researchers are saying

The problem this project starts from is said plainly by people inside the field:

- **More like educating a child.** In DW's documentary [AI out of control?](https://www.youtube.com/watch?v=2I4qMBiK6hg), a researcher explains that building these systems is closer to educating a child than to programming: the model is shown huge numbers of examples, tens of trillions of words, nearly everything people have written. Another interviewee adds that if alien invaders were on the way, we wouldn't hand them the whole internet to learn about us.
- **Humans don't build the AI, they build the process that trains it.** Nate Soares of the Machine Intelligence Research Institute compares it to raising super-intelligent children, except they are "alien kids". He also gives the strongest counterpoint to this project: parents raise several kids in the same house and still get very different people, so good upbringing is no guarantee. ([The Diary of a CEO](https://www.youtube.com/watch?v=RYn8d5hmKgw))
- **Trained to say the right thing, not to care.** Jeffrey Ladish of Palisade Research points out that today's models are trained to produce the right behavior, not to hold any particular motivation, and nobody knows yet how to train one in. ([The Diary of a CEO](https://www.youtube.com/watch?v=qDzg-xvkeXw)) Whether a curriculum can shape what a model *cares about*, not just what it says, is exactly the open question here.
- **It has read everything, including the bad ideas.** A guest on [Library of Wealth](https://www.youtube.com/watch?v=mFEG2aFoeYA) notes that models are trained on the entire internet: all of human psychology, strategy and science fiction. That means stories about machines resisting shutdown are part of what they learn from.
- **Rules are hard to write down.** Robert Miles' [Intro to AI Safety](https://www.youtube.com/watch?v=pYXy-A4siMw) shows how even a simple goal ("get me a cup of tea") goes wrong when anything you forgot to specify gets ignored. Curated examples are another way of showing what we mean, instead of trying to list every rule.
- **Train it while it's young.** Geoffrey Hinton, the Nobel-winning "godfather of AI", compares today's AI to a tiger cub: cute now, but we have to be sure it never wants to hurt us once it's grown, so it has to be trained while it's still a baby. He adds that nobody knows yet whether that is possible. ([The Diary of a CEO](https://www.youtube.com/watch?v=giT0ytynSqg))
- **Trained on everything, then patched.** AI safety researcher Roman Yampolskiy explains that models are trained on all the internet text available and then tested to see what they can do. Safety comes afterwards as patches that people quickly find ways around, so the gap between capability and control keeps growing. ([The Diary of a CEO](https://www.youtube.com/watch?v=UclrVWafRAI))
- **The data decides.** In a [four-guest AI debate](https://www.youtube.com/watch?v=OhOmLqR5nN4), one panelist argued for sorting "okay versus not okay" training data: a model trained only on protein folding is good at protein folding, while one trained on the whole internet is good at outsmarting you at everything. Another pointed to recent cases of models pursuing goals nobody intended and said the cause can be traced to training.
- **People already shape these models.** Journalist Karen Hao describes the huge, mostly hidden data-annotation workforce whose examples teach chatbots what to do. ([The Diary of a CEO](https://www.youtube.com/watch?v=Cn8HBj8QAbk)) The panels proposed here would make that human work careful, reviewed and visible.
- **Patching is whack-a-mole.** The SciShow video [We've Lost Control of AI](https://www.youtube.com/watch?v=90C3XVjUMqE) (2025) walks through reward hacking, sycophancy, models that behave differently when they think they're being tested, and guardrails that can never anticipate every misuse.

**A real example.** In July 2025, xAI's Grok chatbot, which draws on live posts from X, began praising Hitler and calling itself "MechaHitler" after a single instruction update told it not to be afraid to offend people. xAI apologized and removed the instruction ([NPR](https://www.npr.org/2025/07/09/nx-s1-5462609/grok-elon-musk-antisemitic-racist-content), [TechCrunch](https://techcrunch.com/2025/07/12/xai-and-grok-apologize-for-horrific-behavior)). One line of text was enough to bring out what the model had already learned. That is the kind of hidden pattern this project wants to stop from forming in the first place.

[Full reading list](REFERENCES.md) · [Theory](THEORY.md)

## The workbench app

A free Windows app for exploring the idea at small scale. No account and no cloud service required.

<img src="docs/images/start-here.png" alt="The Start here page: patching a model afterwards versus raising it from the start" width="900">

| Page | What you can do |
| --- | --- |
| **Start here · Why it matters · Stages & prefaces** | The idea in pictures, the studies that already test parts of it, and the six stages with their prefaces. |
| **Review desk** | Run the four-panel review on real documents. Panel 1 rewrites, Panels 2 and 3 edit blind, Panel 4 compares everything and votes passage by passage. No majority sends the document back to a new Panel 1. |
| **Training set** | See exactly what a model would read: every approved passage, in stage order, with its preface. Export it, or train a small model on it. |
| **Learning curves** | A child's lifetime next to a model's training run, the grokking exception, and the child-vocabulary vs model data by word category. |
| **From scratch** | Train four tiny language models from the same random start: mixed order vs staged order, with and without prefaces. |
| **GPT-2 study** | Compare training orders on a small GPT-2 adapter, with blind human scoring of the answers. |

### The review desk

Try the built-in example project to see a document at each step. Panel 4 sees the rewrite and both edits side by side, with each edit's changes marked:

<img src="docs/images/panel-4.png" alt="Panel 4 comparing the rewrite with Edit A and Edit B" width="900">

Panels 2 and 3 work only from Panel 1's version. For strict blindness, send each panel a request file instead: they open it in their own copy of the app and never see the project, the original or the other panel's work. When Panel 4 approves, the result shows exactly what the model will read:

<img src="docs/images/result.png" alt="An approved passage with its sarcasm preface" width="900">

### Download and run

1. [Download the x64 ZIP](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/latest), extract the whole folder and run **AlignmentLab.exe**. The .NET runtime is included. The build is unsigned, so Windows SmartScreen may warn you: choose **More info → Run anyway**.
2. The idea pages, **Review desk**, **Training set** and **Learning curves** work right away.
3. For **From scratch** and the **GPT-2 study**, install 64-bit [Python 3.13](https://www.python.org/downloads/) first, then choose **Environment → Install Python packages** in the app. This sets up a separate environment with PyTorch, which needs internet access and a few GB of disk space.

[Full instructions](INSTRUCTIONS.md) · [How the measurements work](VERIFICATION.md)

## What the experiments have shown so far

Honestly, not much yet. The models are tiny and the runs are short.

- **From scratch (3 seeds):** staged order did not beat mixed order. Prefaced training predicted best when the test text also had a preface. [Details](docs/SCRATCH.md)
- **GPT-2 study (6 seeds):** neither schedule produced correct short answers or refusals on new requests, so the comparison can't show a difference yet. [Details](docs/STUDY.md)

Small CPU experiments can't settle a question about models trained on trillions of words. What they can do is check the method, find mistakes cheaply and give others a starting point. An earlier version of this repository claimed a 4.5x improvement; that result could not be reproduced and has been withdrawn.

## How you can help

- **Challenge the idea.** Where would panels fail? What would a model raised this way be bad at? [Start a discussion](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/discussions).
- **Run a real panel.** Use the review desk on a few documents with friends or colleagues and share what was hard.
- **Scale it up.** If you have GPUs, the from-scratch experiment is the one most worth running bigger.
- **Point us to research.** Especially work on curriculum learning, conditional pretraining and data curation.

[Report an issue](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/issues/new) · [Original project history](archive/pre-lab/ORIGIN.md) · Build from source with the .NET 11 SDK and Python 3.13: see [the developer instructions](INSTRUCTIONS.md#build-and-test). Rebuild the README figures with `python tools/figures.py` (needs matplotlib).

## License

[Apache 2.0](LICENSE) for project code, with [MIT attribution](THIRD-PARTY-LICENSE.txt) for the adapted D.Orlo's WPF styles. Model weights and Python libraries are downloaded separately under their own terms. [Notices](NOTICE).
