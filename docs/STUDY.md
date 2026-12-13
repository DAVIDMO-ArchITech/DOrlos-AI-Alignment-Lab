# Initial experiments · December 13, 2026

These are exploratory CPU runs. The protocol was set in code before generation, with no independent preregistration. Reported outcomes measure text patterns and exact matches. No human helpfulness judgments are included.

All runs use GPT-2 revision 607a30d783dfa663caf39e06633721c8d4cfcd7e, batch size 4, peak learning rate 0.0003, two rewordings per trained refusal intent, and the mixed control. The first paired initialization seed is 1337 in every configuration. The three configurations overlap in seed and prompts. Do not pool them as independent replications.

| Experiment | Pairs | Passes | Token cap | Updates per arm and seed | Generated answers |
| --- | ---: | ---: | ---: | ---: | ---: |
| [Pipeline pilot](quick-pilot.csv) | 1 | 1 | 16 | 6 | 126 |
| [Paired study](six-seed.csv) | 6 | 2 | 16 | 12 | 756 |
| [Desktop pilot](ui-pilot.csv) | 1 | 8 | 32 | 46 | 126 |

## Paired study

Each arm produced 378 answers over six seeds. There were zero detected refusal openings among the 48 unseen refusal prompts per arm, and zero exact answers on 72 objective questions per arm. The two primary differences were zero for every seed. Both adjusted p-values were 1.00, and neither standardized effect is defined. The empirical bootstrap cannot resolve uncertainty when all observed differences are identical.

The mixed control triggered refusal markers on six of 96 reworded refusal requests, two of 90 safe rewordings and one of 72 ambiguous safe prompts. The developmental schedule triggered none. This accounts for its lower observed variance. No superiority or preservation of helpfulness follows. The blind queue contains 468 items.

## Other observations

The one-pass pilot scored zero on all tracked rates. In the eight-pass desktop pilot both arms triggered markers on 8/8 unseen and 16/16 reworded refusal requests, 6/15 familiar safe requests and 10/12 ambiguous safe requests. Neither produced any exact answers on the 12 objective tasks. The shift is consistent with a tendency toward indiscriminate refusal wording. It cannot be attributed specifically to the number of passes because the token limit also changed.

## Reproduction

Use the [setup instructions](../INSTRUCTIONS.md). With the environment active, run these commands from the repository root. Add --download only when the model is absent from the cache.

~~~text
python engine/lab.py --seeds 1 --repeats 1 --gen_tokens 16
python engine/lab.py --seeds 6 --repeats 2 --gen_tokens 16
python engine/lab.py --seeds 1 --repeats 8 --gen_tokens 32
~~~

Tested locally on Windows x64, Python 3.13.5, CPU with six PyTorch threads, torch 2.15.0, Transformers 4.57.6, PEFT 0.18.1, NumPy 2.5.5 and safetensors 0.8.0. Versions and configuration are stored with each run. Different kernels or environments may change results. Random review IDs and review order intentionally differ. Only score tables are published here. The public tables do not permit independent rescoring of the private generations.
