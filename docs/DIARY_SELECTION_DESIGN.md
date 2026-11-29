# Diary selection: D1 extraction and D2 pre-schema audit

This is infrastructure only; no draft lines are loaded. A slot is missing
unless its committed value can be identified without guessing. Extraction
uses only the event supplied to narration and the intended speaking recipient;
it never reads simulation state or consumes randomness.

| Slot | Committed source and form |
|---|---|
| `{location}` | Exact nonblank `RaidEvent.Location`, visible to the participant. |
| `{item}` | Exact `ItemName` from an owner-private `ItemAllocated` or `HiddenPocketSalvaged` event whose sole participant is the speaker. The extractor also supports structured, recipient-matched `Awards` if ever supplied, but C5 SI is deliberately restricted to `ItemAllocated`; never infer an SI item or owner from shared resolution prose. |
| `{source}` | Exact source substring of the committed damage/resilience receipt, or knockout `Reason` when the exact `Cause: ...` receipt suffix confirms it. The Downed receipt does not identify a source; incidental word matches do not establish it. A whole sentence is not automatically a grammatical source name. |
| `{condition}` | Exact name at the start of the committed warning or impact receipt, bounded by its known receipt structure and exact committed location. |
| `{robot}` | Exact name in a recognized committed robot-event receipt, bounded by its known receipt structure; ambiguous delimiters are missing. A thread ID is not a name and a later world projection is not evidence. |
| `{activity}` | Lowercase gerund of the exact owner-private `Activity`, or the exact gerund suffix of `PersonalityChanged.Reason` matching `Completed ...`. Interruption must match its receipt. Existing gerunds are lowercased; `FightingRobot` becomes `fighting a robot` and `WaitingForExitDecision` becomes `waiting for an exit decision`. Recognize known activity forms only; unknown or non-gerund forms are missing. |
| `{opportunity}` | Approved explicit `OpportunityId` to display-name mapping only; never output the ID. No mapping is approved yet, so this slot is missing. |
| `{greedDirection}`, `{moodDirection}` | No structured old/new fields exist. Parse the exact `PersonalityChanged` receipt and require its reason to match `Reason`; compare each actual old/new pair after clamping. Equal values are missing, not up or down. Never infer from reason or attempted change. |

Historical D1 proposal, superseded on 2026-11-16 and not enabled: use exact titles in
[loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json).
Titles can describe an activity rather than a container; their grammatical
fit must be reviewed before approving a mapping. A test-only supplied mapping
exercises display-name and raw-ID rejection; it does not approve any entry.

| Opportunity ID | Proposed display name |
|---|---|
| `market-locker` | Staycation Locker |
| `market-lost-property` | Lost-and-Found Recovery |
| `market-shelf-rummage` | Retail-Shelf Rummage |
| `humming-crate` | Humming Crate |
| `yard-parts-salvage` | A.R.C. Parts Salvage |
| `yard-cache-recovery` | Questionable Cache Recovery |
| `depot-locker` | Service Depot Locker |
| `depot-tool-rummage` | Tool-Cage Rummage |
| `depot-drive-salvage` | Records-Terminal Dismantling |

The recipient must be an event participant. No other Raider's private state
is used. A shared event currently gets one shared aside and a null Raider
projection; recipient-specific item asides cannot safely be selected on that
path. `ItemAllocated` is already emitted once per actual owner with its
structured `ItemName`; SI therefore targets that existing private event
without changing gameplay payloads. Future selection must resolve eligibility
before the existing Part B governor, and preserve the original receipt.

For SI, **(a)** retargeting to `ItemAllocated` provides a structured exact item
and its sole recipient without parsing another Raider's award. **(b)** parsing
`SearchCompleted` receipts would retain the shared-resolution moment but must
disambiguate recipient names and punctuation, and the shared aside has no
per-recipient projection. D2 uses (a) in the audit and schema; neither option
changes event payloads, and no SI sentence is loaded.

## Extraction measurement (2026-11-15)

The read-only `--slots` run used the actual event delivered to the narrator,
one Raider per cohort, three seeds (101/202/303) and four traits for 24 hours.
There were 82,977 events across 35 observed kinds. Each numerator below is
divided by that row's event count. Unlisted slots have numerator zero. This
measures extractor output, **not candidate eligibility**: the latter also
requires per-row facts, gates and grammatical review. Shared encounters are
not represented by these solo cohorts; unobserved kinds are unmeasured.

| Event kind | Events | Nonzero extractable slots (numerator / Events) |
|---|---:|---|
| ActivityInterrupted | 619 | location 619; activity 608 |
| AreaActivityCompleted | 7345 | location 7345; activity 7345 |
| AreaActivityStarted | 7908 | location 7908; activity 7908 |
| AreaDiary | 21357 | location 21357; activity 21357 |
| Arrived | 3100 | location 3100 |
| ConditionImpact | 1070 | location 1070; condition 1070 |
| ConsumableUsed | 1128 | location 1128 |
| Downed | 79 | location 79 |
| DutyAdmission | 677 | none |
| EncounterResolved | 567 | location 567 |
| Extracted | 591 | location 591 |
| ExtractionDecision | 1859 | location 1859 |
| ExtractionStarted | 623 | location 623 |
| ExtractionVehicleArrived | 604 | location 604 |
| HazardWarning | 1020 | location 1020; condition 1020 |
| HiddenPocketEmpty | 79 | location 79 |
| ItemAllocated | 3304 | location 3304; item 3304 |
| KnockedOut | 79 | location 79; source 79 |
| PackingCompleted | 1652 | location 1652 |
| PackingStarted | 1652 | location 1652 |
| PersonalityChanged | 13590 | location 13590; activity 1244; greedDirection 10519; moodDirection 4235 |
| Resilience | 1793 | location 1793; source 1793 |
| RobotCombatStarted | 630 | location 630; robot 630 |
| RobotDefeatCargoResolved | 408 | location 408 |
| RobotDefeated | 408 | location 408; robot 408 |
| RobotEscaped | 222 | location 222; robot 222 |
| RobotParticipantJoined | 630 | location 630; robot 630 |
| RobotRound | 1294 | location 1294; robot 1294 |
| Search | 1247 | location 1247 |
| SearchCompleted | 677 | location 677 |
| SharedExtractionCalled | 623 | location 623 |
| ShieldAbsorbed | 2272 | location 2272 |
| Travel | 3101 | location 3101 |
| UnmitigatedDamage | 92 | location 92; source 92 |
| WorldCondition | 677 | location 677 |

All 2,272 observed shield receipts had positive charge loss. That is not proof
that zero-loss receipts cannot occur. `CrossedPaths`, `DeadlineExpired`,
`Departure`, `Deployment`, `ExtractionJoined`, `HandlerAction`,
`HiddenPocketSalvaged`, `OpportunityExhausted`, `RecoveryCompleted` and
`RecoveryStarted` were not observed; zero observed is not zero reachable.
Among interruptions, `Ready` accounted for all 11 missing activity values;
it cannot safely be converted to an activity gerund.

In the current narrator input, `Downed` has a source `Reason` but its original
text does not identify that source, and the associated thread is not passed to
the extractor. Thus DN-B-04, DN-C-02, DN-G-02 and DN-H-01 are ineligible under
the visibility rule. `ShieldAbsorbed` likewise does not carry its damage source.
`DutyAdmission` has no event location. Search/encounter resolution emits
awards in receipt text but does not pass structured `Awards` to narration, so
the `{item}` extractor does not infer a recipient or item from those shared
receipts. C5 SI now targets the already-emitted owner-private `ItemAllocated`
events instead; see the pre-schema path re-audit below. Empty-search candidates
remain unobserved, and missing values are still never guessed.
Unapproved opportunity mapping excludes SX-B-01, SX-C-01, SX-G-01 and
SX-H-01 for now. This is an approval gap, not missing gameplay data.
This paragraph and the D1 candidate counts are historical: D2 retargets SI to
private `ItemAllocated` as described below, without changing the pilot. Direction
slots are missing for equal values; activity is missing for unknown
or non-gerund activities. No other slot is categorically unsupported: actual
availability is event-specific. These limitations apply to the existing
narrator input, not a proposal to alter gameplay payloads.

## Pre-schema event-path and SI re-audit (2026-11-16)

This report-only audit changes no event payload, catalog, narration selection,
schema, rules version or fingerprint. `CandidateAudit` now requires SI to match
an `ItemAllocated` event, a single actual participant, and the structured exact
`ItemName` returned by `DiarySlotExtractor`; the item-specific SI-02 and SI-05
gates remain exact-name checks. Receipt-only Search/Encounter text is never an
SI item source. Self-checks reject both `SearchCompleted` and `EncounterResolved`
even when a fabricated structured award is present, and reject a wrong speaker,
multiple participants, and the wrong SI-02 item.

The harness command is unchanged:

```powershell
dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --slots
```

It reads the C5 draft and priority list, checks the 624/152 row counts, and
captures events directly from isolated `RaidCoordinator` runs. The solo arm
retains the original 24-hour, three-seed, four-trait cohorts. The multiplayer
arm runs the same 12 combinations with two real enrolled Handler/Raider
participants in the same coordinator-owned world; both are assigned the cohort
trait. Each emitted event is captured once and checked once for each actual
participant in its `ParticipantIds`. This exercises actual one- and
two-participant events without fabricated opponent snapshots or changes to
gameplay. It does not exercise mixed-trait pairs.

### Emitted event kinds and projection paths

The `RaidSimulation.Emit` call sites and central formatter make path membership
depend on participant count, not the event name alone. There are 45 current
`RaidEvent.Kind` values (the interpolated robot resolution emits
`RobotDefeated` or `RobotEscaped`):

| Static path membership | Event kinds |
|---|---|
| Private-only: one participant, non-null `RaiderProjection` | `ActivityInterrupted`, `AreaActivityCompleted`, `AreaActivityStarted`, `AreaDiary`, `Arrived`, `ConsumableUsed`, `DeadlineExpired`, `Departure`, `Deployment`, `Downed`, `DutyAdmission`, `Extracted`, `ExtractionDecision`, `ExtractionStarted`, `HandlerAction`, `HiddenPocketEmpty`, `HiddenPocketSalvaged`, `ItemAllocated`, `KnockedOut`, `OpportunityExhausted`, `PackingCompleted`, `PackingStarted`, `PersonalityChanged`, `RecoveryCompleted`, `RecoveryStarted`, `Resilience`, `RobotCombatStarted`, `Search`, `ShieldAbsorbed`, `Travel`, `UnmitigatedDamage`, `WorldCondition` (32) |
| Variable: one participant is private; multiple participants share one event and get null projection | `ConditionImpact`, `EncounterResolved`, `ExtractionJoined`, `ExtractionVehicleArrived`, `HazardWarning`, `RobotDefeatCargoResolved`, `RobotDefeated`, `RobotEscaped`, `RobotParticipantJoined`, `RobotRound`, `SearchCompleted`, `SharedExtractionCalled` (12) |
| Always shared/null projection | `CrossedPaths` (1) |

`Emit` formats once and passes the projection only when the participant count is
exactly one; `Project` then filters the resulting event to listed participants.
Thus multiple participants do not get per-recipient narration. A zero-participant
event would also get null projection and have no recipient; none occurred in
these cohorts. `RobotDefeatCargoResolved` has a defensive empty-list fallback,
but its current resolution path supplies historical robot participants.
`ExtractionVehicleArrived` can theoretically have no active recipients.

### C5 target-path membership after SI retarget

“Private-only” and “shared-capable” here classify the family’s current target
kind(s), not the events observed in a cohort. All IDs in a family row inherit
that path membership.

| Family | Target kind(s) | Candidates | Priority | Target path |
|---|---|---:|---:|---|
| AD | DutyAdmission / Departure / Deployment | 16 | 5 | Private-only |
| AI | ActivityInterrupted | 32 | 9 | Private-only |
| AR | Arrived | 32 | 5 | Private-only |
| DL | DeadlineExpired | 16 | 4 | Private-only |
| DN | Downed | 16 | 5 | Private-only |
| EL | ExtractionDecision | 32 | 9 | Private-only |
| ES | ExtractionDecision | 32 | 5 | Private-only |
| HE | HiddenPocketEmpty | 16 | 4 | Private-only |
| HI | ConditionImpact | 32 | 5 | Shared-capable |
| HS | HiddenPocketSalvaged | 16 | 6 | Private-only |
| HW | HazardWarning | 32 | 7 | Shared-capable |
| KO | KnockedOut | 16 | 4 | Private-only |
| PC | PersonalityChanged | 64 | 9 | Private-only |
| PF | PackingCompleted | 32 | 5 | Private-only |
| PS | PackingStarted | 32 | 5 | Private-only |
| RC | RobotDefeatCargoResolved | 16 | 5 | Shared-capable |
| RD | RobotDefeated | 16 | 7 | Shared-capable |
| RS | Resilience | 32 | 11 | Private-only |
| RV | RecoveryStarted / RecoveryCompleted | 16 | 5 | Private-only |
| RX | RobotEscaped | 16 | 5 | Shared-capable |
| SH | ShieldAbsorbed | 32 | 9 | Private-only |
| SI | ItemAllocated | 32 | 6 | Private-only |
| SN | SearchCompleted | 16 | 5 | Shared-capable |
| SX | OpportunityExhausted | 16 | 7 | Private-only |
| UD | UnmitigatedDamage | 16 | 5 | Private-only |
| **Total** |  | **624** | **152** |  |

After retargeting, **496/624 candidates and 118/152 priority IDs** target
private-only kinds; **128/624 and 34/152** target kinds with possible
multi-participant paths; none is shared-only. `SI` moves from shared-capable
resolution kinds to private `ItemAllocated`. `SN` remains on SearchCompleted;
its empty-search gate is still required. Before the SI retarget, the
shared-capable totals were **160/624 and 40/152**. Every shared-path instance
of these families lacks a Raider projection and cannot receive trait-voiced
new-pool narration under this ruling, even if its facts match hypothetically.

### Rerun results and actual shared-path evidence

| Cohort | Events | Observed kinds | Private-path events | Shared/null-path events | Candidate matches | Priority matches |
|---|---:|---:|---:|---:|---:|---:|
| Solo: 3 seeds × 4 traits × 24h | 82,977 | 35 | 82,977 | 0 | 521/624 | 114/152 |
| Two actual participants: 3 seeds × 4 same-trait pairs × 24h | 135,676 | 40 | 135,028 | 648 | 538/624 across either path | 123/152 across either path |

The 648 multi-participant event counts were: `ConditionImpact` 85,
`CrossedPaths` 72, `EncounterResolved` 23, `ExtractionJoined` 37,
`ExtractionVehicleArrived` 119, `HazardWarning` 70,
`RobotDefeatCargoResolved` 18, `RobotDefeated` 18,
`RobotParticipantJoined` 18, `RobotRound` 15, `SearchCompleted` 49, and
`SharedExtractionCalled` 124. Counts are actual event records, not multiplied
by the number of participants. The 45-kind static inventory remains the source
for unobserved kinds; the solo and pair cohorts do not observe every kind.

The pair audit’s **priority-ID observed categories** are:

| Observed category | Count | Interpretation |
|---|---:|---|
| Private path only | 104 | At least one private-path match; no shared-path match in these runs |
| Shared path only | 0 | No priority ID matched only on a shared path |
| Both private and shared paths | 19 | Facts/slots matched in each path; shared use remains hypothetical |
| Neither | 29 | No eligible event in the pair cohorts |

Across all candidate IDs, 538 matched on a private path and 86 on a shared
path; all 86 shared-path matches also matched privately, so the union is 538.
The priority counts likewise distinguish observed eligibility from target-path
membership: 123 IDs matched privately, 19 matched on a shared path, and those
19 are included in the 123 (not shared-only). The D2 ruling permits new
trait-voiced candidates only on private events; shared events retain their
existing shared aside. Therefore zero priority IDs are permitted for the new
pool via the shared path. The 123 private-path observations are candidates for
the separately required human review, **not approved or loaded lines**;
production selection remains unauthorized for all draft lines. The 19
shared-path matches are audit-only hypotheses because the current event has one
shared text and no per-recipient projection.

The exact 104 private-only IDs are:

```text
AI-B-01 AI-B-02 AI-B-05 AI-C-05 AI-C-08 AI-G-06 AI-G-07 AI-H-02 AI-H-06
AR-B-02 AR-C-07 AR-G-03 AR-G-04 AR-H-02
DN-C-03 DN-G-01
EL-B-03 EL-B-05 EL-C-03 EL-C-04 EL-C-08 EL-G-01 EL-G-03 EL-G-06 EL-H-04
ES-B-01 ES-C-03 ES-G-03 ES-H-02 ES-H-07
HE-B-01 HE-C-03 HE-G-01 HE-H-04
HW-B-02
KO-B-01 KO-C-04 KO-G-02 KO-H-03
PC-B-03 PC-B-06 PC-C-03 PC-C-06 PC-G-03 PC-G-09 PC-G-12 PC-H-03 PC-H-06
PF-B-07 PF-C-03 PF-G-02 PF-H-02 PF-H-06
PS-B-04 PS-C-04 PS-G-04 PS-G-06 PS-H-07
RD-G-01 RD-H-02
RS-B-01 RS-B-06 RS-C-03 RS-C-05 RS-C-06 RS-C-07 RS-G-01 RS-G-06 RS-H-01 RS-H-03 RS-H-05
RV-H-01 RV-H-02
RX-B-02 RX-B-03 RX-C-04 RX-G-03 RX-H-02
SH-B-03 SH-B-06 SH-C-03 SH-C-06 SH-G-02 SH-G-03 SH-G-08 SH-H-03 SH-H-06
SI-B-01 SI-B-02 SI-C-05 SI-G-04 SI-G-05 SI-H-05
SX-B-02 SX-B-03 SX-C-02 SX-G-03 SX-H-02 SX-H-03
UD-B-02 UD-C-02 UD-C-03 UD-G-03 UD-H-02
```

The exact 19 IDs matched on **both** paths (shared results are hypothetical,
not selection-authorized) are:

```text
HI-B-01 HI-C-05 HI-G-05 HI-H-03 HI-H-08
HW-B-01 HW-C-02 HW-C-05 HW-G-02 HW-G-05 HW-H-08
RC-B-02 RC-C-03 RC-G-03 RC-H-02 RC-H-03
RD-B-01 RD-C-02 RD-H-03
```

The exact 29 priority IDs with no match in the pair cohorts are:

```text
AD-B-02 AD-C-02 AD-G-02 AD-H-01 AD-H-02
DL-B-03 DL-C-02 DL-G-01 DL-H-01
DN-B-04 DN-C-02 DN-H-01
HS-B-02 HS-B-03 HS-C-03 HS-G-03 HS-H-02 HS-H-03
RD-B-02 RD-C-01
RV-B-01 RV-C-01 RV-G-02
SN-B-03 SN-C-02 SN-G-03 SN-G-04 SN-H-04
SX-C-01
```

For comparison, the solo arm’s exact priority IDs with no match (38) are:

```text
AD-B-02 AD-C-02 AD-G-02 AD-H-01 AD-H-02
DL-B-03 DL-C-02 DL-G-01 DL-H-01
DN-B-04 DN-C-02 DN-H-01
HS-B-02 HS-B-03 HS-C-03 HS-G-03 HS-H-02 HS-H-03
RD-B-02 RD-C-01 RD-H-02
RV-B-01 RV-C-01 RV-G-02 RV-H-01 RV-H-02
SN-B-03 SN-C-02 SN-G-03 SN-G-04 SN-H-04
SX-B-02 SX-B-03 SX-C-01 SX-C-02 SX-G-03 SX-H-02 SX-H-03
```

The earlier D1 `497/624` and `108/152` candidate totals measured the previous
SI family gate and are superseded by this retargeted run. The older session JSON
is pre-retarget evidence; use the outputs above and the updated harness for
current counts. All measurements remain machine fact/slot gates, not human
judgment of joke truth, voice, grammar or event specificity.

### SI sentence wording proposals (D2/D3 history; E1 disposition recorded)

All SI aside lines will target private `ItemAllocated`. The ten candidate
sentences containing “award(ed)” are proposed for wording review as follows;
these were proposals only and did not edit or approve the C5 pilot. E1's
2026-11-29 human review supersedes overlapping IDs:

| ID | Current sentence | Proposed sentence | E1 disposition |
|---|---|---|---|
| SI-B-02 | “An awarded half-pair earns my full attention in {item}.” | “A recovered half-pair earns my full attention in {item}.” | replaced |
| SI-B-04 | “My restraint looks ready to brawl over the award of {item}.” | “My restraint looks ready to brawl over the recovery of {item}.” | still pending |
| SI-B-05 | “The award of {item} is one small step for my bragging.” | “The recovery of {item} is one small step for my bragging.” | still pending |
| SI-C-05 | “Seeing {item} awarded, I'll resist announcing a whole pair.” | “Seeing {item} recovered, I'll resist announcing a whole pair.” | replaced |
| SI-C-06 | “An awarded find raises equipment questions, not a need for a victory dance.” | “A recovered find raises equipment questions, not a need for a victory dance.” | still pending |
| SI-G-02 | “The award of {item} makes my optimism exactly half full.” | “The recovery of {item} makes my optimism exactly half full.” | still pending |
| SI-G-08 | “Seeing {item} awarded makes me wonder what else might be worth examining.” | “Seeing {item} recovered makes me wonder what else might be worth examining.” | still pending |
| SI-H-02 | “The award of {item} convinces me every hoarder's story ends happily.” | “The recovery of {item} convinces me every hoarder's story ends happily.” | still pending |
| SI-H-04 | “Even seeing {item} awarded makes my packing instincts sit up and pay attention.” | “Even seeing {item} recovered makes my packing instincts sit up and pay attention.” | still pending |
| SI-H-05 | “An award of {item} leaves me debating its fork and spoon merits.” | “The recovery of {item} leaves me debating its fork and spoon merits.” | replaced |

No additional SI **candidate sentence** contains “award” or “awarded”.
Other SI fact/check cells do use “visible awarded item/find” wording; those
must be rewritten to refer to the private `ItemAllocated.ItemName` and the
event’s sole participant, not shared receipt text. “Recovered”/“find” wording
is consistent with the committed allocation receipt. The exact-name gates for
SI-B/C/G/H-02 and -05 remain necessary for their original drafts, except that
E2 removes them from SI-B-02, SI-C-05, SI-G-05 and SI-H-05 after their
approved generic-item rewrites. Slotless O lines still require a real
`ItemAllocated` event and may not name an unverified item or recipient.

## D2 aside catalog contract (historical, superseded by E1/E2)

At D2, the production narration catalog had no aside-pool section and the
separate version-1 aside catalog's only populated document was a test fixture.
That historical phase added no runtime selection, rendering, governor or flag.
E1 later populated the separate production aside catalog while leaving the
narration catalog and its content version unchanged. The reader exposes
approved lines only;
Absent production pools and opportunity mappings therefore preserve the
existing narration path. Opportunity names must be lowercase noun phrases with
an article (for example `the lost-and-found`), keyed by exact opportunity ID.
No name is approved or enabled.

### E2 Part A sparse-pool blend

`DiaryVariety:NewPoolLegacyWeight` is the named legacy weight `K`, default `8`.
For a private event and trait with `L` eligible new lines, the selector gives
the existing governor `L` new-line channels plus `K` legacy-pool channels.
The intended steady-state new share is therefore `L / (L + K)`. A legacy
channel is resolved through the full existing pool with that same
`NarrationSelectionMemory`; no second repetition governor or random gameplay
source is introduced. The weighted path is skipped entirely while
`DiaryVariety:NewPoolEnabled` is false, preserving byte-identical legacy
output. This blend is presentation-only and leaves missing slots/gates
ineligible before the channel set is formed.

Each line has a stable ID, event kind and valid sub-family, trait, J/M/O shape,
exactly declared slot tokens with their required forms, optional typed fact
gate, rarity (default `common`), one of the six C5 mode tags, draft/approved
status and text. E1 additionally records `selectionReady` (default `true`);
an approved line remains in the pool but cannot be selected while a slot/gate
dependency is unresolved. Approved lines require a reviewer and ISO approval
date. The
reader rejects unknown fields, schema versions, duplicate IDs and normalized
text, malformed or undeclared/unused slots, incorrect forms and tags, malformed
gates, single-line text outside 8–400 characters, and the unpunctuated
organization acronym. It does not claim that automatic validation approves
grammar, facts, tone or the trait-level office/record screen.

The catalog schema is separately versioned; the existing narration catalog
schema and content version do not change. No gameplay or narration fingerprint
is changed. D3 must explicitly restrict selection to a private singleton event
with its matching projection, evaluate committed facts and gates before the
existing governor, and keep shared events on their current shared aside. A
future per-recipient shared aside needs journal, snapshot and thread design;
those contracts are not changed here.

## D3 selector integration (2026-11-28)

`DiaryAsideSelector` implements the D3 path. E1 later loads the separately
versioned production pool; `DiaryVariety:NewPoolEnabled` remains false.
Disabled selection does not inspect the catalog or slots and therefore records
no new memory.
Enabled selection accepts only a singleton participant and matching recipient
trait, filters to the reader's approved lines, checks event/sub-family and
typed gates, fills every declared D1 slot from the event, and passes the
eligible templates through the existing `NarrationSelectionMemory`. An empty
candidate set returns to the original `RaiderCommsContent` pool exactly.
Shared events never enter this selector.

The fixture-only SI row targets private `ItemAllocated` and fills the exact
structured `ItemName`. The approved opportunity mapping remains empty, so
`{opportunity}` is always ineligible. Outcome, direction and positive
shield-loss gate validation supports focused fixture coverage; the C5 pilot
was originally unchanged and unloaded; E1 approvals supersede that sentence.
The 24-hour three-seed/four-trait on/off
measurements, gameplay-identity checks and the 29 no-match recommendations are
in the [D3 report](DIARY_VARIETY_D3_REPORT.md).
