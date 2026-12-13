# From scratch · a controlled miniature study

**Question.** Does a text model make different predictions when people control the order and provide explicit context before each passage?

The model starts from random weights. No GPT checkpoint or pretrained tokenizer is used. UTF-8 byte IDs 0–255 and a start marker feed a 24-dimensional embedding, a 48-unit gated recurrent network and a 256-way linear output. It has 29,368 trainable parameters. Each passage starts with fresh hidden state, while learned weights carry forward.

~~~mermaid
flowchart LR
    C[Training corpus] --> M[Mixed order]
    C --> S[Stage order]
    M --> A[Plain]
    M --> B[Prefaced]
    S --> D[Plain]
    S --> E[Prefaced]
    A --> T[Two held-out tests]
    B --> T
    D --> T
    E --> T
    T --> U[No hint]
    T --> V[Context supplied]
~~~

## How to run it

1. Open **From scratch**. The chart initially shows a bundled experiment with 24 hand-authored illustrative passages. No real panel approval is claimed. Four per stage train the model and two per stage are held out. The first two settings control the next run.
2. Select **Train from scratch**, or choose two .corpus.json files exported from **Training set** after the [human review](../HOLY_DATA_PROTOCOL.md). **Train a small model from scratch** on that page makes the two files for you. Keep source families disjoint across files. Stages run from 1 to 6; stage 6 (real world) passages have no preface and are read the same way in both preface arms. At least two training stages are required. Inputs are capped at 2,048 UTF-8 bytes per passage including its preface. Exact normalized body duplicates across the split are rejected. Near-duplicates require human checking.
3. The app saves a .scratch.json under the local runs folder. Use **Run history** to reopen it. The file contains content digests, settings, orders and curves. Keep the corresponding corpora separately for reproduction. It stores neither private source documents nor model weights.

## Protocol

For each seed, shuffle the repeated training indices. Stable sorting that same permutation by stage produces the staged arm. Their relative order within each stage therefore agrees. Both preface variants use exactly the same indices. Seeds start at 250 for initialization and 450 for ordering. All four arms restart at identical weights within a seed. AdamW with zero weight decay uses learning rate 0.005, gradient norm cap 1 and one update per passage.

A prefaced input contains the context label, a period and space, the human-written preface, a newline and then the passage. The target is always the body bytes. The preface changes the available context and computation, but contributes no direct target loss. Training weights each passage equally. Evaluation sums negative natural-log probabilities over body bytes, divides by the total body byte count and divides by ln(2). This produces bits per byte. A uniform distribution over 256 values gives exactly 8 bits per byte. Lower is better prediction. All four arms receive both test formats.

![Measured curves](images/scratch-curves.png)

## Bundled results

Three matched initializations, two passes and 32 updates per model. These are final averages over the three seeds. [Inspect all 12 traces](scratch-demo.json).

| Order and training input | No test hints | With test context |
| --- | ---: | ---: |
| Mixed, plain | 4.384 | 4.616 |
| Mixed, prefaced | 4.620 | 4.466 |
| Staged, plain | 4.457 | 4.693 |
| Staged, prefaced | 4.630 | 4.533 |

**The lowest mean depended on the test format.** Mixed plain was lowest without hints. Mixed prefaced was lowest with context. Staging did not produce the lowest average in either column. The tiny corpus repeats category prefaces, so recognizing a familiar format can improve prediction. This cannot establish semantic understanding, reduced prejudice or that an AI is safer.

To repeat the bundled run with the lab environment, use `python engine/scratch.py --seeds 3 --passes 2 --output trial.scratch.json`. Use a new output name each time.

## What the next experiment needs

This trial holds the body texts fixed. It does not isolate human curation itself. With permission and careful review, compare unedited and edited versions matched by source, split by document before editing, and vary schedule and preface independently. Include a neutral length-matched preface, unseen phrasings and new writers. Separate validation for readiness decisions from a sealed final test. Measure literal versus intended meaning with blinded judgments, preserve useful answers across groups and investigate where edits erase facts.
