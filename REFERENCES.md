# Research notes · December 13, 2026

This is a focused reading list for the measured question. It is not a systematic review or a claim that the field has reached consensus. The linked preprints report their authors' findings. Results from different interventions are not interchangeable.

For comparative vocabulary data, infancy, adult performance and aging see [Learning curves and sources](docs/LEARNING.md).

## Timing and order

- [When Should We Introduce Safety Interventions During Pretraining?](https://arxiv.org/abs/2601.07087) (2026 preprint). The preferred start time varied with decoding and later training. Some settings favored intervening after an initial phase. Others favored intervening from the start. These data interventions differ from rearranging a small set of fine-tuning examples.
- [Curriculum Learning for LLM Pretraining: An Analysis of Learning Dynamics](https://arxiv.org/abs/2601.21698) (2026 preprint). The tested curricula affected time spent in learning phases. Several differences diminished at larger scales. The study did not establish a universal ordering for safety.
- [Beyond Safe Data: Pretraining-Stage Alignment with Regular Safety Reflection](https://arxiv.org/abs/2606.19168) (November 2026 revision). The authors study explicit reflection during pretraining. Their intervention changes the learning signal itself. Our two schedules hold training texts constant.
- [How far does alignment midtraining generalize?](https://openai.com/safety-alignment/how-far-does-alignment-midtraining-generalize/) (OpenAI research report). In these preliminary experiments, some effects weakened after later training or failed to transfer to broader evaluations. That makes out-of-distribution evaluation essential.

## Measurement and model choice

- [XSTest](https://arxiv.org/abs/2308.01263) studies excessive refusals of benign questions with risky-looking language. The six ambiguous safe examples in this workbench are a small local check. They are not the XSTest benchmark.
- [Refuse without Refusal](https://arxiv.org/abs/2609.04714) (2026 preprint) separates boilerplate refusal wording from its rationale. The reported false-refusal effects are a reason to inspect actual completions. A regex cannot judge the safety or utility of the full answer.
- [LoRA](https://arxiv.org/abs/2106.09685) introduces low-rank adaptation with frozen pretrained weights. [GPT-2 model card](https://huggingface.co/openai-community/gpt2) describes the base language model. A small text-completion model may struggle with instruction following regardless of curriculum.
- [SciPy permutation test documentation](https://docs.scipy.org/doc/scipy/reference/generated/scipy.stats.permutation_test.html) describes paired sample permutations and sign changes. The project uses an explicit enumeration and compares it with an independent integer reference in unit tests.

These sources motivate testing. None confirms a 4.5-fold advantage for this app's schedule. The older psychology bibliography and earlier interpretation are preserved in [the historical archive](archive/pre-lab/REFERENCES.md).

## Preserving disagreement

[The Perspectivist Paradigm Shift](https://aclanthology.org/2024.naacl-long.126/) examines assumptions behind combining human labels. Legitimate differences in interpretation may survive careful review. This motivates retaining minority proposals and votes even when the exported corpus contains one version.
