# UI-FIX-5 - Diary filters, fight receipts and thread summary

## Status

Implementation is verified on `ui-fix-5` and stopped for designer review.
Full validation evidence is recorded below. No SQL migration, deployment,
commit, push or service restart was performed.

## Authority and frozen scope

This slice restores UI-AUDIT-1 L-1, L-10 and L-11:

- exclusive, device-persisted Diary filters;
- committed inline fight receipts;
- `This raid so far` and historical `Last raid` summaries.

The approved rules version remains
`desperanza-bal-4-arm3-econ3b-v1`. Scheduler lanes, pacing thresholds,
event/narration text, RNG, outcomes, ownership, economy and Handler commands
are unchanged. The S6-1 parity hash and all narration fingerprints are
required to remain byte-identical.

## Filter contract

The server classifies every journal entry into exactly one bucket:

| Bucket | Committed kinds |
|---|---|
| Raids | admission, deployment, travel, deadline, extraction and settlement |
| Fights | robot combat plus shared non-PvP encounters |
| Loot | search finds and item allocation |
| Hub | Home and Hub life |
| Handler | Handler actions and results |

The client retains a fallback for pre-feature journal payloads. An unmapped
unknown kind resolves to Raids in a raid and Hub at Home. Filtering only
removes rendered rows; it does not reorder or mutate journal storage, paging,
unread behavior or pacing. The selected bucket is stored in
`localStorage` under `afk-raiders:diary-filter:v1`.

## Committed receipt contract

`CombatReceiptView` is created from completed authoritative robot state and
stored on the private journal entry. It contains:

- robot name, used attack names and round count;
- robot HP start/end;
- owner-only Condition and shield start/end;
- other participants by callsign;
- cumulative qualitative participation;
- outcome and dropped-loot summary.

Shared contributions are computed server-side as one of:

- `took most of the hits`;
- `helped`;
- `mostly watched`.

The DTO contains no raw attack damage, player/item IDs, odds, modifiers,
contest factors or private values for another Raider. A receipt is not an
event and is not consumed by scheduling or outcome logic.

Old combat rows without a retained receipt stay collapsed with:

> Receipt filed with A.R.C. Records. A.R.C. Records is not hiring.

The client never reconstructs missing receipts from Diary text.

The state additions use the existing JSON-backed durable
snapshot/private-event payloads. No SQL schema change or migration was
required.

## Raid summary contract

`RaidThreadSummaryView` is server-derived from committed owner events and
state:

- distinct zones visited;
- completed/current eligible fights;
- committed allocated loot count;
- current player-safe phase.

At settlement, the summary is copied to `ReturnSummaryView` as historical
state with the committed outcome and secured count. The Raider tab therefore
shows `This raid so far` only during a raid and `Last raid` only at Home.

## Presentation and B-1

The receipt expands inline inside its existing combat beat. The Diary row
grid is direct-child scoped, and the receipt spans the complete entry width
at mobile sizes. Nested settlement lists retain `data-ui-surface` coverage
without receiving the outer 54/74 px Diary grid.

## Manifest and captures

The UI manifest is version 5 with 92 entries. UI-FIX-5 adds F5-01 through
F5-06 for:

- all six filter controls;
- solo and shared receipt toggles;
- current and historical raid summaries;
- nested Diary settlement layout.

Generated captures are in [screenshots/ui-fix-5](screenshots/ui-fix-5):

- All / Raids / Fights / Loot / Hub / Handler at 390 and 1280;
- solo and shared receipts at 390 and 1280;
- `This raid so far` at 390 and 1280;
- `Last raid` at 390 and 1280.

## Verification

Verification evidence:

- all web units: **106 passed, 9 expected skips**;
- focused receipt/projection and JSON round-trip tests: passed;
- full server suite: **872/872 passed**;
- Playwright UI surface guard: 26/26 passed at 390 and 1280;
- narration compatibility test: all five frozen hashes passed unchanged;
- production web build: passed.

`node tools\copilot\verify-change-set.mjs` passed the Full tier, UI guard,
production build and exact S6-1 parity hash
`520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
The changed diff passed whitespace checks.

## Limitations

- New receipts are available for fights completed after this slice. Older
  journal rows retain the explicit A.R.C. Records expiry state.
- The receipt and summary fields are presentation snapshots, not a new
  gameplay history API.
- No live/deployed multiplayer check, migration or restart was performed.
