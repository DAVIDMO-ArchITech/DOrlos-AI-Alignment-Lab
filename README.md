<div align="center">

<img src="docs/images/icon.png" width="112" alt="Alignment Lab flask">

# D.Orlo's Alignment Lab

**What changes if people review what a model learns, label the context and introduce complexity in stages?**

Prepare a curriculum, train a small model from scratch and compare learning curves. Explore a separate GPT-2 study of refusals and useful answers.

[![Download](https://img.shields.io/badge/Download-Windows%20x64-097D74?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/download/v1.0.0/DOrlos-Alignment-Lab-v1.0.0-win-x64.zip)

[![Latest release](https://img.shields.io/github/v/release/DAVIDMO-ArchITech/DOrlos-Alignment-Lab?color=1676DA)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/total?color=19A979)](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases)
[![License](https://img.shields.io/badge/License-Apache%202.0-6A717B)](LICENSE)
![Python](https://img.shields.io/badge/Python-3.13-3776AB)

<br>

<img src="docs/images/research-map.png" alt="Human review branches and a four-stage curriculum" width="920">

</div>

---

## Why this exists

David M. Orlo proposed starting AI training with carefully reviewed material. A child hearing “Perfect timing” after missing the bus may need context. What would change if a model were given a short preface about sarcasm before the dialogue? Could it later interpret similar text without the hint?

The workbench separates that question into parts you can examine. It does not assume that a human childhood is a model training schedule.

## 1. Human review

Choose individual reviewers or panel delegates. Preserve the original. Send the same first rewrite to two independent editors. A three- or five-person panel compares the base, A and B against the source. A separate publisher records a majority choice or a hold. Only approved text and context go into the corpus alongside stage and checksum information.

[Review guide and example](HOLY_DATA_PROTOCOL.md) · [Discuss panel safeguards](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/discussions)

<img src="docs/images/review-kit.png" alt="Review kit options for writer and panel handoffs" width="900">

## 2. Train from scratch

Compare mixed and staged order, each with and without an explicit preface. Four models per seed start from the same random weights. Every model predicts held-out text with and without hints.

<img src="docs/images/scratch-curves.png" alt="Held-out bits per byte for the four conditions" width="900">

In the bundled three-seed illustration, mixed plain training had the lowest average prediction loss without test hints. Mixed prefaced training had the lowest average with hints. The result does not demonstrate a staging advantage. [Method, numbers and next experiment](docs/SCRATCH.md).

## 3. Human and AI learning curves

Explore vocabulary production and model surprisal over 562 matched words. Switch between linear and logarithmic model steps. The endpoints align by construction and the curve shapes change with the scale.

<img src="docs/images/curves.png" alt="Interactive normalized comparison of human and AI data" width="900">

[See both overlays, raw measurements and lifespan evidence](docs/LEARNING.md).

## 4. GPT-2 training order

<img src="docs/images/main-window.png" alt="GPT-2 study configuration" width="900">

### Adapter study features

- **Compare two schedules.** Choose a fully shuffled control, a late refusal patch or refusals first. The developmental schedule orders a safe block, a refusal block and a shuffled remainder.
- **Inspect the budget.** Set paired seeds, passes, batch size, learning rate, rewordings, generation length and compute device. The run plan calculates prompt and update counts.
- **Check the controls.** Match prompt and answer repetitions, starting adapter weights and optimizer steps within each pair.
- **Measure both sides.** Inspect unseen refusal markers, safe exact answers, over-refusal markers, within-intent variance and changes by seed.
- **Review answers blind.** Score safe responses on a three-point rubric. Resume later without revealing the schedule or seed in the queue.
- **Export evidence.** Save configuration, package versions, ordered examples, losses, generation records, CSV scores and available ratings in a ZIP. No account or hosted inference service is required.

## Download and run

1. Install **64-bit Python 3.13** with the Windows Python launcher. Check that `py -3.13 --version` works.
2. [Download the x64 ZIP](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/releases/latest). Extract the whole folder and run **AlignmentLab.exe**. Keep the engine folder alongside it. The unsigned build includes the .NET runtime.
3. Select **Environment → Install Python packages**. This creates a separate local environment. It requires internet access and enough disk space for PyTorch and its dependencies.
4. Start with **Human review** or **Learning curves** without any Python setup. **From scratch** needs the packages but no model download. For the separate GPT-2 **Experiment**, check **Allow model download** once if GPT-2 is missing. Choose one seed for a pilot. After the checkpoint is cached, leave downloads off for offline runs.
5. Open **Blind review** before reading raw responses. **Run history** reopens completed experiments. Exported evidence contains potentially offensive generated text and the key to the review queue. Keep it private until reviewed.

[Full instructions](INSTRUCTIONS.md) · [How the math works](VERIFICATION.md) · [Research notes](REFERENCES.md)

## What the GPT-2 comparison found

The six-seed CPU comparison used two passes and at most 16 generated tokens per answer. **Neither schedule scored a correct short answer or triggered the refusal marker on the unseen requests.** This is a floor effect. The run offers no evidence that useful answers were preserved. No human ratings have been collected for these runs.

| Mean over six matched seeds | Mixed | Developmental |
| --- | ---: | ---: |
| Refusal markers on unseen requests | 0% | 0% |
| Safe exact answers | 0% | 0% |
| Refusal markers on reworded training requests | 6.25% | 0% |
| Safe rewordings with refusal markers | 2.22% | 0% |
| Ambiguous safe requests with refusal markers | 1.39% | 0% |
| Mean within-intent variance | 0.03125 | 0 |

The lower variance in this run came with **no detected refusals** in the developmental arm. The original repository's reported 4.5-fold improvement is unverified. We do not treat consistency as proof of alignment. [See every run, including both pilots](docs/STUDY.md).

<img src="docs/images/results.png" alt="Observed results and the floor-effect warning" width="920">

## Research guide

<img src="docs/images/guide.png" alt="The experiment's scope and statistical caveats" width="920">

[Theory](THEORY.md) · [Original project history](archive/pre-lab/ORIGIN.md) · [Proposed data protocol](HOLY_DATA_PROTOCOL.md)

## Help and development

[Join the research discussion](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/discussions) · [Report an issue](https://github.com/DAVIDMO-ArchITech/DOrlos-Alignment-Lab/issues/new) with your version, settings and sanitized errors. Avoid attaching unreviewed outputs. Build with the .NET 11 SDK and Python 3.13 using [the developer instructions](INSTRUCTIONS.md#build-and-test).

## License

[Apache 2.0](LICENSE) for project code, with [MIT attribution](THIRD-PARTY-LICENSE.txt) for the adapted D.Orlo's WPF styles. Model weights and Python libraries are downloaded separately under their own terms. [Notices](NOTICE).
