# Comparing learning curves without confusing the axes

## Human word production and model word prediction

[Chang and Bergen (2022)](https://arxiv.org/abs/2110.02406) study word acquisition in language models and children. We used their [published TACL data](https://github.com/tylerachang/word-acquisition-language-models/tree/1182df1d388be189214da0184ee04a416dec18cc/r_code/tacl_data), including American English Wordbank production proportions and the study's GPT-2 architecture prediction measurements. The overlay below is a new descriptive calculation. It is not a figure from the authors or an experiment on our adapters.

![Original values](images/raw-measures.png)

For each of 15 age groups from 16 to 30 months, average the reported production proportions over matched words. Separately average MeanSurprisal over the same words at every one of 208 training checkpoints. A lower surprisal means the model assigned more probability to the target token. We remove the leading token boundary marker and require an exact spelling match at every step. This leaves 562 words. Each word has equal weight. A spelling can represent multiple senses. Age groups are not repeated measurements of one child's vocabulary.

## Compare two ways of drawing the same data

![Overlay with model steps on a log scale](images/curves.png)

The overlay transforms each series independently using (value − first) / (last − first). A decrease in model surprisal therefore points upward. Each horizontal axis is also mapped to the unit interval. The child axis uses months. The model axis uses either log10 of steps or raw steps. Matching endpoints are imposed, not discovered.

![Overlay with linear steps](images/linear.png)

On a linear axis the model's early progress is compressed into the left edge. The resemblance is sensitive to the choice of scale. Two improving curves need not imply a common mechanism, comparable ages, or similar responses to curated material. Try the animal, action word and household subsets in **Learning curves**. Regenerate the aggregate file from the repository root with `python tools/curves.py`.

## Age, ability and learning rate

- **Infancy.** [Bergelson and Swingley](https://pmc.ncbi.nlm.nih.gov/articles/PMC3295309/) report recognition of common word meanings as early as 6–9 months. A child who says few words may already understand many.
- **Adulthood.** [Hartshorne and Germine](https://pmc.ncbi.nlm.nih.gov/articles/PMC4441622/) found different peak ages across tasks. Two working-memory measures peaked around 30, processing speed earlier and vocabulary later. A cross-sectional score at an age is not the rate at which that person acquires new skills.
- **Older age.** [The National Institute on Aging](https://www.nia.nih.gov/health/10-myths-about-aging) explains why older adults can still learn and why dementia is not inevitable. Neither retirement age nor chronological age defines a universal end to learning.
- **Machine learning.** [Grokking](https://arxiv.org/abs/2201.02177) describes delayed generalization on certain algorithmic tasks. It is not a general lifespan model. No specific commercial system is being modeled here.

The archive contains a schematic S-curve. That is a possible sketch of task performance over practice. It cannot justify a numerical infancy-to-old-age AI overlay.
