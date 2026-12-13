# Human review before training

This implementation develops David M. Orlo's Holy Data Protocol into a local file workflow. Its purpose is to make editorial choices visible and contestable. A panel vote cannot guarantee neutrality or truth.

## Who does what

Choose **Individual reviewers** for one writer and two independent editors, or **Panel delegates** for a writing team and two editing teams. Each team selects its own agreed submission and gives it to a delegate. The app stores one ID per team. Internal team deliberation is external. In both modes, a final panel of three or five adjudicators casts one vote per person and a separate publisher records the result.

~~~mermaid
flowchart TD
    O[Source and permission] --> W[First rewrite and context]
    W --> A[Independent edit A]
    W --> B[Independent edit B]
    O --> J[Decision panel]
    W --> J
    A --> J
    B --> J
    J -->|No majority or Hold| H[Preserve decision and return for review]
    J -->|Absolute majority for one candidate| P[Separate publisher]
    P --> V[Verify packet checksum and vote]
    V --> C[Stage, interpretation, preface and approved text]
~~~

## Example

**Source.** Everyone knows the bus is always on time. “Great timing,” Sam said as the bus left early.

**First rewrite.** “Great timing,” Sam said as the bus left early.

**Reason.** The universal statement is unsupported. The quotation and observed event are retained. A reviewer should flag the missing sentence if it serves an intentional literary purpose.

**Context.** Sarcasm. The speaker uses apparent praise to express frustration.

The editor's job is to distinguish observation, attribution, interpretation and uncertainty. Preserve original quotations separately from paraphrases. Removing descriptions of discrimination can distort the record. Mark historical setting or quoted prejudice where relevant and ask people familiar with the affected community to review ambiguous cases. Hold contested claims for evidence rather than voting factual questions into existence.

## Local handoffs

1. Under **Human review → Prepare**, enter a permitted, short source passage, its source reference, contributor and writer IDs, the initial rewrite, a reason, the earliest stage and the interpretation. An optional previous SHA-256 links a correction to a prior packet. Use pseudonyms. Save the kit in a restricted folder.
2. Keep owner.draft.json private. Give only A.request.json to editor A and only B.request.json to editor B. These contain the same base and context, a fingerprint and a lane. The other reviewer's suggestion, source text and identities are omitted. Do not use public issues for blind editing.
3. Each reviewer selects **Suggest edits**, opens their own request and returns an edit file. An unchanged draft is acceptable. Check whether contextual information was removed or an opinion now reads as fact.
4. Select **Decide** and open the owner draft, A edit and B edit in order. The decision panel compares the source, base, A and B, including the context and reasons. Collect ballots privately before entering them. Every vote names Base, A, B or Hold and a reason. More than half of all votes must select the same text. A split, a tie or a majority for Hold blocks training. If a combined version is needed, start a fresh review.
5. The publisher enters a separate ID. The app saves a new .packet.json file containing the full decision and SHA-256. The chosen text comes directly from the candidate. Correct mistakes by creating a successor. Retain all restricted audit files.
6. **Build corpus** checks the packet digest, decision, roles and candidate text and rejects held packets. Separately select training and held-out packets. Each .corpus.json contains stage, context, preface, approved text and packet digest. Inspect the output for personal information and licenses before training. Do not use copies of the same source in both sets.

## Limits and proposed improvements

These are local files, not authenticated ballots or tamper-proof storage. The owner can see the original and all submissions. People can use aliases or discuss edits outside the tool. A person able to modify a file can recompute its checksum. The corpus is an editable derivative. The training worker cannot authenticate its source. Packet checks verify the files supplied together, not a complete history or revocation list.

Before using this in an organization, add independent identity checks, signed handoffs, private ballot collection, rights tracking, conflict-of-interest rules, published appeals, minority reports and random audits of both accepted and rejected passages. Track inter-rater disagreement separately from correctness. Compare source-preserving direct quotation with edited text in separate trials. Evaluate what information disappears during rewriting.
