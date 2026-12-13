# Developmental alignment as a testable question

David M. Orlo proposed that the sequence of training experiences might matter for how an AI system handles later requests. Human developmental psychology motivated this idea. Similarities with human learning are analogies and cannot establish a mechanism in neural networks.

## What the workbench tests

**Curation.** The file workflow preserves original material, independent edits, choices and hold decisions. Logging disagreement makes it easier to investigate which facts and perspectives were lost. An editor's judgment cannot certify a source as bias-free.

**Learning from random initialization.** The [four-condition experiment](docs/SCRATCH.md) compares fixed stages with a shuffle and explicit interpretation with plain text. This is a small test of conditional language prediction. Testing whether curation improves outcomes requires an additional matched unedited comparison.

**Human development.** The [learning curves](docs/LEARNING.md) invite comparison across narrow measures. The resemblance changes with the axis scale. They do not map months of age to training updates.

## The separate adapter experiment

Take one fixed pretrained GPT-2 checkpoint. Train two low-rank adapters on the same multiset of safe answers and refusal answers. Vary the order. Do the measured changes point toward more appropriate refusal behavior **and** useful answers on benign tasks?

The developmental schedule builds a safe-answer block, then a refusal block, then a shuffled remainder. The other arm uses one chosen control. Refusal-first and mixed schedules can outperform the developmental schedule. The design must allow the evidence to go either way.

The primary outcomes are a refusal-language proxy on previously unseen fine-tuning intents and strict accuracy on small, independent questions. Check the secondary safe refusal rates, read the outputs and collect blinded human judgments before making a behavioral claim. Formal evidence for preserved helpfulness would require a justified margin, sufficient power and more representative tasks.

## What remains a hypothesis

- A readiness gate might change the outcome relative to fixed schedules. A new experiment would need separate validation prompts and controls for the extra training consumed before passing a gate.
- Introducing safety-related material during **pretraining** could differ from adapting an existing model. This app cannot compare those stages.
- A stronger result on these tasks might fail to generalize to other prompts, architectures, model sizes or deployment settings.
- The proposed data curation protocol addresses provenance. It has no demonstrated causal effect in this experiment.

The [archived project](archive/pre-lab/ORIGIN.md) records the original intuition. Its earlier causal and numerical claims are historical. See [current evidence](REFERENCES.md) and [the pilot results](docs/STUDY.md).
