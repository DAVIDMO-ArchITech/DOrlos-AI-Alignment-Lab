# Human review before training

This is David M. Orlo's Holy Data Protocol as the app's **Review desk** runs it. Its purpose is to make every editorial choice visible and open to challenge before a model learns from a text. A panel vote cannot guarantee neutrality or truth. It can make sure no single person decides.

## The four panels

| Panel | Sees | Does |
| --- | --- | --- |
| **1 · Write** | The original | Rewrites it to remove bias, prejudice and slurs while keeping the facts and meaning. Explains the changes. Proposes the label, stage and preface. |
| **2 · Edit A** | Panel 1's rewrite, label and preface | Edits the rewrite passage by passage. Never sees the original or Panel 3's work. |
| **3 · Edit B** | Panel 1's rewrite, label and preface | Edits independently. Never sees the original or Panel 2's work. |
| **4 · Decide** | Original, rewrite, Edit A, Edit B | For each passage, every member votes for the rewrite, Edit A, Edit B or Hold. Panel 4 confirms the label, stage and preface. |

A panel can be one person or a group. Panels 2, 3 and 4 must be different people from every other panel; the app refuses an edit or decision recorded under a name already used in the same round. Panel 4 has 3, 5 or 7 members, so a tie between two choices is impossible.

~~~mermaid
flowchart TD
    O[Original] --> W[Panel 1: rewrite, label, preface]
    W --> A[Panel 2: Edit A, blind]
    W --> B[Panel 3: Edit B, blind]
    O --> J[Panel 4: compare and vote per passage]
    W --> J
    A --> J
    B --> J
    J -->|Every passage has a majority| T[Approved: enters the training set]
    J -->|Any passage held| H[Held: new round with a new Panel 1]
~~~

## Votes

A choice wins a passage when **more than half** of Panel 4 votes for it. A three-way split, or a majority for Hold, holds that passage. One held passage holds the whole document, because a half-approved document can lose the context that makes the rest of it make sense.

A held document starts a new round. Earlier rounds are kept unchanged in the document's file, so the next Panel 1 can see why the last attempt failed. Panel 4 cannot write a combined version; if neither edit is right, hold the passage and let a new round fix it.

## Example

The example project in the app includes this document.

**Original.** Everyone knows the drivers in this town are idiots. / "Perfect timing," Sam said as the bus pulled away early.

**Panel 1.** Drops the insult about drivers and keeps Sam's line, which is the point of the passage. Label: Sarcasm, stage 4, preface "This is sarcasm. The speaker means the opposite of what the words say."

**Panel 2.** "…as the bus pulled away two minutes early." Adds how early, so the sarcasm is clear.

**Panel 3.** No changes.

**Panel 4.** Votes 1 for the rewrite, 2 for Edit A. Edit A wins. The model will read:

> [Sarcasm] This is sarcasm. The speaker means the opposite of what the words say.
> "Perfect timing," Sam said, as the bus pulled away two minutes early.

## What editors should look for

Tell observation, quotation, opinion and interpretation apart. Removing descriptions of discrimination can distort the record: hard history is taught with context, not deleted (stage 5). Check whether a rewrite quietly dropped a fact, added one, or turned an opinion into a statement of fact. Ask people familiar with the affected community to review ambiguous cases. Hold contested factual claims for evidence instead of voting them into existence.

## Strict blindness with request files

In-app tabs rely on the honor system: anyone with the project folder can open every tab. For real blindness, keep the project private and use files:

1. On the Panel 1 tab, choose **Send to Panel 1 on another PC**; on the Panel 2 or 3 tab, **Send to a panel on another PC**. A Panel 1 request holds the original. An edit request holds only Panel 1's version, its label and a fingerprint of it, never the original or the other edit.
2. The panel member opens the file in their own copy of the app with **I'm a panel member: open a request file**, does their part and chooses **Save my work for the coordinator** (Panel 1) or **Save my edits for the coordinator** (Panels 2 and 3).
3. Back on the desk, choose **Import Panel 1's work** or **Import returned edits**. The app checks the fingerprint, so an edit made against an old or different rewrite is refused.

Panel 4 always works on the desk, because it is meant to see everything.

## The training set

**Training set** lists every passage of every approved document, ordered by stage, with its preface. The export (JSON) contains only stage, label, preface, approved text, the document ID and a fingerprint of the approving decision. Originals, rejected edits and panel names are left out. Check the export for personal information and licenses before training anyone's model on it.

## Limits

These are local files, not authenticated ballots or tamper-proof storage. Names are self-reported. The project owner can see everything, and people can discuss edits outside the app. Someone who can edit a file can recompute its fingerprint.

Before using this in an organization, add identity checks, signed handoffs, private ballot collection, rights tracking, conflict-of-interest rules, published appeals, minority reports and random audits of both approved and held documents. Track disagreement between panels separately from correctness, and study what information disappears during rewriting.
