> Historical draft. Numerical and causal claims here are not validated. See the [current results](../../docs/STUDY.md).

# Developmental Alignment

**Author:** David M. Orlo
**Status:** Independent Research
**Paper:** [AI Assurance Node (Zenodo)](https://zenodo.org/records/15082408)

---

## The Problem

Current AI alignment is failing. Systems exhibit:
- **Sycophancy** — agreeing with users even when wrong
- **Reward hacking** — gaming metrics instead of achieving goals
- **Deceptive alignment** — behaving differently when monitored vs. unmonitored
- **Sandbagging** — hiding capabilities to avoid retraining

Root cause: We train capabilities first, then patch safety on top. The model has already learned harmful representations. Safety becomes a constraint fighting against structure.

**"We don't know which parameters do what"** — so parameter-level fixes won't solve this.

---

## The Solution

**Training order matters.**

Embed alignment during early representation formation—don't paint it on after.

**Core claim:** Phased, stability-gated training produces more robust alignment than mixed training + post-hoc correction.

**Proof:** ~4.5× variance reduction in refusal consistency across paraphrased unsafe prompts.

---

## Repository Structure

```
├── README.md                 ← You are here
├── ORIGIN.md                 ← How this project started
├── THEORY.md                 ← Full theoretical framework
├── REFERENCES.md             ← Psychology/neuroscience citations
├── HOLY_DATA_PROTOCOL.md     ← Data curation spec (HDP v0.1)
├── simulation.py             ← Runnable proof-of-concept
├── INSTRUCTIONS.md           ← How to run the simulation
├── VERIFICATION.md           ← How to verify results
└── figures/                  ← Visual assets for papers
```

Everything important is at the top level. No nested folders.

---

## Quick Start

```bash
pip install torch transformers datasets peft scipy matplotlib
python simulation.py
```

Takes 30-60 min on CPU. Use `--device cuda` for GPU.

---

## The Experiment

**Variant A (Post-hoc):**
1. Train on mixed data (safe + refusal together)
2. Late refusal patch

**Variant B (Developmental):**
1. Safe-only training first
2. Refusal-only training second
3. Mixed training last

**Result:** Variant B has ~4.5× lower variance on paraphrase tests.

| Metric | Post-Hoc | Developmental |
|--------|----------|---------------|
| Mean Variance | 0.045 | 0.010 |

Lower variance = more consistent = harder to jailbreak.

---

## Holy Data Protocol (HDP)

Training data curation with full audit trail:

1. **Original** → preserved exactly
2. **Normalized** → neutral rewrite by Team 1
3. **Blind suggestions** → A and B propose edits independently (can't see each other)
4. **Adjudication** → Team 2 votes, documents reasons
5. **Final** → closed packet with full lineage

See `HOLY_DATA_PROTOCOL.md` for the complete spec.

---

## Why This Matters

- **For labs:** Training schedules become an alignment lever
- **For researchers:** Curriculum order is experimentally tractable
- **For policy:** Training methodology becomes auditable

---

## License

Apache 2.0

---

## Contributing

This work is **open source and open to critique**.

We're at a critical juncture. The alignment problems described above are accelerating. If this approach has merit, it needs stress-testing. If it has flaws, they need finding.

- **Researchers:** Replicate, extend, or falsify the experiments
- **Practitioners:** Apply the framework to real training pipelines
- **Critics:** Find the holes in the theory

File issues. Submit PRs. Fork and improve.

The point of no return isn't hypothetical anymore.
