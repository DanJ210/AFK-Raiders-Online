# VOICE-1 - Diary voice and template rewrite report

**Status:** implementation complete locally; stopped for designer review. No commit or push. Gameplay, rules version, selection streams and the frozen gameplay-outcome hash remain unchanged.

## Open questions for designer review

1. **Accept the final wording and scores?** Recommendation: **accept as the VOICE-1 authored baseline**, then review the highlighted high-volume repetition lines in a separate content pass rather than expanding scope here.
2. **Accept the pacing tradeoff?** Adding unique approved lines lowered previous-50 repetition from 51.31% to 25.28%, but visible entries rose from 903 to 1037 and mean entries/hour rose from 37.6 to 43.2. Recommendation: **accept for review because compression still uses UX-1's router and previous-30 repetition remains 0.48%; tune pacing only in a separate approved slice if the 20-40/hour target is mandatory.**
3. **When should the 12+12 settlement pools populate `funnyLineId`?** Recommendation: **wire them during the separate UX-2 settlement-read-model implementation**; this VOICE-1 slice authors and validates the content but does not add a new projection contract.
4. **When should the 224-row production aside pool be enabled?** Recommendation: **retain the existing default-off decision until line-by-line runtime review**; the 18 VOICE-1 rows are approved content, not a setting change.

## Frozen boundaries and hash proof

- Rules version: `desperanza-bal-4-arm3-econ3b-v1`.
- The frozen gameplay report SHA is produced by `BalanceMeasurementTests.WriteS61ParityReportWhenRequested`. `BalanceReport` renders aggregate survival, combat, economy, shield and settlement telemetry plus nudge outcomes; it consumes no journal text, selected line, narrator text or AI/presentation fields.
- The narration compatibility hashes are produced separately by `NarrationCompatibilityTests.EachBalanceArmHasAStableCompatibilityFingerprint`; that test intentionally includes survival text, authored pools, direct narrator output and projected narration.
- Baseline gameplay report SHA-256: `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- Final gameplay report SHA-256: `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- Twelve existing 8-hour diary-outcome fixtures passed unchanged (12/12).
- Matched pacing event logs, Hub commits and gameplay fingerprints all remained identical before/after; only presentation output and release selection changed.

### Narration fingerprints

| Arm | Old | New | Reason |
|---|---|---|---|
| Arm3Baseline | `43D906B7DC6035420036908C62B9B109ECF21443BA4517269133571C8C10E4EF` | `D8F600F2642AE2350BFF7D3A2218B26DA7229B5C1FBCF949384BC82E178E391A` | VOICE-1 authored text rewrite |
| Arm4A | `7DF539331C26D1DBD89BCB3C499AD7BFC4DB8C0C322641BDE842EAA6F24880CC` | `2A9B65E3E3BD831D981C9F663FEA74AA2808D149C7193B183748EA3B86AEBD8B` | VOICE-1 authored text rewrite |
| Arm4B | `5CC0D89687CD23C9868E213D1E5A84FE680BC31D648CE7C19E18CFE35CE756B9` | `4E8128CEE9A49348FC46C809A5FC5E6F890953E2632FF1A51B75C9332EEE62F0` | VOICE-1 authored text rewrite |
| Arm5 | `30D651C3F659502A7FBD23177EB75CFA3ED8E761BD934E246E7F7AC0E234B1CE` | `3D2B7F08EA0DFDB51BD4FBD63312048025A1B7F9FAB8AFCAFD4ACF3F00016BAF` | VOICE-1 authored text rewrite |
| Arm4B+Arm5 measurement | `EC80B57B3FF383C240BABF5DB6A1DB101E3BA8B86C47802DC85F3D185EF64163` | `0B46023DE87B190C480A4F6E32FBE6286210529D707B3A836FB04BEBD55FCF3E` | VOICE-1 authored text rewrite |

## Audit method and scope

The inventory contains 498 before and 684 after player-visible entries. It covers every player-facing narration pool, fixed non-simulation template and production aside row. Internal `simulation.*` templates remain fact-bearing/technical records and are excluded from the comedy score; their facts are not rewritten. Style cue pools are prompt configuration, not diary entries. Every authored line remains in the versioned catalogs.

Mechanical 0-2 scores were used for standalone shape, first-person/comic voice, specificity and freshness within siblings. The score is an auditable screening aid, not a replacement for the designer's comedy review.

### Score distribution

| Score | Before | After |
|---:|---:|---:|
| 0 | 0 | 0 |
| 1 | 0 | 0 |
| 2 | 0 | 0 |
| 3 | 0 | 0 |
| 4 | 7 | 0 |
| 5 | 107 | 118 |
| 6 | 112 | 107 |
| 7 | 160 | 281 |
| 8 | 112 | 178 |

- Mean before: **6.53/8**.
- Mean after: **6.76/8**.
- Entries scoring 4 or less: **7 before, 0 after**.

## Thirty worst after the pass

These are the lowest remaining mechanical scores, all at 5/8 or better; most are deliberately compressed, fact-safe third-person legacy structures rather than direct narration defects.

| ID | Kind | Score | Text |
|---|---|---:|---|
| `AC-B-03` | `AreaActivityCompleted` | 5 | Done. Helmet upright, swagger louder. |
| `AC-B-04` | `AreaActivityCompleted` | 5 | Done with the shelves. They got one last stare. |
| `AC-B-07` | `AreaActivityCompleted` | 5 | Completion noted. Bragging has requested a separate review. |
| `AC-C-01` | `AreaActivityCompleted` | 5 | The map goes away in one careful fold. |
| `AC-C-03` | `AreaActivityCompleted` | 5 | Done. Socks aligned; caution restored. |
| `AC-C-07` | `AreaActivityCompleted` | 5 | The final buckle sits square enough. |
| `AC-G-01` | `AreaActivityCompleted` | 5 | Map closed after one final north check. |
| `AC-G-03` | `AreaActivityCompleted` | 5 | Done. Buckle tension is back on the dial. |
| `AC-G-07` | `AreaActivityCompleted` | 5 | Completion recorded. Analysis remains optional. |
| `AC-H-01` | `AreaActivityCompleted` | 5 | The map goes back in the pouch, with room for a better one. |
| `AC-H-03` | `AreaActivityCompleted` | 5 | The task is complete; the imaginary shelf reports unchanged occupancy. |
| `AC-H-07` | `AreaActivityCompleted` | 5 | The last buckle still looks worth keeping. |
| `AD2-C-04` | `AreaDiary` | 5 | That shelf gets one careful glove check before anything else. |
| `AD2-G-03` | `AreaDiary` | 5 | The shelf spacing looks like a bad connector layout. |
| `AD2-H-03` | `AreaDiary` | 5 | That shelf already has sentimental storage potential. |
| `AI-C-08` | `ActivityInterrupted` | 5 | Unfinished beats forgetting to leave. |
| `AS-C-01` | `AreaActivityStarted` | 5 | The map comes out with one modest plan and two spare doubts. |
| `AS-C-03` | `AreaActivityStarted` | 5 | The first step gets one cautious sock adjustment. |
| `AS-G-01` | `AreaActivityStarted` | 5 | The folded map opens. North is under review. |
| `AS-G-03` | `AreaActivityStarted` | 5 | The boot buckle clicks through its ceremonial startup. |
| `AS-G-07` | `AreaActivityStarted` | 5 | The zipper has begun its least scientific maintenance phase. |
| `AS-H-03` | `AreaActivityStarted` | 5 | A fresh start, and one pocket has volunteered for duty. |
| `DN-C-03` | `Downed` | 5 | Knees on the ground don't mean composure has to follow. |
| `EL-C-03` | `ExtractionDecision` | 5 | Leaving is the part of the plan that requires actual feet. |
| `EL-G-03` | `ExtractionDecision` | 5 | Even a prototype needs an off switch. |
| `EL-G-06` | `ExtractionDecision` | 5 | A well-designed lever also knows when to release. |
| `ES-C-03` | `ExtractionDecision` | 5 | Postponing the exit takes patience, not a promise of safety. |
| `HS-B-03` | `HiddenPocketSalvaged` | 5 | Single Sock has made the hidden pocket its own one-footed victory. |
| `HS-C-03` | `HiddenPocketSalvaged` | 5 | The Single Sock now runs secret storage. Its partner would be proud. |
| `HS-H-03` | `HiddenPocketSalvaged` | 5 | Vintage Comic Book has found its most devoted secret hideout. |

## Twenty best before to after examples

| ID | Before score | Before | After score | After |
|---|---:|---|---:|---|
| `narrator.contest-a-hoarder-contests-the` | 4 | Contest: {0}. A hoarder contests the salvage. Score = greed + aptitude * 3 + initiative - backpack value / 5 (integer division). Highest score wins; exact ties use stable identity order, never request arrival. | 8 | I contested the salvage. The committed scoring rules chose the recipient: {0}. |
| `narrator.reports-event-at` | 4 | {0} reports event: {1} at {2}. | 8 | At {2}, I, {0}, recorded {1}. The paperwork found this acceptable. |
| `hub.activities:01` | 4 | Ran a gear check. Everything is technically present. Confidence: borderline. | 7 | I ran a gear check. Everything is technically present; confidence remains borderline. |
| `hub.activities:05` | 5 | Took a recovery nap on a cot in Desperanza. Dreamed about crates. Woke up reaching for one. | 8 | I took a recovery nap and dreamed about crates. I woke already reaching. |
| `hub.economy-weapon-liquidated` | 5 | {0} ({1}/{2} durability) was liquidated from owned overflow at {3}% of catalog value {4} for {5} coins. Owned stock: {6}; balance: {7}. The inventory cap calls that a promotion to liquid asset. | 8 | I liquidated excess {0} ({1}/{2} Condition) at {3}% of {4} cr Value for {5} cr. Owned stock: {6}; balance: {7} cr. |
| `hub.errand-recover:02` | 4 | Drank one regulation cup from the Water Ration Desk. Counted limbs. Total unchanged. Morale: cautiously stamped. | 7 | I drank a regulation cup. My limbs and morale remain unchanged. |
| `voice.exit:13` | 4 | The Exit Strategy Booth uses nearby as a unit of distance. | 7 | The Exit Strategy Booth says nearby. My boots have filed an appeal. |
| `diary.handler-depart` | 6 | The Handler confirmed departure. The Raider boards instead of conducting another opinion poll. | 8 | The Handler confirmed departure. I board instead of polling the Backpack. |
| `hub.activities:03` | 5 | Sat on a cot. The springs made a noise that sounded like judgment. | 7 | I sat on a cot. The springs made one noise of professional judgment. |
| `hub.activities:06` | 6 | Gave themselves a pep talk in the locker-room mirror. Rat Rating momentarily irrelevant. | 8 | I gave my locker-room mirror a pep talk. The mirror remained unconvinced. |
| `hub.activities:07` | 5 | Studied the Tube Routes map. The dotted line appears to represent administrative confidence. | 7 | I studied the Tube Routes map. The dotted line means administrative confidence. |
| `hub.activities:08` | 5 | Watched Hydroponic Arguments debate lettuce custody. The lettuce declined to testify. | 7 | I watched Hydroponic Arguments debate lettuce custody. The lettuce declined testimony. |
| `hub.activities:09` | 6 | Visited the Water Ration Desk to practice heroic sipping. No water changed ownership. | 8 | I practiced heroic sipping at the Water Ration Desk. No water changed hands. |
| `hub.activities:10` | 6 | Hatch Authority stamped the waiting form WAITING. Progress remains mostly ink. | 8 | Hatch Authority stamped WAITING on my form. Progress remains mostly ink. |
| `hub.economy-found-weapon` | 6 | Recovered {0} from the field. It is now owned equipment, not stash salvage. | 8 | I recovered {0} from the field. It is now owned equipment, not Stash salvage. |
| `hub.economy-shield-bought` | 6 | Bought the {0} ({1}) at the Gear Weirdos shield desk for {2} coins. Balance: {3}. | 8 | I bought the {0} ({1}) at Gear Weirdos for {2} cr. Balance: {3} cr. |
| `hub.economy-shield-emergency` | 6 | Bought the {0} as an emergency shield at the Gear Weirdos shield desk for {1} coins, dipping into the reserve rather than deploying bare. Balance: {2}. | 8 | I bought the {0} for {1} cr as an emergency shield. Balance: {2} cr. |
| `hub.economy-shield-repaired` | 6 | Patched {1} points into the {0} at the Gear Weirdos shield desk for {2} coins ({3}/100 integrity). Balance: {4}. | 8 | I restored {1} Condition to the {0} for {2} cr. Gear Condition: {3}/100; balance: {4} cr. |
| `hub.economy-shield-upgraded` | 6 | Upgraded to the {0} ({1}) at the Gear Weirdos shield desk for {2} coins and left the old {3} on the counter. The Gear Weirdos called it 'mostly theoretical, emotionally proven.' Balance: {4}. | 8 | I upgraded to {0} ({1}) for {2} cr and left {3} behind. Balance: {4} cr. |
| `hub.errand-recover:01` | 5 | Sat on the Security Stamp Maze bench for a minute, breathing until the hands agreed to stop shaking. | 7 | I sat on the Security Stamp Maze bench until my hands stopped shaking. |

## Variant and frequency report

The one-Raider/24h seed-101 UX-1 pacing run is the frequency source. A `Repeat/day` flag means the event kind appears more often than its routed variant pool can be unique in that single day; it does not mean the UX-1 previous-30 guard failed.

| Event kind | Visible/day after | Routed variants | Repeats/day |
|---|---:|---:|---|
| `Arrived` | 169 | 12 | Yes |
| `ConsumableUsed` | 73 | 12 | Yes |
| `Downed` | 8 | 12 | No |
| `DutyEnabled` | 1 | 1 | No |
| `EncounterResolved` | 49 | 12 | Yes |
| `Extracted` | 50 | 13 | Yes |
| `ExtractionStarted` | 53 | 13 | Yes |
| `FoundWeapon` | 6 | 12 | No |
| `ItemAllocated` | 48 | 14 | Yes |
| `KnockedOut` | 7 | 12 | No |
| `KnockedOutReturn` | 7 | 12 | No |
| `PersonalityChanged` | 272 | 12 | Yes |
| `QuietCap` | 84 | 12 | Yes |
| `RaidAdmission` | 58 | 12 | Yes |
| `ReturnedHome` | 50 | 12 | Yes |
| `RobotDefeated` | 27 | 12 | Yes |
| `RobotEscaped` | 26 | 12 | Yes |
| `SearchCompleted` | 35 | 12 | Yes |
| `ShieldLost` | 7 | 12 | No |
| `WeaponLost` | 7 | 12 | No |

### Per-kind aside catalog coverage

| Event kind | Approved variants | Selection-ready |
|---|---:|---:|
| `ActivityInterrupted` | 9 | 9 |
| `AreaActivityCompleted` | 14 | 14 |
| `AreaActivityStarted` | 15 | 15 |
| `AreaDiary` | 14 | 14 |
| `Arrived` | 6 | 6 |
| `ConditionImpact` | 6 | 2 |
| `DeadlineExpired` | 6 | 6 |
| `Departure` | 6 | 1 |
| `Downed` | 6 | 3 |
| `ExtractionDecision` | 14 | 14 |
| `HazardWarning` | 7 | 0 |
| `HiddenPocketEmpty` | 6 | 6 |
| `HiddenPocketSalvaged` | 6 | 0 |
| `ItemAllocated` | 6 | 4 |
| `KnockedOut` | 6 | 6 |
| `OpportunityExhausted` | 7 | 0 |
| `PackingCompleted` | 6 | 6 |
| `PackingStarted` | 6 | 6 |
| `PersonalityChanged` | 20 | 11 |
| `RecoveryStarted` | 6 | 6 |
| `Resilience` | 11 | 11 |
| `RobotDefeatCargoResolved` | 6 | 1 |
| `RobotDefeated` | 8 | 1 |
| `RobotEscaped` | 6 | 1 |
| `SearchCompleted` | 6 | 1 |
| `ShieldAbsorbed` | 9 | 9 |
| `UnmitigatedDamage` | 6 | 6 |

## UX-1 pacing comparison

| Metric | Before | After |
|---|---:|---:|
| Visible entries/day | 903 | 1037 |
| Visible entries/hour mean | 37.6 | 43.2 |
| Visible entries/hour min/max | 24/49 | 31/58 |
| Exact repeat in previous 30 | 0.0% | 0.5% |
| Repeat previous 20 | 0.00% | 0.71% |
| Repeat previous 50 | 51.31% | 25.28% |
| Quiet-cap entries | 100 | 84 |
| Matched secured value | 4707 | 4707 |
| Matched Knocked out | 7 | 7 |
| Matched extractions | 50 | 50 |
| Event logs / Hub commits / gameplay | matched | matched |

The larger visible count is presentation selection only: unique variants reduce exact-line suppression, which releases additional routine facts. Committed event and Hub streams remain byte-identical.

## Placeholder and grammar audit

- All numbered template placeholders retain their original contracts and render with sample values.
- All named aside slots retain `requiredSlots`; the catalog validator still requires exact slot use.
- No `a/an`, plural or long-item grammar failure was found. Item slots are placed after neutral verbs/prepositions rather than articles.
- No requested placeholder could not be made grammatical.
- Transaction receipts that must display Credits or Condition retain those committed values; other prose keeps numbers in UI/details unless the number is part of the joke.

## UX-2 reconciliation

- Diary wording is first person from the Raider.
- `Raider:`, `Handler:`, `Found:`, `Danger:` and outcome text prefixes are removed from rendered diary prose; icons/accent bars carry category.
- The raid result card is inline at the settled point in the newest-first mock feed, not pinned above the Diary.
- Condition examples use the real `40` maximum.
- Section 4.1 terminology is the glossary for templates.
- The designer rulings are rows in UX-2's open-questions table.
- Twelve Extraction and twelve Knocked-out settlement variants are present.

## Verification

- Focused narration/selection/content tests: passed.
- Twelve frozen 8-hour outcome fixtures: 12/12 passed.
- Narration compatibility test: 5/5 fingerprint assertions passed.
- Web: 69 passed, 9 expected skips; production build passed.
- UX-2 Diary mockup: 390x844 rendered at `scrollWidth = 390`, with the settlement card inline and no forbidden text prefixes.
- Full server Release suite: 752/752 passed with constrained parallelism.
- SQL integration/crash: 65/65 passed against disposable SQL Server 2022.
- Final gameplay parity rerun: passed; SHA-256 exactly matches baseline.
- `git diff --check`: passed on the final tree; Markdown links resolve and runtime catalogs contain no raw `ARC` token or forbidden category prefix.

## Complete player-visible inventory

<details><summary>Expand all audited entries</summary>

| ID | Event kind | Source | Variants | Standalone | Voice | Specificity | Freshness | Total | Active | Current text |
|---|---|---|---:|---:|---:|---:|---:|---:|---|---|
| `AC-B-03` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Done. Helmet upright, swagger louder. |
| `AC-B-04` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Done with the shelves. They got one last stare. |
| `AC-B-07` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Completion noted. Bragging has requested a separate review. |
| `AC-C-01` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The map goes away in one careful fold. |
| `AC-C-03` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Done. Socks aligned; caution restored. |
| `AC-C-07` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The final buckle sits square enough. |
| `AC-G-01` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Map closed after one final north check. |
| `AC-G-03` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Done. Buckle tension is back on the dial. |
| `AC-G-07` | `AreaActivityCompleted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Completion recorded. Analysis remains optional. |
| `AC-H-01` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | The map goes back in the pouch, with room for a better one. |
| `AC-H-03` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | The task is complete; the imaginary shelf reports unchanged occupancy. |
| `AC-H-07` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | The last buckle still looks worth keeping. |
| `AD2-C-04` | `AreaDiary` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | That shelf gets one careful glove check before anything else. |
| `AD2-G-03` | `AreaDiary` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The shelf spacing looks like a bad connector layout. |
| `AD2-H-03` | `AreaDiary` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | That shelf already has sentimental storage potential. |
| `AI-C-08` | `ActivityInterrupted` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | Unfinished beats forgetting to leave. |
| `AS-C-01` | `AreaActivityStarted` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | The map comes out with one modest plan and two spare doubts. |
| `AS-C-03` | `AreaActivityStarted` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | The first step gets one cautious sock adjustment. |
| `AS-G-01` | `AreaActivityStarted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The folded map opens. North is under review. |
| `AS-G-03` | `AreaActivityStarted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The boot buckle clicks through its ceremonial startup. |
| `AS-G-07` | `AreaActivityStarted` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | The zipper has begun its least scientific maintenance phase. |
| `AS-H-03` | `AreaActivityStarted` | aside pool | 5 | 2 | 0 | 1 | 2 | 5 | yes | A fresh start, and one pocket has volunteered for duty. |
| `DN-C-03` | `Downed` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Knees on the ground don't mean composure has to follow. |
| `EL-C-03` | `ExtractionDecision` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Leaving is the part of the plan that requires actual feet. |
| `EL-G-03` | `ExtractionDecision` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Even a prototype needs an off switch. |
| `EL-G-06` | `ExtractionDecision` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | A well-designed lever also knows when to release. |
| `ES-C-03` | `ExtractionDecision` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Postponing the exit takes patience, not a promise of safety. |
| `HS-B-03` | `HiddenPocketSalvaged` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | no | Single Sock has made the hidden pocket its own one-footed victory. |
| `HS-C-03` | `HiddenPocketSalvaged` | aside pool | 1 | 2 | 0 | 1 | 2 | 5 | no | The Single Sock now runs secret storage. Its partner would be proud. |
| `HS-H-03` | `HiddenPocketSalvaged` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | no | Vintage Comic Book has found its most devoted secret hideout. |
| `KO-H-03` | `KnockedOut` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | Not even a secret pocket can stow away being out cold. |
| `PC2-B-07` | `PersonalityChanged` | aside pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | The numbers moved somewhere inside. The performance remains opinion. |
| `PC2-C-03` | `PersonalityChanged` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Changed priorities. Both boots remain planted. |
| `PC2-G-07` | `PersonalityChanged` | aside pool | 5 | 2 | 0 | 1 | 2 | 5 | yes | A variable changed, and the machine metaphors became slightly more convincing. |
| `PF-C-03` | `PackingCompleted` | aside pool | 1 | 2 | 0 | 1 | 2 | 5 | yes | The bag's organization is done; the journey home isn't. |
| `PS-G-06` | `PackingStarted` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | Starting to stow makes another compartment sound like a brilliant idea. |
| `RD-C-01` | `RobotDefeated` | aside pool | 2 | 2 | 0 | 2 | 1 | 5 | no | {robot} is defeated and finally off duty. |
| `RS-C-03` | `Resilience` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Reducing a hit is not the same as declining it. |
| `RS-C-06` | `Resilience` | aside pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | Resilience is a cushion, not an exemption from consequences. |
| `RS-G-06` | `Resilience` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | The damage curve just met a stubborn bend. |
| `RS-H-03` | `Resilience` | aside pool | 3 | 2 | 0 | 1 | 2 | 5 | yes | Mitigation is worth more than a suitcase full of compliments. |
| `SH-C-03` | `ShieldAbsorbed` | aside pool | 2 | 2 | 0 | 1 | 2 | 5 | yes | Lost barrier charge is a reminder, not permission to get careless. |
| `hub.activities:04` | `hub.activities` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The mission terminal displayed one error: no. |
| `hub.errand-rest-canteen:03` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | Last Call Canteen says the tubes are improving. Nobody makes eye contact. |
| `narrator.cooperation-both-raiders-cooperate-lower` | `narrator` | narration template | 1 | 1 | 0 | 2 | 2 | 5 | yes | Cooperation: {0}. Both Raiders cooperate. Lower backpack value receives the first, higher-value item; the other receives the second. |
| `narrator.departs-from-entry-tunnel-into` | `narrator` | narration template | 1 | 1 | 0 | 2 | 2 | 5 | yes | {0} departs from Entry Tunnel into Scrapyard Sector 4. First objective: salvage. Secondary objective: returning with same number of limbs. |
| `narrator.leaves-for-eta-s-navigation` | `narrator` | narration template | 1 | 1 | 0 | 2 | 2 | 5 | yes | {0} leaves {1} for {2}. ETA {3}s. Navigation guided by questionable instinct and blind faith. |
| `narrator.no-items-recovered` | `narrator` | narration template | 1 | 2 | 0 | 1 | 2 | 5 | yes | No items recovered |
| `narrator.roomba-prime-escapes-after-rounds` | `narrator` | narration template | 1 | 1 | 0 | 2 | 2 | 5 | yes | Roomba Prime escapes after 3 rounds! The Service Depot locker is lost for this raid. Machine pettiness prevails. |
| `narrator.roomba-prime-is-disabled-the` | `narrator` | narration template | 1 | 1 | 0 | 2 | 2 | 5 | yes | Roomba Prime is disabled! The Service Depot locker is now accessible. Petty administrative revenge achieved. |
| `narrator.secret-hidden-pocket-check-empty` | `narrator` | narration template | 1 | 2 | 0 | 1 | 2 | 5 | yes | Secret Hidden Pocket check: Empty. All unpocketed salvage lost to the ruins. |
| `survival.downed:01` | `survival.downed` | narration pool | 7 | 1 | 1 | 1 | 2 | 5 | yes | Raider is down but still on comms. Breathing: yes. Pride: complicated. |
| `survival.downed:05` | `survival.downed` | narration pool | 7 | 2 | 0 | 1 | 2 | 5 | yes | Attempted to negotiate with the floor for a less judgmental angle. Floor countered with gravel. |
| `survival.downed:06` | `survival.downed` | narration pool | 7 | 2 | 0 | 1 | 2 | 5 | yes | Permit Choir put the revive request on hold. The hold music is just someone stamping forms off-beat. |
| `survival.downed:07` | `survival.downed` | narration pool | 7 | 2 | 0 | 1 | 2 | 5 | yes | Exit Strategy Unlimited map says nearest safe route is six meters left and several life choices ago. |
| `survival.knocked-out:03` | `survival.knocked-out` | narration pool | 8 | 2 | 0 | 1 | 2 | 5 | yes | Recovery crew note said 'found face down near obvious warning sign.' Rude, but complete enough for filing. |
| `survival.knocked-out:07` | `survival.knocked-out` | narration pool | 8 | 2 | 0 | 1 | 2 | 5 | yes | Checked the Secret Hidden Pocket first. Priorities remain legally concerning but emotionally correct. |
| `survival.robot-progress:01` | `survival.robot-progress` | narration pool | 3 | 2 | 0 | 2 | 1 | 5 | yes | Round report: {weapon_name} dealt {raider_damage} damage to {robot_name}. Robot HP: {robot_hp}/{robot_max_hp}. {robot_damage_summary} |
| `survival.robot-progress:02` | `survival.robot-progress` | narration pool | 3 | 2 | 0 | 2 | 1 | 5 | yes | Combat note: {robot_name} absorbed {raider_damage} damage and filed a steam-related complaint. Robot HP: {robot_hp}/{robot_max_hp}. {robot_damage_summary} |
| `tasks.checking:02` | `tasks.checking` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | checks boot grip against the existing floor |
| `tasks.checking:03` | `tasks.checking` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | tightens a buckle without improving any combat stats |
| `tasks.checking:05` | `tasks.checking` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | rehearses moving to cover with the present load |
| `tasks.checking:06` | `tasks.checking` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | checks the radio casing without spending Signal |
| `tasks.general:01` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | reads a worn route label |
| `tasks.general:02` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | examines empty fittings |
| `tasks.general:03` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | rechecks the route notes |
| `tasks.general:04` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | studies a warranty nobody will honor |
| `tasks.general:05` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | catalogs existing warning signs |
| `tasks.general:06` | `tasks.general` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | inspects an empty mounting bracket |
| `tasks.market:01` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | reads an expired shop directory |
| `tasks.market:02` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | examines an empty shelf label |
| `tasks.market:03` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | studies a departure notice with no departure authority |
| `tasks.market:04` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | compares two useless route diagrams |
| `tasks.market:05` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | investigates the existing fittings without finding stock |
| `tasks.market:06` | `tasks.market` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | takes notes on retail archaeology |
| `tasks.surveying:01` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | compares exit signs with the actual connected paths |
| `tasks.surveying:02` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | sketches a route on the back of a warranty |
| `tasks.surveying:03` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | checks the approach from behind existing cover |
| `tasks.surveying:04` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | studies sightlines without opening another container |
| `tasks.surveying:05` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | reviews the route notes and rejects optimism as a compass |
| `tasks.surveying:06` | `tasks.surveying` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | checks the same exit from a less judgmental angle |
| `voice.brawler:02` | `voice.brawler` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The plan is direct. The paperwork can catch up afterward. |
| `voice.brawler:11` | `voice.brawler` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The plan is forward, with apologies available later. |
| `voice.condition:05` | `voice.condition` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | Apology Weather sounds less personal when filed in triplicate. |
| `voice.diary-general:09` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 1 | 2 | 5 | yes | The Before-ish survives best on labels. The labels have very optimistic historians. |
| `voice.diary-general:11` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 1 | 2 | 5 | yes | The Great Downstairs sounds less like an era and more like a basement committee. |
| `voice.diary-general:14` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 1 | 2 | 5 | yes | Old-world companies promised comfort. The warranty survived with questions. |
| `voice.diary-general:15` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 1 | 2 | 5 | yes | The Permit Choir can make silence sound like a required attachment. |
| `voice.diary-general:17` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 1 | 2 | 5 | yes | Civilization is one working stamp away from requesting another stamp. |
| `voice.exit-decision:06` | `voice.exit-decision` | narration pool | 6 | 2 | 0 | 1 | 2 | 5 | yes | The next decision belongs to leaving, loot and stubborn math. |
| `voice.exit:07` | `voice.exit` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | The Exit Strategy Booth calls every scribble a route. Mine qualifies through confidence. |
| `voice.exit:09` | `voice.exit` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | Departure windows are punctual in the way paperwork is punctual. |
| `voice.gadgeteer:02` | `voice.gadgeteer` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | This battery has been assigned three jobs and a supervisory title. |
| `voice.gadgeteer:04` | `voice.gadgeteer` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The equipment is ready. Its instructions remain theoretical. |
| `voice.gadgeteer:06` | `voice.gadgeteer` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Every spare component is essential once the correct component is known. |
| `voice.gadgeteer:10` | `voice.gadgeteer` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The adapter fits something. That is sufficient evidence for phase one. |
| `voice.general:08` | `voice.general` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Home is where the paperwork recognizes your handwriting. |
| `voice.general:09` | `voice.general` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The Before-ish sounds like a filing category with excellent publicity. |
| `voice.general:11` | `voice.general` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | All roads lead to a Tube Routes map. The routes remain a separate matter. |
| `voice.handler-pressure:04` | `voice.handler-pressure` | narration pool | 4 | 2 | 0 | 1 | 2 | 5 | yes | That nudge is encouraging greed with a respectable name. |
| `voice.packing:02` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Packing has entered the stage where straps negotiate load limits. |
| `voice.packing:03` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The available room has requested specifications. |
| `voice.packing:06` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Another item is being considered by the zipper. |
| `voice.packing:08` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Packing turns inventory into a structural debate. |
| `voice.packing:09` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | Cargo and logistics are currently pretending to understand each other. |
| `voice.packing:11` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The straps have opened a meeting before accepting any verdict. |
| `voice.packing:12` | `voice.packing` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The load is under review. Gravity has received no invitation. |
| `voice.robot:10` | `voice.robot` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | That warning tone sounds like a disciplinary meeting with wheels. |
| `voice.shared-exit:02` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | A vehicle is part of the shared plan. Boarding remains a separate fact. |
| `voice.shared-exit:04` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The ride is becoming real somewhere in the shared plan. |
| `voice.shared-exit:06` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The vehicle request is in. Boarding deserves separate evidence. |
| `voice.shared-exit:07` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The shared process exists without inventing any extra passengers. |
| `voice.shared-exit:11` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The vehicle schedule is public within the raid. Personal readiness is separate. |
| `voice.shared-exit:12` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 1 | 2 | 5 | yes | The shared ride carries fine print for every eligible traveler. |
| `voice.travel:08` | `voice.travel` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | The tube map has several arrows and no interest in follow-up questions. |
| `voice.travel:09` | `voice.travel` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | Every pod has one seat and several opinions about the route. |
| `voice.travel:12` | `voice.travel` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | The surface is a short trip if measured in paperwork. |
| `voice.travel:13` | `voice.travel` | narration pool | 13 | 2 | 0 | 1 | 2 | 5 | yes | Arrival is the part the schedule mentions in smaller print. |
| `AC-H-08` | `AreaActivityCompleted` | aside pool | 4 | 2 | 0 | 2 | 2 | 6 | yes | Finishing {activity} leaves the pockets attached and pleased. |
| `AD-C-02` | `Departure` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | no | Leaving {location} is a job for careful feet, not a victory parade. |
| `AR-C-07` | `Arrived` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | No speech required for a route ending at {location}. |
| `AS-H-07` | `AreaActivityStarted` | aside pool | 5 | 2 | 0 | 2 | 2 | 6 | yes | The first strap adjustment makes the backpack sentimental. |
| `EL-C-04` | `ExtractionDecision` | aside pool | 4 | 2 | 0 | 2 | 2 | 6 | yes | At {location}, the way out makes a better argument than more loot. |
| `EL-H-04` | `ExtractionDecision` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | A strategic retreat, not surrender: that's the way home from {location}. |
| `ES-B-01` | `ExtractionDecision` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | For now, the exit route lost the vote to one more look at {location}. |
| `ES-H-07` | `ExtractionDecision` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | The exit can wait; there are possibilities worth exploring at {location}. |
| `HE-B-01` | `HiddenPocketEmpty` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | That pocket has a lot of nerve being empty at {location}. |
| `HE-G-01` | `HiddenPocketEmpty` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | That compartment has optimized itself for emptiness at {location}. |
| `HS-B-02` | `HiddenPocketSalvaged` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | {item} just made a dramatic escape inside a seam. |
| `HW-B-01` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | An intimidating squint answers the warning for {condition}. |
| `HW-B-02` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | The warning for {condition} sounds like the end of a shift nobody wants to finish. |
| `HW-C-02` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | For {condition}, an umbrella sounds more useful than optimism. |
| `HW-C-05` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | The apology in {condition} is less reassuring when it comes with a warning. |
| `HW-G-02` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | If {condition} is apologizing in advance, perhaps its forecast appreciates feedback. |
| `HW-G-05` | `HazardWarning` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | The forecast for {condition} makes waterproofing sound worth considering. |
| `HW-H-08` | `HazardWarning` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | no | The forecast for {condition} raises the question of who approved this much overtime. |
| `KO-C-04` | `KnockedOut` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | The reason is '{source}'; that is a remarkably unhelpful way to end a raid. |
| `PF-H-02` | `PackingCompleted` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | The end of stowing at {location} feels oddly final for a bag that can be opened. |
| `PS-B-04` | `PackingStarted` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | At {location}, greed wants a say about every inch of this bag. |
| `PS-C-04` | `PackingStarted` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | Starting to pack at {location} is no reason to challenge physics. |
| `RD-B-02` | `RobotDefeated` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | no | In the cleaning drama, {robot} gets the role of defeated star. |
| `RD-H-02` | `RobotDefeated` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | The defeated {robot} has finally retired from aggressive housekeeping. |
| `RS-C-07` | `Resilience` | aside pool | 4 | 2 | 0 | 2 | 2 | 6 | yes | No applause is owed for that reduced hit from {source}. |
| `RS-G-01` | `Resilience` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | Resilience added some damping to the impact of {source}. |
| `RV-H-02` | `RecoveryStarted` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | Recovery at {location} is the one break no collection can improve. |
| `RX-B-02` | `RobotEscaped` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | no | Apparently {robot} calls that escape a cleaning appointment. |
| `RX-C-04` | `RobotEscaped` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | no | An escaping machine is not an invitation to linger at {location}. |
| `SH-B-06` | `ShieldAbsorbed` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | That shield charge went out swinging. |
| `SH-C-06` | `ShieldAbsorbed` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | Even a good shield is an umbrella, not a roof. |
| `SH-G-02` | `ShieldAbsorbed` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | The shield's drain at {location} leaves efficiency sounding like wishful thinking. |
| `SH-G-03` | `ShieldAbsorbed` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | That shield just converted charge into a very persuasive argument. |
| `SH-H-03` | `ShieldAbsorbed` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | yes | That shield charge was a terrible thing to lose. |
| `SI-H-05` | `ItemAllocated` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | An award of {item} goes straight into the collection, pending a debate on its merits. |
| `SN-G-04` | `SearchCompleted` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | The tool cage yielded zero specimens for analysis at {location}. |
| `SX-C-01` | `OpportunityExhausted` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | A spent chance at {location} deserves a careful sigh. |
| `SX-C-02` | `OpportunityExhausted` | aside pool | 2 | 2 | 0 | 2 | 2 | 6 | no | That locker at {location} is past the point of being worth a search. |
| `UD-B-02` | `UnmitigatedDamage` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | That hit from {source} bypassed the polite layer. |
| `UD-C-03` | `UnmitigatedDamage` | aside pool | 3 | 2 | 0 | 2 | 2 | 6 | yes | That unshielded hit makes an imaginary barrier sound sensible. |
| `UD-G-03` | `UnmitigatedDamage` | aside pool | 1 | 2 | 0 | 2 | 2 | 6 | yes | The damage skipped the shield step as though it wasn't in the design. |
| `narrator.arrives-at-area-looks-structurally` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} arrives at {1}. Area looks structurally questionable and rich in salvageable regret. |
| `narrator.autonomous-duty-is-enabled-the` | `narrator` | narration template | 1 | 2 | 1 | 1 | 2 | 6 | yes | Autonomous duty is enabled. The Raider will join an eligible raid without a Handler deployment. |
| `narrator.begins-packing-salvage-into-backpack` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} begins packing salvage into backpack (+{1} value). |
| `narrator.calls-extraction-the-shuttle-requests` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} calls extraction. The shuttle requests exact change and no emotional baggage. |
| `narrator.catching-breath-and-recovering-from` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} catching breath and recovering from the contest. Dignity slowly recharging. |
| `narrator.checks-in-the-handler-is` | `narrator` | narration template | 1 | 1 | 1 | 2 | 2 | 6 | yes | {0} checks in. The Handler is optional. The paperwork is not. |
| `narrator.crosses-paths-with-another-operative` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} crosses paths with another operative at {1}. Eye contact made; neither looks pleased. |
| `narrator.duty-paused-the-raider-will` | `narrator` | narration template | 1 | 2 | 1 | 1 | 2 | 6 | yes | Duty paused. The Raider will finish any current raid and skip future admissions. |
| `narrator.encounters-roomba-prime-at-it` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} encounters Roomba Prime at {1}. It emits a high-pitched warning tone that is somehow worse than silence. |
| `narrator.enters-the-ongoing-raid-from` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} enters the ongoing raid from Desperanza. Transit was bumpy; survival expectations remain realistic. |
| `narrator.extracts-the-loot-made-it` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} extracts. The loot made it home; the dignity remains unaccounted for. |
| `narrator.finds-already-emptied-no-consolation` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} finds {1} already emptied. No consolation loot has materialized. |
| `narrator.finished-packing-backpack-now-slightly` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} finished packing. Backpack now slightly heavier and substantially louder. |
| `narrator.joins-combat-against-roomba-prime` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} joins combat against Roomba Prime. Strength in numbers, assuming everyone hits the chassis. |
| `narrator.recovered` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} recovered {1} |
| `narrator.recovered-composure-ready-to-proceed` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} recovered composure. Ready to proceed. |
| `narrator.recovered-value-securing-cargo-with` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} recovered {1} (+{2} value). Securing cargo with industrial tape. |
| `narrator.roomba-prime-has-health-it` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | Roomba Prime has {0}/70 health. It deals {1} damage to each fighter. |
| `narrator.search-resolved-at` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | Search resolved at {0}. |
| `narrator.searches-at-standard-operating-procedure` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} searches at {1}. Standard operating procedure: rifle through containers and hope nothing hums. |
| `narrator.searches-humming-crate-at-salvage` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} searches humming crate at Salvage Yard. Crate vibrates with the promise of something valuable or aggressively loud. |
| `narrator.searches-locker-at-service-depot` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} searches locker at Service Depot. Spare parts detected alongside an expired warranty on optimism. |
| `narrator.searches-staycation-locker-at-market` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} searches STAYCATION locker at Market. Locker hums with the faint scent of someone who planned to relax and then didn't. |
| `narrator.secret-hidden-pocket-check-x` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | Secret Hidden Pocket check: 1x {0} (Val: {1}) salvaged. The dark safe spot delivers. |
| `narrator.solosearch-only-one-eligible-raider` | `narrator` | narration template | 1 | 1 | 1 | 2 | 2 | 6 | yes | SoloSearch: {0}. Only one eligible Raider was present at the shared deadline. No opponent was invented; they recover both items. |
| `narrator.used-field-supplies` | `narrator` | narration template | 1 | 2 | 0 | 2 | 2 | 6 | yes | {0} used field supplies. |
| `survival.downed:02` | `survival.downed` | narration pool | 7 | 2 | 0 | 2 | 2 | 6 | yes | Using the backpack as a pillow while waiting for consequences to finish loading. |
| `survival.downed:03` | `survival.downed` | narration pool | 7 | 2 | 0 | 2 | 2 | 6 | yes | Comms reduced to breathing, static, and one very judgmental backpack buckle. |
| `survival.downed:04` | `survival.downed` | narration pool | 7 | 2 | 1 | 1 | 2 | 6 | yes | Raider requested a revive. Signal accounting immediately opened a fresh invoice. |
| `survival.knocked-out:02` | `survival.knocked-out` | narration pool | 8 | 2 | 0 | 2 | 2 | 6 | yes | Recovery form asked for cause of failure. Wrote 'overconfidence with accessories.' Hatch Authority accepted it immediately. |
| `survival.knocked-out:05` | `survival.knocked-out` | narration pool | 8 | 2 | 0 | 2 | 2 | 6 | yes | Recovery shower ran cold. Water Ration Desk called this a character-building allocation. |
| `survival.knocked-out:08` | `survival.knocked-out` | narration pool | 8 | 2 | 0 | 2 | 2 | 6 | yes | Hatch Authority scheduled an exit interview about your entrance decisions. |
| `survival.robot-progress:03` | `survival.robot-progress` | narration pool | 3 | 2 | 1 | 2 | 1 | 6 | yes | Exchange logged: Raider bonked {robot_name} for {raider_damage}. Robot HP: {robot_hp}/{robot_max_hp}. {robot_damage_summary} |
| `tasks.checking:01` | `tasks.checking` | narration pool | 6 | 2 | 0 | 2 | 2 | 6 | yes | tests the backpack straps |
| `tasks.checking:04` | `tasks.checking` | narration pool | 6 | 2 | 0 | 2 | 2 | 6 | yes | checks that the cargo manifest matches the backpack |
| `voice.allocation:07` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | The Pawn Desk says every object has a future. Mine appears to involve paperwork. |
| `voice.allocation:09` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | Coupon Barons calculate discounts in a currency called almost enough. |
| `voice.allocation:10` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | Bravado Battery promises courage; the cell requests a quieter audience. |
| `voice.allocation:11` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | Nearly Fresh advertises shelf life as a matter for arbitration. |
| `voice.allocation:12` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | An OopsAll Logistics label proves intent, not delivery. |
| `voice.allocation:13` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | ComfortCo guaranteed comfort until further notice. The notice is missing. |
| `voice.allocation:14` | `voice.allocation` | narration pool | 14 | 2 | 0 | 2 | 2 | 6 | yes | A coupon is a promise with arithmetic attached. |
| `voice.consumable:07` | `voice.consumable` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Nearly Fresh calls this a snack. The wrapper declined to provide a date. |
| `voice.consumable:08` | `voice.consumable` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Water Ration Desk says hydration improves paperwork posture. |
| `voice.diary-general:13` | `voice.diary-general` | narration pool | 17 | 2 | 0 | 2 | 2 | 6 | yes | The Water Ration Desk believes every sip needs a witness. |
| `voice.exit-decision:05` | `voice.exit-decision` | narration pool | 6 | 2 | 0 | 2 | 2 | 6 | yes | Extraction is on the table. The table is crowded. |
| `voice.general:07` | `voice.general` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Desperanza defines a shortcut as two stamps and a witness. |
| `voice.handler-save:01` | `voice.handler-save` | narration pool | 4 | 2 | 1 | 1 | 2 | 6 | yes | The Handler says save. The wallet returns to defensive posture. |
| `voice.hoarder:09` | `voice.hoarder` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Backpack has room in the category marked possible. |
| `voice.packing:01` | `voice.packing` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Backpack is considering its cargo capacity philosophically. |
| `voice.packing:04` | `voice.packing` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Backpack and its load maintain an audible professional disagreement. |
| `voice.packing:10` | `voice.packing` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Backpack remains the authority on weight distribution. |
| `voice.returned-home:07` | `voice.returned-home` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Desperanza accepted the return without asking for a happier version. |
| `voice.robot-aftermath:11` | `voice.robot-aftermath` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The argument with the A.R.C. unit has stopped generating replies. |
| `voice.robot:02` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 1 | 6 | yes | I would like to speak to the unit's warranty department. |
| `voice.robot:07` | `voice.robot` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | That A.R.C. unit has no supervisor and behaves accordingly. |
| `voice.robot:08` | `voice.robot` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The chassis has the confidence of a machine with lifetime tenure. |
| `voice.robot:09` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 1 | 6 | yes | I would appeal to the unit. It appears to be the entire department. |
| `voice.search:07` | `voice.search` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | OopsAll Logistics defines delivered as the point at which nobody can find the package. |
| `voice.search:08` | `voice.search` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Nearly Fresh labels snacks by legal weather, not calendar. |
| `voice.shared-exit:01` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The shared Extraction plan exists. It has acquired transportation paperwork. |
| `voice.shared-exit:03` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Shared Extraction has been announced. The queue has no known author. |
| `voice.shared-exit:05` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | Shared Extraction is transportation with witnesses and still no shared certainty. |
| `voice.shared-exit:09` | `voice.shared-exit` | narration pool | 12 | 2 | 1 | 1 | 2 | 6 | yes | Shared departure is underway. Each Raider keeps their own appointment. |
| `voice.shared-exit:10` | `voice.shared-exit` | narration pool | 12 | 2 | 0 | 2 | 2 | 6 | yes | The Extraction plan has several committed facts and no shared guesswork. |
| `voice.travel:10` | `voice.travel` | narration pool | 13 | 2 | 0 | 2 | 2 | 6 | yes | The Hatch Authority handles departure forms. Gravity handles the rest. |
| `AC-B-01` | `AreaActivityCompleted` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The map is folded. My boots won the argument. |
| `AD2-B-01` | `AreaDiary` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | My boots could give that folded map better posture. |
| `AD2-B-03` | `AreaDiary` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | That shelf gets my shoulder-level respect, briefly. |
| `AD2-B-07` | `AreaDiary` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The task continues. My reputation has begun preparing the highlight reel. |
| `AD2-C-03` | `AreaDiary` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | My socks prefer measured steps, even during a slow minute. |
| `AD2-C-07` | `AreaDiary` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | No conclusion has earned my signature yet. |
| `AD2-H-01` | `AreaDiary` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | My map pouch is guarding this route like a family heirloom. |
| `AR-G-03` | `Arrived` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | Arrival confirms my theory that the route leads somewhere. |
| `AS-B-01` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | My boots open the map like it owes them money. |
| `AS-B-03` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | The task has begun. My confidence arrived earlier. |
| `AS-B-07` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | The first step gets my helmet's full endorsement. |
| `AS-H-04` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | My pouch is already courting the nearest shelf. |
| `DL-B-03` | `DeadlineExpired` | aside pool | 1 | 2 | 2 | 1 | 2 | 7 | yes | That expired deadline earned the stopwatch in my head a glare. |
| `EL-B-03` | `ExtractionDecision` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | My boots know a dramatic exit when they hear one. |
| `ES-G-03` | `ExtractionDecision` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The exit can wait while my curiosity edits the ending. |
| `HE-C-03` | `HiddenPocketEmpty` | aside pool | 1 | 2 | 2 | 1 | 2 | 7 | yes | The empty pocket is no reason to panic about my secret storage. |
| `HI-H-03` | `ConditionImpact` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I refuse to pretend a jolt from the conditions was a welcome interruption. |
| `PC-G-09` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | no | Panic Paddles recognized an exceptional test subject and lifted my spirits. |
| `PC2-B-03` | `PersonalityChanged` | aside pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | A setting changed. My confidence is treating that as fresh material. |
| `PC2-B-04` | `PersonalityChanged` | aside pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | My temper shifted. My shoulders are already arguing for it. |
| `PC2-C-07` | `PersonalityChanged` | aside pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | My priorities moved; my socks request ten seconds. |
| `PC2-G-03` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | The configuration changed. Naturally, I already have a theory. |
| `PC2-H-03` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 1 | 2 | 7 | yes | My priorities shifted; my pockets adjusted their furniture. |
| `PF-H-06` | `PackingCompleted` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | Stowing is complete; the bag and my ambitions remain on speaking terms. |
| `RS-B-06` | `Resilience` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | My backbone just negotiated a discount on the damage. |
| `RX-G-03` | `RobotEscaped` | aside pool | 1 | 2 | 2 | 1 | 2 | 7 | no | Anxietick escaped; my diagnosis of its worries is flawless anyway. |
| `SH-H-06` | `ShieldAbsorbed` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | Watching the barrier spend energy leaves my miserly heart wincing. |
| `SN-B-03` | `SearchCompleted` | aside pool | 1 | 2 | 2 | 1 | 2 | 7 | no | The lost-and-found lived up to half its name; I found nothing. |
| `VOICE1-Arrived-01` | `Arrived` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I arrived. The map and my doubts have reached the same place. |
| `VOICE1-ConditionImpact-02` | `ConditionImpact` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | The condition hit as advertised. I have opened a complaint on the weather. |
| `VOICE1-DeadlineExpired-03` | `DeadlineExpired` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I reached the deadline empty-handed. The floor inherited the argument. |
| `VOICE1-DeadlineExpired-16` | `DeadlineExpired` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | The deadline arrived. I let Medbay inherit the remaining paperwork. |
| `VOICE1-Downed-05` | `Downed` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | I am down. The floor has temporary ownership of the discussion. |
| `VOICE1-HiddenPocketEmpty-06` | `HiddenPocketEmpty` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I checked the Secret Hidden Pocket. Its confidentiality was excellent. |
| `VOICE1-HiddenPocketEmpty-17` | `HiddenPocketEmpty` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I checked the Secret Hidden Pocket. It defended its emptiness professionally. |
| `VOICE1-KnockedOut-07` | `KnockedOut` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I was Knocked out. Medbay has inherited the argument. |
| `VOICE1-RecoveryStarted-10` | `RecoveryStarted` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | I stopped to recover. Pride can keep watch. |
| `VOICE1-RobotDefeatCargoResolved-11` | `RobotDefeatCargoResolved` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | The salvage decision is committed. I will respect it dramatically. |
| `VOICE1-RobotDefeated-13` | `RobotDefeated` | aside pool | 3 | 1 | 2 | 2 | 2 | 7 | yes | The A.R.C. unit is disabled. Our meeting has improved. |
| `VOICE1-RobotEscaped-12` | `RobotEscaped` | aside pool | 3 | 1 | 2 | 2 | 2 | 7 | yes | The A.R.C. unit left. I accept its resignation. |
| `VOICE1-SearchCompleted-14` | `SearchCompleted` | aside pool | 2 | 2 | 2 | 1 | 2 | 7 | yes | The search ended. My expectations remain under review. |
| `VOICE1-UnmitigatedDamage-15` | `UnmitigatedDamage` | aside pool | 3 | 2 | 2 | 1 | 2 | 7 | yes | The hit got through. My objections remain documented. |
| `diary.handler-calm` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The Handler sent calm. I inspect the nearest exit and call it restraint. |
| `diary.handler-economy-expired` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The economy nudge expired before a decision. My Signal came back with no comments. |
| `diary.handler-save` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The Handler suggested save. My Credits return to defensive posture. |
| `diary.handler-save-applied` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The Handler's Save advice took hold. I guarded the reserve at the next trade. |
| `diary.handler-spend` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The Handler suggested spend. I loosen my wallet's committee. |
| `diary.handler-spend-applied` | `Handler` | narration template | 1 | 2 | 2 | 1 | 2 | 7 | yes | The Handler's Spend advice took hold. I made the next trade less cautious. |
| `hub.activities:01` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I ran a gear check. Everything is technically present; confidence remains borderline. |
| `hub.activities:02` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I spilled synth-coffee on my boots. The boots took it personally. |
| `hub.activities:03` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I sat on a cot. The springs made one noise of professional judgment. |
| `hub.activities:07` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I studied the Tube Routes map. The dotted line means administrative confidence. |
| `hub.activities:08` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I watched Hydroponic Arguments debate lettuce custody. The lettuce declined testimony. |
| `hub.activities:11` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I counted the pod seats. The missing one had the best reviews. |
| `hub.activities:12` | `hub.activities` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I inspected the departure board. It denied any personal connection to departures. |
| `hub.errand-recover:01` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I sat on the Security Stamp Maze bench until my hands stopped shaking. |
| `hub.errand-recover:02` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I drank a regulation cup. My limbs and morale remain unchanged. |
| `hub.errand-recover:03` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I leaned on the tube-pod wall until the floor stopped feeling like a raid. |
| `hub.errand-recover:05` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I counted my breaths and my spare straps. Both passed inspection. |
| `hub.errand-rest-canteen:02` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I claimed a Canteen stool. It has seen worse raids and says so. |
| `hub.errand-rest-canteen:04` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I rested beside the synth-coffee machine while it rehearsed disappointment. |
| `hub.errand-rest-canteen:05` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | My Canteen cup is warm enough to be called infrastructure. |
| `hub.errand-rest-canteen:06` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I finished resting before the stool requested an assessment. |
| `hub.errand-rest-outpost:02` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | The Exit Strategy Booth map is upside down; my confidence remains upright. |
| `hub.errand-rest-outpost:04` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I let the pod board cycle through departures nobody ordered. |
| `hub.errand-rest-outpost:05` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | The outpost bench accepted me without a witness. |
| `narrator.acknowledged-handler-transmission` | `narrator` | narration template | 1 | 2 | 1 | 2 | 2 | 7 | yes | {0} acknowledged Handler transmission. |
| `narrator.returns-to-desperanza-with-secured` | `narrator` | narration template | 1 | 2 | 1 | 2 | 2 | 7 | yes | {0} returns to Desperanza with {1} secured items. Paperwork awaiting Handler stamp. |
| `narrator.the-ongoing-raid-closes-after` | `narrator` | narration template | 1 | 2 | 1 | 2 | 2 | 7 | yes | The ongoing raid closes after its last Raider returns to Desperanza. |
| `settlement.extracted:05` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I extracted with the goods and a newly promoted exit policy. |
| `settlement.extracted:06` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The ride was late, the haul was early, and I am calling that balanced. |
| `settlement.extracted:07` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I returned carrying evidence that the plan was almost sensible. |
| `settlement.extracted:08` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | My cargo reached the Stash. Its stories are immediately exaggerated. |
| `settlement.extracted:09` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I got home with the haul and both boots in the same general era. |
| `settlement.extracted:12` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I came home richer and only administratively exhausted. |
| `settlement.knocked-out:01` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I was Knocked out. The floor has submitted a surprisingly strong after-action report. |
| `settlement.knocked-out:03` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I lost the raid, not the lesson, though the lesson is currently upside down. |
| `settlement.knocked-out:05` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I woke in recovery with no haul and one improved opinion about exits. |
| `settlement.knocked-out:06` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The raid ended on the floor. I will claim a strategic viewing position. |
| `settlement.knocked-out:07` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I was Knocked out, which confirms the warning signs were not decorative. |
| `settlement.knocked-out:08` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | Recovery stamped me ALIVE ENOUGH. I accept the limited warranty. |
| `settlement.knocked-out:09` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | My return was medically impressive and otherwise underreviewed. |
| `settlement.knocked-out:10` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The medbay found me before dignity did. Search efforts continue separately. |
| `survival.knocked-out:01` | `survival.knocked-out` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | Medbay stamped me RETURNED MOSTLY, then sent the stamp to Security for emotional verification. |
| `survival.knocked-out:06` | `survival.knocked-out` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | Medbay punched my loyalty card. One more disaster and the ice pack is free. |
| `voice.admission:02` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | Departure is approved. My confidence is still under review. |
| `voice.admission:04` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The pod has accepted me. Gravity has accepted the rest. |
| `voice.admission:07` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The gate opened. I interpret that as institutional optimism. |
| `voice.admission:08` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I leave the Hub with a sensible plan and worse timing. |
| `voice.admission:09` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have been cleared for departure. The route has not cleared anything. |
| `voice.admission:10` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I take my place in the departure line. It seems overstaffed. |
| `voice.admission:11` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The admission stamp is dry. My judgment remains theoretical. |
| `voice.admission:12` | `voice.admission` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I begin the raid cycle. My errands are now someone else's problem. |
| `voice.allocation:01` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I call it strategic infrastructure. Don't ask. |
| `voice.allocation:02` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I'm putting this on the manifest, not on a pedestal. Yet. |
| `voice.allocation:03` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I consider sentimental value a perfectly legitimate accounting category. |
| `voice.allocation:04` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I'm keeping my justification brief: could be useful. |
| `voice.allocation:05` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I can defend this decision in writing. Please don't request the writing. |
| `voice.allocation:06` | `voice.allocation` | narration pool | 14 | 2 | 2 | 1 | 2 | 7 | yes | I'm treating this as the foundation of a very specific future strategy. |
| `voice.arrival:01` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I arrived. The exits may begin presenting their cases. |
| `voice.arrival:02` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am at the location. The map has been notified. |
| `voice.arrival:03` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I made the arrival without improving the architecture. |
| `voice.arrival:04` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The destination and I now share one complicated relationship. |
| `voice.arrival:05` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I reached the area. My boots accept partial credit. |
| `voice.arrival:06` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I arrived before confidence. It promised to catch up. |
| `voice.arrival:07` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The route ended here. My reservations found a bench. |
| `voice.arrival:08` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am on site, which sounds more official than I feel. |
| `voice.arrival:09` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The place is real. My approval is still provisional. |
| `voice.arrival:10` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I arrived with the map and one less useful certainty. |
| `voice.arrival:11` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The destination looks occupied by itself. I will proceed politely. |
| `voice.arrival:12` | `voice.arrival` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I reached the agreed area. Nobody checked who agreed. |
| `voice.brawler:01` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have elected to make this problem regret its posture. |
| `voice.brawler:03` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am applying confidence at a range best measured in apologies. |
| `voice.brawler:05` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I heard a problem. It appears to have volunteered for a meeting. |
| `voice.brawler:07` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I met the complication at conversational volume plus confidence. |
| `voice.brawler:08` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The obstacle can revise its position after one more glance at me. |
| `voice.brawler:09` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I choose the direct route. Subtlety is still packing. |
| `voice.brawler:10` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have enough confidence for both sides of this argument. |
| `voice.brawler:12` | `voice.brawler` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am bringing momentum. The details may follow. |
| `voice.complete-checking:01` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I concluded the inspection before the zipper requested counsel. |
| `voice.complete-checking:02` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider my baggage relationship functional, pending appeal. |
| `voice.complete-checking:03` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I signed off on the straps. The signature carries no warranty. |
| `voice.complete-checking:04` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I can proceed with a reasonable amount of unreasonable confidence. |
| `voice.complete-checking:05` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I passed the buckles. They remain smug about it. |
| `voice.complete-checking:06` | `voice.complete-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I checked my footing and straps; I should keep moving. |
| `voice.complete-rummaging:01` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I completed a thorough review of empty-space management. |
| `voice.complete-rummaging:02` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I satisfied my curiosity. My greed submitted a dissent. |
| `voice.complete-rummaging:03` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I left the empty fittings off the souvenir manifest. |
| `voice.complete-rummaging:04` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I found useful directions and several questionable priorities. |
| `voice.complete-rummaging:05` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I accepted the shelves' surrendered dust without ceremony. |
| `voice.complete-rummaging:06` | `voice.complete-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I established one rummaging fact: emptiness is heavily defended. |
| `voice.complete-surveying:01` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I filed the route notes under optimism with supporting evidence. |
| `voice.complete-surveying:02` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider the survey adequate. Adequate is a generous department. |
| `voice.complete-surveying:03` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I can stop reading the signs and start disputing their implications. |
| `voice.complete-surveying:04` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I give my reservations travel-advisory clearance. |
| `voice.complete-surveying:05` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I mapped the route. My confidence has no approved destination. |
| `voice.complete-surveying:06` | `voice.complete-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I found two exits and one reason to distrust both. |
| `voice.condition:01` | `voice.condition` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider this forecast a workplace grievance. |
| `voice.condition:02` | `voice.condition` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | My socks oppose the atmospheric agenda. |
| `voice.condition:03` | `voice.condition` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I prefer weather without administrative ambition. |
| `voice.condition:04` | `voice.condition` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | My optimism needs a waterproof case. |
| `voice.condition:06` | `voice.condition` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider a forecast with no forms a suspiciously generous forecast. |
| `voice.consumable:01` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider adhesive a bedside manner. |
| `voice.consumable:02` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | My treatment plan needs a laminated apology. |
| `voice.consumable:03` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I prefer medical tape without motivational quotes. |
| `voice.consumable:04` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | My confidence comes in questionable packaging. |
| `voice.consumable:05` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider premium panic a billing category. |
| `voice.consumable:06` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | My dignity is not covered by the warranty. |
| `voice.consumable:09` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I used the supply. It has earned one optimistic line in the manifest. |
| `voice.consumable:10` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The treatment is complete. My confidence requests a smaller billing envelope. |
| `voice.consumable:11` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I applied the field supply with full respect for its warnings. |
| `voice.consumable:12` | `voice.consumable` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I feel more prepared. The packaging remains emotionally unavailable. |
| `voice.diary-checking:01` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My zipper has retained opposing counsel. |
| `voice.diary-checking:03` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My socks deserve a grievance procedure. |
| `voice.diary-checking:04` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I distrust buckles with management ambitions. |
| `voice.diary-checking:05` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My baggage relationship needs firmer boundaries. |
| `voice.diary-checking:06` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I prefer warranties without emotional exclusions. |
| `voice.diary-checking:07` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My confidence is held together by adhesive. |
| `voice.diary-checking:08` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I consider preventive embarrassment a sound investment. |
| `voice.diary-general:01` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I consider empty shelves an aggressive sales strategy. |
| `voice.diary-general:02` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | My curiosity has terrible credit. |
| `voice.diary-general:03` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I resent the retail markup on disappointment. |
| `voice.diary-general:04` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | My priorities need a returns policy. |
| `voice.diary-general:05` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I consider nostalgia a poorly labeled aisle. |
| `voice.diary-general:06` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | My ambition exceeds the shelving specification. |
| `voice.diary-general:07` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I prefer directions without a subscription. |
| `voice.diary-general:08` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | My patience qualifies as antique stock. |
| `voice.diary-general:10` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I consider lettuce custody a matter for Hydroponic Arguments. |
| `voice.diary-general:16` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 1 | 2 | 7 | yes | I trust the hub's directions as far as I can fold them. |
| `voice.diary-surveying:01` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I consider north a suggestion with excellent branding. |
| `voice.diary-surveying:02` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My route notes need an optimism disclaimer. |
| `voice.diary-surveying:03` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I prefer exits with fewer philosophical requirements. |
| `voice.diary-surveying:04` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My sense of direction is on probation. |
| `voice.diary-surveying:05` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I distrust confidence sold without a map. |
| `voice.diary-surveying:06` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My clipboard deserves hazard pay. |
| `voice.diary-surveying:07` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | I consider signage a complicated relationship. |
| `voice.diary-surveying:08` | `voice.diary-surveying` | narration pool | 8 | 2 | 2 | 1 | 2 | 7 | yes | My reservations have acquired their own appendix. |
| `voice.exit-decision:02` | `voice.exit-decision` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | The exit question has my attention and my least useful confidence. |
| `voice.exit-decision:04` | `voice.exit-decision` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I give the route out one serious review. |
| `voice.exit:02` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I consider leaving an investment in future rummaging. |
| `voice.exit:04` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | Boarding priority is worth none of my remaining dignity. |
| `voice.exit:05` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I keep my panic optional and my paperwork accessible. |
| `voice.exit:06` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I rate this exit strategy above the alternative. |
| `voice.exit:08` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | The platform is a meeting place for me and a deadline. |
| `voice.exit:11` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I will board when ready. My dignity needs separate transport. |
| `voice.exit:13` | `voice.exit` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | The Exit Strategy Booth says nearby. My boots have filed an appeal. |
| `voice.gadgeteer:01` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I packed the adapter. Now I need to identify what it adapts. |
| `voice.gadgeteer:03` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have a tool for this. The tool is currently evaluating me. |
| `voice.gadgeteer:05` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am optimizing the plan around the device I brought by mistake. |
| `voice.gadgeteer:07` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I assigned the spare component to a plausible role. |
| `voice.gadgeteer:08` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The device has three settings. I respect one of them. |
| `voice.gadgeteer:09` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am ready to diagnose the problem after the machine stops volunteering. |
| `voice.gadgeteer:11` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I can explain the tool's purpose once it chooses a problem. |
| `voice.gadgeteer:12` | `voice.gadgeteer` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I brought a spare wire. Its confidence is currently transferable. |
| `voice.general:01` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm filing that under cautiously optimistic. |
| `voice.general:02` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm treating this as routine. Routine has declined to comment. |
| `voice.general:03` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I would like my paperwork waterproof. |
| `voice.general:04` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider my confidence provisional, like the flooring. |
| `voice.general:05` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm submitting my concerns in the form of continued movement. |
| `voice.general:06` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm maintaining a professional distance from my own judgment. |
| `voice.general:10` | `voice.general` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I maintain a respectful distance from the hydroponic committee. |
| `voice.handler-call-extract:02` | `voice.handler-call-extract` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | A vehicle request came in. I reserve my applause until boarding. |
| `voice.handler-call-extract:03` | `voice.handler-call-extract` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler wants the ride. For once, the route and I agree. |
| `voice.handler-calm:01` | `voice.handler-calm` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler says calm. I lower my voice and inspect the nearest exit. |
| `voice.handler-calm:02` | `voice.handler-calm` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | A calm voice in my ear. I will pretend survival was my idea. |
| `voice.handler-calm:04` | `voice.handler-calm` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler wants me steady. I have promoted panic to an advisory role. |
| `voice.handler-depart:01` | `voice.handler-depart` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Departure confirmed. I board before the vehicle develops paperwork. |
| `voice.handler-depart:03` | `voice.handler-depart` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Boarding now. My hesitation was not approved for transit. |
| `voice.handler-pressure:02` | `voice.handler-pressure` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Pressure in my ear. The next valuable find suddenly looks professional. |
| `voice.handler-ready-up:02` | `voice.handler-ready-up` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler put me back in the departure line. I wait for the next admission. |
| `voice.handler-ready-up:03` | `voice.handler-ready-up` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The wait remains, but I am queued with better intention and the same paperwork. |
| `voice.handler-ready-up:04` | `voice.handler-ready-up` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Ready Up means I am queued. My errands have submitted a protest. |
| `voice.handler-save:02` | `voice.handler-save` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Save reached me. My Credits have stopped making eye contact. |
| `voice.handler-save:04` | `voice.handler-save` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler likes savings. I can respect money that stays nearby. |
| `voice.handler-spend:01` | `voice.handler-spend` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler says spend. I loosen the wallet, not my standards. |
| `voice.handler-spend:02` | `voice.handler-spend` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | Spend reached me. The reserve has been invited to reconsider. |
| `voice.handler-spend:03` | `voice.handler-spend` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | The Handler recommends commerce. I hear cautious approval and expensive possibilities. |
| `voice.handler-spend:04` | `voice.handler-spend` | narration pool | 4 | 2 | 2 | 1 | 2 | 7 | yes | I will spend more freely, assuming the Gear Weirdos say something useful. |
| `voice.hoarder:01` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have a system. Please don't audit it. |
| `voice.hoarder:02` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I can justify this in writing. My handwriting is classified. |
| `voice.hoarder:03` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider restraint an optional accessory. |
| `voice.hoarder:04` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm emotionally invested in the phrase 'could be useful'. |
| `voice.hoarder:05` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I prefer to call it inventory ambition. |
| `voice.hoarder:06` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm budgeting for regret. It's a renewable resource. |
| `voice.hoarder:07` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider hoarding a form of long-term strategic planning. |
| `voice.hoarder:08` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I can call that future infrastructure without a straight face. |
| `voice.hoarder:10` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I refuse to waste a useful object before its destiny files paperwork. |
| `voice.hoarder:11` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I keep the option open. Options have been underrepresented in my inventory. |
| `voice.hoarder:12` | `voice.hoarder` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | One day this will solve a problem. I have reserved that day. |
| `voice.packing:05` | `voice.packing` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I keep cargo and plausible deniability equally close to the manifest. |
| `voice.packing:07` | `voice.packing` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The load and my future posture are in negotiation. |
| `voice.returned-home:02` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I returned home with the secured cargo still officially mine. |
| `voice.returned-home:04` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I made it home. The route can stop taking credit now. |
| `voice.returned-home:05` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The Stash doors opened. My return has become evidence. |
| `voice.returned-home:06` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am back with the haul; dignity may arrive in a second trip. |
| `voice.returned-home:09` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The return is complete. My boots request a smaller audience. |
| `voice.returned-home:11` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I returned in one recognized body shape and several administrative pieces. |
| `voice.returned-home:12` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The raid is behind me. Home has resumed its usual paperwork. |
| `voice.robot-aftermath:03` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The fight is over. My complaint remains open. |
| `voice.robot-aftermath:04` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The machine encounter concluded. I retain several unhelpful insights. |
| `voice.robot-aftermath:05` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The aftermath gives me a more respectful opinion of treads. |
| `voice.robot-aftermath:07` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The encounter closed before my final speech. |
| `voice.robot-aftermath:09` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The unit and I concluded business at different levels of dignity. |
| `voice.robot-aftermath:12` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I survived another machine department. The performance review can wait. |
| `voice.robot:03` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I entered strategic denial mode. It is a recognized posture. |
| `voice.robot:04` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I consider confidence a defense strategy with disappointing peer review. |
| `voice.robot:05` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I requested that this become a workplace disagreement. |
| `voice.robot:06` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I am reserving dignity for the maintenance review. |
| `voice.robot:11` | `voice.robot` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | We both have maintenance schedules. Only one of us brought tools. |
| `voice.search:01` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I have a system. The system involves suspicious containers. |
| `voice.search:02` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm taking this search seriously. My dignity can wait outside. |
| `voice.search:03` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm listening for the hum. I prefer my bad decisions with a soundtrack. |
| `voice.search:04` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm offering the zipper a brief prayer and no bargaining rights. |
| `voice.search:06` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | I'm conducting research. The clipboard would only introduce bias. |
| `voice.search:10` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | Every drawer is a tiny referendum on my priorities. |
| `voice.search:11` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | Clipboard Researchers call it a sample. I call it a container with boundaries. |
| `voice.search:12` | `voice.search` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | A suspicious label is still more reliable than my shopping instinct. |
| `voice.shared-exit:08` | `voice.shared-exit` | narration pool | 12 | 2 | 2 | 1 | 2 | 7 | yes | The platform is part of the report. My location is not. |
| `voice.start-checking:01` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm checking my straps. I prefer my baggage attached. |
| `voice.start-checking:02` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm checking the footing. My socks deserve legal representation. |
| `voice.start-checking:05` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm reviewing my equipment's commitment to remaining equipment. |
| `voice.start-checking:06` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm treating this inspection as preventive embarrassment. |
| `voice.start-rummaging:01` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm rummaging for route clues, not another payday. Could be useful. |
| `voice.start-rummaging:02` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm inspecting empty fittings. Even my greed needs directions. |
| `voice.start-rummaging:03` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm approaching this empty shelf with professionally unreasonable expectations. |
| `voice.start-rummaging:04` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider a suspiciously philosophical label useful route intelligence. |
| `voice.start-rummaging:05` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm conducting a clipboard-free study of salvageable regret. |
| `voice.start-rummaging:06` | `voice.start-rummaging` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm calling this reconnaissance so my priorities look respectable. |
| `voice.start-surveying:01` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm surveying the exits. Optimism is not a route marker. |
| `voice.start-surveying:02` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm reading the signage. My confidence has filed an appeal. |
| `voice.start-surveying:03` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm evaluating this route as an exit strategy, not a lifestyle. |
| `voice.start-surveying:04` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I consider this floor plan a strongly worded suggestion. |
| `voice.start-surveying:05` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm checking the sightlines. My dignity prefers an unobstructed escape. |
| `voice.start-surveying:06` | `voice.start-surveying` | narration pool | 6 | 2 | 2 | 1 | 2 | 7 | yes | I'm taking field notes. The margins are mostly reservations. |
| `voice.travel:02` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I'm following the route. My instincts are strictly advisory. |
| `voice.travel:03` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I consider walking away a premium survival feature. |
| `voice.travel:04` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I'm budgeting my optimism for the return journey. |
| `voice.travel:05` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I'm traveling light, if emotional baggage doesn't count. |
| `voice.travel:06` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I'm treating every step as a small investment in dry socks. |
| `voice.travel:07` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | Tube Routes taught me that direct is an aspiration, not a measurement. |
| `voice.travel:11` | `voice.travel` | narration pool | 13 | 2 | 2 | 1 | 2 | 7 | yes | I trust the tube map exactly as far as I can fold it. |
| `AD-B-02` | `Departure` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | Leaving {location}, my boots had better keep up with my confidence. |
| `AD-G-02` | `Departure` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | Departure from {location} passes my imaginary boot-readiness test. |
| `AD-H-01` | `Departure` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | My feet know a collector can make an entrance by leaving {location}. |
| `AD-H-02` | `Departure` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | Leaving {location} gives my boots an opening scene worth remembering. |
| `AD2-B-08` | `AreaDiary` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | My backpack near {location} is lobbying for one more pocket. |
| `AD2-G-01` | `AreaDiary` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | My compass distrusts the folded map from {location}. |
| `AD2-G-07` | `AreaDiary` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | My backpack now hums at one unofficial frequency. |
| `AD2-H-04` | `AreaDiary` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | My backpack saves its best pocket for better company near {location}. |
| `AD2-H-08` | `AreaDiary` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | My pockets at {location} are eager but magnificently well behaved. |
| `AI-B-01` | `ActivityInterrupted` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | Departure will hear my opinion on interrupting {activity}. |
| `AI-B-02` | `ActivityInterrupted` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | Exit cut {activity} off before my enthusiasm reached the heroic part. |
| `AI-B-05` | `ActivityInterrupted` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | Departure cut {activity} short of the ending I expected. |
| `AI-C-05` | `ActivityInterrupted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | The exit interrupted {activity}; I wasn't done imagining the spoils. |
| `AI-G-06` | `ActivityInterrupted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | The exit rewrote the finale I had planned for {activity}. |
| `AI-G-07` | `ActivityInterrupted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | I was fully prepared to overthink {activity}; heading out had other plans. |
| `AI-H-02` | `ActivityInterrupted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Exit interrupted {activity} before I could count what it owed me. |
| `AI-H-06` | `ActivityInterrupted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Heading out cut my favorite scene short during {activity}. |
| `AR-B-02` | `Arrived` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | Arriving at {location} leaves my salvage instincts with unreasonable expectations. |
| `AR-G-04` | `Arrived` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My mental map rates arrival at {location} as promising. |
| `AR-H-02` | `Arrived` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | The path to {location} has inflated my expectations beyond the evidence. |
| `AS-B-04` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | My backpack is already arguing with these shelves. |
| `AS-B-08` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | During {activity}, my zipper enters with unnecessary confidence. |
| `AS-H-06` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | My spare pocket opens with unreasonable enthusiasm near {location}. |
| `AS-H-08` | `AreaActivityStarted` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | At {location}, I have started a task without starting a pile. |
| `DL-C-02` | `DeadlineExpired` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My imaginary timer at {location} has delivered an unhelpful final reading. |
| `DL-G-01` | `DeadlineExpired` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | The deadline arrived at {location} before my calculations did. |
| `DL-H-01` | `DeadlineExpired` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | The deadline's clock ran out before my desire for more at {location}. |
| `DN-B-04` | `Downed` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | At least my greed wasn't knocked out by {source}. |
| `DN-C-02` | `Downed` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | no | After {source}, my knees have very little to say about standing. |
| `DN-G-01` | `Downed` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | My plan for staying upright has met the ground at {location}. |
| `DN-H-01` | `Downed` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | That knockdown is not a collectible I wanted from {source}. |
| `EL-B-05` | `ExtractionDecision` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | The way out of {location} is less dramatic than my reasons for taking it. |
| `EL-C-08` | `ExtractionDecision` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The exit from {location} has temporarily outranked my interest in more loot. |
| `EL-G-01` | `ExtractionDecision` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The path from {location} is the first sensible line in my exit algorithm. |
| `ES-H-02` | `ExtractionDecision` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | The route home from {location} can wait; I'm not done counting this place. |
| `HE-H-04` | `HiddenPocketEmpty` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Even I can't make an empty hidden pocket produce a keepsake at {location}. |
| `HI-B-01` | `ConditionImpact` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | My loudest glare answers the blow from {condition}. |
| `HI-C-05` | `ConditionImpact` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | After that impact, {condition} owes my imaginary raincoat an explanation. |
| `HI-G-05` | `ConditionImpact` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | {condition} has failed my impact test. |
| `HI-H-08` | `ConditionImpact` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The hit from {condition} gives my patience a double shift. |
| `HS-G-03` | `HiddenPocketSalvaged` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | Left Boot survived in tiny storage; clearly, my taste in hiding places is excellent. |
| `HS-H-02` | `HiddenPocketSalvaged` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | I regard {item} as a magnificent advertisement for concealed storage. |
| `KO-B-01` | `KnockedOut` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | The knockout has given my glare a specific target: {source}. |
| `KO-G-02` | `KnockedOut` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | {source} put my latest calculations to sleep. |
| `PC-B-03` | `PersonalityChanged` | aside pool | 6 | 2 | 2 | 2 | 2 | 8 | no | White Bandage has done a surprisingly tidy job on my temper. |
| `PC-B-06` | `PersonalityChanged` | aside pool | 6 | 2 | 2 | 2 | 2 | 8 | no | Blue Bandage lifted my mood enough to justify spending it. |
| `PC-C-03` | `PersonalityChanged` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | no | White Bandage has done more for my mood than a pep talk. |
| `PC-C-06` | `PersonalityChanged` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | no | Blue Bandage improved my mood, which is the sensible use of a bandage. |
| `PC-G-03` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | no | White Bandage has improved both my mood and my opinion of adhesive. |
| `PC-G-12` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | no | Purple Bandage has convinced my mood that the design is working. |
| `PC-H-03` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | no | My mood approves of spending White Bandage; my collector's pride does not. |
| `PC-H-06` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | no | Blue Bandage made my mood better; spending it still feels extravagant. |
| `PC2-B-08` | `PersonalityChanged` | aside pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | My pockets at {location} have a different view of enough. |
| `PC2-H-01` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | My pockets greet the new priorities like returning relatives at {location}. |
| `PC2-H-07` | `PersonalityChanged` | aside pool | 5 | 2 | 2 | 2 | 2 | 8 | yes | My idea of enough moved; the backpack nodded. |
| `PF-B-07` | `PackingCompleted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | The final flourish belongs to me; I've finished arranging the bag at {location}. |
| `PF-G-02` | `PackingCompleted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | The stowing at {location} is over; my theory calls for a spare compartment. |
| `PS-G-04` | `PackingStarted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My first pass at arranging this backpack at {location} deserves an elaborate design. |
| `PS-H-07` | `PackingStarted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | Starting to organize a bag at {location} is my favorite kind of beginning. |
| `RC-B-02` | `RobotDefeatCargoResolved` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | The machine fell at {location}; the cargo outcome has my undivided greed. |
| `RC-C-03` | `RobotDefeatCargoResolved` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | My composure can handle the cargo verdict after that chassis fell. |
| `RC-G-03` | `RobotDefeatCargoResolved` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The salvage verdict on that fallen chassis gives my inner engineer plenty to overthink. |
| `RC-H-02` | `RobotDefeatCargoResolved` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The cargo decision after the machine fell at {location} wasn't the dramatic finale I imagined. |
| `RC-H-03` | `RobotDefeatCargoResolved` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The cargo decision is in, and I'm pondering the defeated chassis more than its verdict. |
| `RD-B-01` | `RobotDefeated` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | no | My confidence calls {robot}'s defeat excellent news. |
| `RD-C-02` | `RobotDefeated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | {robot} is defeated; my worrying is not. |
| `RD-G-01` | `RobotDefeated` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | After the defeat, I'm curious what {robot} is worth in parts. |
| `RD-H-03` | `RobotDefeated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | Passive-Aggressor Drone's defeated chassis looks disapproving of my acquisitive interest. |
| `RS-B-01` | `Resilience` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My stubbornness took the edge off {source}'s hit; I'll take that trade. |
| `RS-C-05` | `Resilience` | aside pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The impact from {source} met the shock absorber in my temperament. |
| `RS-H-01` | `Resilience` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | I'll cherish every bit of damage my resilience trimmed from {source}. |
| `RS-H-05` | `Resilience` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | My toughness charges {source} an outrageous entrance fee. |
| `RV-B-01` | `RecoveryStarted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | My lungs can argue with ambition over this recovery at {location}. |
| `RV-C-01` | `RecoveryStarted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Recovery gives my lungs priority over further ambitions at {location}. |
| `RV-G-02` | `RecoveryStarted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | During recovery at {location}, my lungs recommend low-power mode. |
| `RV-H-01` | `RecoveryStarted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My lungs can borrow some precious recovery time at {location}. |
| `RX-B-03` | `RobotEscaped` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | no | Passive-Aggressor Drone's chassis escaped my excellent inspection plan. |
| `RX-H-02` | `RobotEscaped` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | My formal objection follows {robot}'s housekeeping exit. |
| `SH-B-03` | `ShieldAbsorbed` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | My shield paid the cover charge for that entrance. |
| `SH-G-08` | `ShieldAbsorbed` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | That defensive expenditure at {location} has given my power budget a dramatic pause. |
| `SI-B-01` | `ItemAllocated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | {item} came with attitude; I respect that. |
| `SI-B-02` | `ItemAllocated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | {item} is mine now; I'll pretend I fought for it. |
| `SI-C-05` | `ItemAllocated` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | {item} is awarded to me; I'll check it twice before celebrating. |
| `SI-G-04` | `ItemAllocated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | I already have three incompatible theories about {item}. |
| `SI-G-05` | `ItemAllocated` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Receiving {item} has me wondering how it works inside. |
| `SN-C-02` | `SearchCompleted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The tool cage at {location} gave me nothing to fit into a pouch. |
| `SN-G-03` | `SearchCompleted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The Staycation locker supplied exactly zero for my mental search report. |
| `SN-H-04` | `SearchCompleted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | At {location}, the retail shelf left my counting skills embarrassingly unemployed. |
| `SX-B-02` | `OpportunityExhausted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The locker at {location} has filed its last chance to impress me. |
| `SX-B-03` | `OpportunityExhausted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | That humming crate's chance quit before I did. |
| `SX-G-03` | `OpportunityExhausted` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | no | The humming crate's chance is exhausted; my brilliant curiosity isn't. |
| `SX-H-02` | `OpportunityExhausted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The locker at {location} has nothing left for my collection. |
| `SX-H-03` | `OpportunityExhausted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | no | The humming crate's chance is filed under things I didn't get to keep. |
| `UD-C-02` | `UnmitigatedDamage` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | Nothing stood between me and that hit from {source}; noted. |
| `UD-H-02` | `UnmitigatedDamage` | aside pool | 1 | 2 | 2 | 2 | 2 | 8 | yes | {source} got that hit past my defenses without paying a toll. |
| `VOICE1-Departure-04` | `Departure` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | Desperanza is behind me. The Entry Tunnel can keep its opinions. |
| `VOICE1-KnockedOut-18` | `KnockedOut` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | I was Knocked out. The Backpack has preserved its version of events. |
| `VOICE1-PackingCompleted-08` | `PackingCompleted` | aside pool | 3 | 2 | 2 | 2 | 2 | 8 | yes | I finished packing. The Backpack has accepted its temporary promotion. |
| `VOICE1-PackingStarted-09` | `PackingStarted` | aside pool | 2 | 2 | 2 | 2 | 2 | 8 | yes | I started packing. The Backpack can object after the door closes. |
| `diary.handler-call-extract` | `Handler` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The Handler called Extraction. I start for the platform without another speech. |
| `diary.handler-depart` | `Handler` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The Handler confirmed departure. I board instead of polling the Backpack. |
| `diary.handler-economy-rejected` | `Handler` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The {0} nudge did not clear Signal checks. I kept the existing plan. |
| `diary.handler-pressure` | `Handler` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The Handler sent pressure. I inspect the Backpack and call that permission. |
| `diary.handler-ready-up` | `Handler` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The Handler sent Ready Up. I join the departure queue in Desperanza. |
| `hub.activities:05` | `hub.activities` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I took a recovery nap and dreamed about crates. I woke already reaching. |
| `hub.activities:06` | `hub.activities` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I gave my locker-room mirror a pep talk. The mirror remained unconvinced. |
| `hub.activities:09` | `hub.activities` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I practiced heroic sipping at the Water Ration Desk. No water changed hands. |
| `hub.activities:10` | `hub.activities` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Hatch Authority stamped WAITING on my form. Progress remains mostly ink. |
| `hub.economy-found-weapon` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I recovered {0} from the field. It is now owned equipment, not Stash salvage. |
| `hub.economy-shield-bought` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I bought the {0} ({1}) at Gear Weirdos for {2} cr. Balance: {3} cr. |
| `hub.economy-shield-emergency` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I bought the {0} for {1} cr as an emergency shield. Balance: {2} cr. |
| `hub.economy-shield-repaired` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I restored {1} Condition to the {0} for {2} cr. Gear Condition: {3}/100; balance: {4} cr. |
| `hub.economy-shield-unaffordable` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | A replacement {1} cost {0} cr more than I had. I deployed without a shield. |
| `hub.economy-shield-upgraded` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I upgraded to {0} ({1}) for {2} cr and left {3} behind. Balance: {4} cr. |
| `hub.economy-sold-out` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The {0} was gone at the counter. I left without buying it. |
| `hub.economy-substitute` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | The {0} was gone, so I bought {1} at {2}. The receipt calls that adaptation. |
| `hub.economy-weapon-liquidated` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I liquidated excess {0} ({1}/{2} Condition) at {3}% of {4} cr Value for {5} cr. Owned stock: {6}; balance: {7} cr. |
| `hub.errand-recover:04` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I took a minute on a ComfortCo cot. It failed politely. |
| `hub.errand-recover:06` | `hub.errand-recover` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I let the Water Ration Desk witness my recovery without commentary. |
| `hub.errand-rest-canteen:01` | `hub.errand-rest-canteen` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I settled into Last Call Canteen with synth-coffee and an opinion about crates. |
| `hub.errand-rest-outpost:01` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I watched the tube board at Hatch Outpost and pretended it was a plan. |
| `hub.errand-rest-outpost:03` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I parked at Hatch Outpost. Hatch Authority is practicing stamps nearby. |
| `hub.errand-rest-outpost:06` | `hub.errand-rest-outpost` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I finished resting at Hatch Outpost. The gate remains administratively ready. |
| `hub.shield-lost` | `hub` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I lost the equipped {0} when the raid ended. No replacement appeared. |
| `narrator.contest-a-hoarder-contests-the` | `narrator` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | I contested the salvage. The committed scoring rules chose the recipient: {0}. |
| `narrator.reports-event-at` | `narrator` | narration template | 1 | 2 | 2 | 2 | 2 | 8 | yes | At {2}, I, {0}, recorded {1}. The paperwork found this acceptable. |
| `settlement.extracted:01` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I brought the Backpack home. It now outranks most of my safety reports. |
| `settlement.extracted:02` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Extraction complete. The shuttle performed adequately after I fixed the arrival. |
| `settlement.extracted:03` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I made it to Desperanza. The haul can begin its paperwork. |
| `settlement.extracted:04` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | The Backpack survived Extraction. My dignity followed under separate transport. |
| `settlement.extracted:10` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Extraction worked. I have added leaving earlier to the list of future ideas. |
| `settlement.extracted:11` | `settlement.extracted` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Desperanza is counting the cargo. I am counting the doors behind me. |
| `settlement.knocked-out:02` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Medbay returned me. The Backpack and I are discussing accountability. |
| `settlement.knocked-out:04` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Knocked out again; Desperanza has added me to a loyalty program. |
| `settlement.knocked-out:11` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I survived the knockout. The Backpack declined to attend recovery. |
| `settlement.knocked-out:12` | `settlement.knocked-out` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Back in Desperanza, I have promoted caution from concept to possibility. |
| `survival.knocked-out:04` | `survival.knocked-out` | narration pool | 8 | 2 | 2 | 2 | 2 | 8 | yes | Held a brief eulogy for the backpack. Attendance: me, regret, and one recovered button. |
| `voice.admission:01` | `voice.admission` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I am leaving Desperanza. The paperwork can follow at a safe distance. |
| `voice.admission:03` | `voice.admission` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I join the departure line with one Backpack and several reservations. |
| `voice.admission:05` | `voice.admission` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I step toward the Entry Tunnel. My boots understand the schedule. |
| `voice.admission:06` | `voice.admission` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I am admitted to the next raid. Desperanza releases me on conditions. |
| `voice.allocation:08` | `voice.allocation` | narration pool | 14 | 2 | 2 | 2 | 2 | 8 | yes | The Pawn Desk values this highly, which is how I know the price is emotional. |
| `voice.brawler:04` | `voice.brawler` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | My tactical reserve consists of forward momentum and one bandage. |
| `voice.brawler:06` | `voice.brawler` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I am keeping my shield charged and my argument louder. |
| `voice.diary-checking:02` | `voice.diary-checking` | narration pool | 8 | 2 | 2 | 2 | 2 | 8 | yes | I consider stitching more reliable than promises. |
| `voice.diary-general:12` | `voice.diary-general` | narration pool | 17 | 2 | 2 | 2 | 2 | 8 | yes | Desperanza calls this a home interval. My backpack calls it unpaid leave. |
| `voice.exit-decision:01` | `voice.exit-decision` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I consider Extraction. The Backpack is preparing its argument. |
| `voice.exit-decision:03` | `voice.exit-decision` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I weigh leaving against the next crate. The scale is unlicensed. |
| `voice.exit:01` | `voice.exit` | narration pool | 13 | 2 | 2 | 2 | 2 | 8 | yes | I am ready for Desperanza. My dignity can take the next shuttle. |
| `voice.exit:03` | `voice.exit` | narration pool | 13 | 2 | 2 | 2 | 2 | 8 | yes | I am making small talk with the Extraction clock. Strictly professional. |
| `voice.exit:10` | `voice.exit` | narration pool | 13 | 2 | 2 | 2 | 2 | 8 | yes | My Extraction plan is written on a receipt. The return policy is missing. |
| `voice.exit:12` | `voice.exit` | narration pool | 13 | 2 | 2 | 2 | 2 | 8 | yes | Hatch Authority calls it departure. My knees call it negotiation. |
| `voice.general:12` | `voice.general` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | The Pawn Desk can appraise anything except my confidence. |
| `voice.handler-call-extract:01` | `voice.handler-call-extract` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The Handler called Extraction. I start leaving before the Backpack forms a committee. |
| `voice.handler-call-extract:04` | `voice.handler-call-extract` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | Call Extract arrived. I look for the platform instead of another crate. |
| `voice.handler-calm:03` | `voice.handler-calm` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | Calm arrived by Signal. My backpack objected before I could. |
| `voice.handler-depart:02` | `voice.handler-depart` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The Handler says go. I put both feet in the Extraction shuttle. |
| `voice.handler-depart:04` | `voice.handler-depart` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | I am leaving with the backpack and without another opinion poll. |
| `voice.handler-pressure:01` | `voice.handler-pressure` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The Handler says push. My backpack has already volunteered. |
| `voice.handler-pressure:03` | `voice.handler-pressure` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | The Handler reminded me there is Backpack space. I heard a challenge. |
| `voice.handler-ready-up:01` | `voice.handler-ready-up` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | Ready Up reached me. I join the departure queue and let Desperanza keep stamping. |
| `voice.handler-save:03` | `voice.handler-save` | narration pool | 4 | 2 | 2 | 2 | 2 | 8 | yes | I will keep a stronger reserve. The backpack has requested an appeal. |
| `voice.returned-home:01` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I am back in Desperanza. The Stash can begin its paperwork. |
| `voice.returned-home:03` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | Desperanza has me again. The Backpack has reached a conclusion. |
| `voice.returned-home:08` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I reached home. The Backpack and I will compare statements later. |
| `voice.returned-home:10` | `voice.returned-home` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I have crossed back under Desperanza. The cargo has come with me. |
| `voice.robot-aftermath:01` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | The A.R.C. unit is no longer part of my immediate argument. |
| `voice.robot-aftermath:02` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I survived the chassis meeting. Minutes will be distributed later. |
| `voice.robot-aftermath:06` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | That A.R.C. unit has exited my priority queue. |
| `voice.robot-aftermath:08` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | The chassis outcome is final. My tools have no further comment. |
| `voice.robot-aftermath:10` | `voice.robot-aftermath` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I file the robot aftermath under resolved, mostly. |
| `voice.robot:01` | `voice.robot` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I am not arguing with a chassis. I am lodging a very loud complaint. |
| `voice.robot:12` | `voice.robot` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | The A.R.C. unit denied my complaint by moving faster. |
| `voice.search:05` | `voice.search` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I consider this locker a patience seminar with hinges. |
| `voice.search:09` | `voice.search` | narration pool | 12 | 2 | 2 | 2 | 2 | 8 | yes | I search this locker with the confidence of an expired warranty. |
| `voice.start-checking:03` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I'm arguing with my backpack zipper like it has legal standing. |
| `voice.start-checking:04` | `voice.start-checking` | narration pool | 6 | 2 | 2 | 2 | 2 | 8 | yes | I'm inspecting the buckles. Trust is good; industrial stitching is better. |
| `voice.travel:01` | `voice.travel` | narration pool | 13 | 2 | 2 | 2 | 2 | 8 | yes | I'm calling this cardio. Desperanza can dispute the invoice. |

</details>
