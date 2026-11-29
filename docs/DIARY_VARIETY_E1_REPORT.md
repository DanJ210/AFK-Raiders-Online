# DIARY VARIETY E1 report (2026-11-29)

Status: **local verification complete; stopped for designer review**. The 152 approved priority lines are loaded in the separate versioned aside catalog. The production flag remains `false`, the opportunity mapping remains empty, and no commit or push was made.

## Scope and frozen contracts

- Gameplay, simulation, timing and Raider decisions: unchanged.
- Items, rewards, Signal, balance values and outcomes: unchanged.
- Rules versions and compatibility fingerprints: unchanged.
- Journal, snapshot, thread and event contracts: unchanged.
- The D3 private-event and approved-status rulings remain enforced. Shared events continue to use the existing shared aside. Dependency-blocked approved lines remain in the catalog but cannot be selected.

## Files changed

- `docs/DIARY_PILOT_LINES.md`: 152 approvals, 38 exact rewrites and SI conflict dispositions.
- `docs/DIARY_SELECTION_DESIGN.md`: E1 SI dispositions and selection-readiness contract.
- `docs/IMPLEMENTATION_PROGRESS.md`: E1 active/checkpoint state.
- `docs/DIARY_VARIETY_E1_REPORT.md`: this verification report.
- `server/AFKRaiders.Server/Content/aside-pool-catalog.json`: 152 approved production lines.
- `server/AFKRaiders.Server/Content/AsidePoolContent.cs`: bundled production reader and selection-readiness metadata.
- `server/AFKRaiders.Server/Content/DiaryAsideSelector.cs`: readiness filtering before recency.
- `server/AFKRaiders.Server/Program.cs`: load the separate catalog while the flag remains off.
- `tests/AFKRaiders.Server.Tests/AsidePoolContentTests.cs`, `DiaryAsideSelectorTests.cs`, `DiaryVarietyTests.cs`: loaded-but-disabled compatibility coverage.
- `tools/DiaryVarietyReadOnlyAnalysis/Program.cs`, `D3SelectionMeasurement.cs`: production on/off measurement mode and line-ID metrics.

## Review record and checks

The pilot contains 624 candidate rows: 152 `approved`, with `Human review 2026-11-29`, and 472 still blank. The 38 rewritten rows match the supplied wording. `EL-B-03` remains on both protected lists with the new wording. `SX-C-01` uses `{location}` and the opportunity mapping stays empty.

| Check | Result |
|---|---|
| Slot declarations and D2 slot forms | Pass: all 152 have exact declared/used slots and accepted forms. |
| A.R.C. spelling | Pass: no raw whole-word `ARC` in approved lines. |
| Generic-by-design caps | Pass: 2/2, 1/2, 1/2, 1/2, 2/2, 1/2, 1/2, 2/2, 1/2 by protected set. |
| Trait office/record cap | **Fail (needs approval):** B 17/156 (10.90%), C 19/156 (12.18%), G 18/156 (11.54%), H 18/156 (11.54%). C exceeds 12%. |
| `My` opener cap | **Fail (needs approval):** B 19/156 (12.18%), C 13, G 18, H 18. B exceeds 12%. |
| `I` opener cap | Pass: B 6, C 14, G 10, H 13 of 156. |
| Repeated three-word openings | **Fail (needs approval):** `at slot the` occurs four times: `EL-C-04`, `SN-H-04`, `DL-G-01`, `DL-G-02`. |
| Shape/slot placement | **Fail (needs approval):** 12 J-shape lines now place the slot before the midpoint: `RS-B-01`, `EL-C-04`, `SI-B-01`, `SI-B-02`, `SN-H-04`, `SX-C-01`, `PS-B-04`, `PS-C-04`, `PS-H-07`, `RD-B-01`, `RD-C-01`, `DL-G-01`. |
| Embedded C5 protected-line screen | **Fail expected after human override:** `EL-B-03` differs from the pre-E1 protected text, and the lexical screen reports the one repeated-opening group. |
| Embedded final lexical screen | **Fail (needs checker update):** it stops at `AI-B-01` because `{activity}` is absent from its grounded-anchor dictionary. |
| Markdown links | Pass for the changed-document links; any pre-existing unrelated link diagnostics are not introduced by E1. |
| `git diff --check` | Pass. |

Slot grammar forms in the approved set:

| Form | Approved usage | Result |
|---|---|---|
| `exact` | 90 slots across location, item, source, condition and robot | All declarations match text; grammar reviewed with shape checks below. |
| `lowercase-gerund` | 8 activity slots | All declarations match text; the committed form remains lowercase gerund. |
| `lowercase-noun-phrase-with-article` | 0 (the rewrite removed `SX-C-01`'s `{opportunity}`) | Parser form remains valid; the opportunity mapping stays empty. |
| `direction` | 0 approved direction tokens | No value was guessed. |

### Fixes requiring designer approval

1. Approve a wording adjustment in one Cautious office/record line (to reduce 19/156 to at most 18) or approve the 12.18% exception.
2. Approve a wording adjustment in one Brawler `My`-opening line (to reduce 19/156 to at most 18) or approve the 12.18% exception.
3. Approve a wording exception in one of the three new `At {location}, the` lines, or approve a repeated-opening exception; the exact wording otherwise cannot meet the existing three-word ceiling.
4. Approve metadata/wording exceptions for the 12 J-shape failures, or approve rewrites that move the slot later. No such rewrite was made.
5. Approve updating the historical protected/checker baselines for the designer-authorized `EL-B-03` rewrite and adding `{activity}` to the final grounded-slot dictionary. These are checker changes, not line fixes.

## SI wording conflicts

| ID | E1 disposition |
|---|---|
| SI-B-02 | replaced |
| SI-B-04 | still pending |
| SI-B-05 | still pending |
| SI-C-05 | replaced |
| SI-C-06 | still pending |
| SI-G-02 | still pending |
| SI-G-08 | still pending |
| SI-H-02 | still pending |
| SI-H-04 | still pending |
| SI-H-05 | replaced |

The E1 rewrites for `SI-B-01` and `SI-G-05` did not overlap that ten-item proposal. They are loaded with their supplied wording, but remain ineligible because their slot/item gate is not yet selection-ready.

## Dependency-blocked approved lines

These 135 approved lines stay ineligible. `S`/`G`/`U` dependencies and exact item/robot gates are not guessed. Opportunity names remain empty.

| ID | Missing dependency |
|---|---|
| AD-B-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-C-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-G-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-H-01 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-H-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AI-B-01 | unbuilt `{activity}` slot/substitution |
| AI-B-02 | unbuilt `{activity}` slot/substitution |
| AI-B-05 | unbuilt `{activity}` slot/substitution |
| AI-C-05 | unbuilt `{activity}` slot/substitution |
| AI-G-06 | unbuilt `{activity}` slot/substitution |
| AI-G-07 | unbuilt `{activity}` slot/substitution |
| AI-H-02 | unbuilt `{activity}` slot/substitution |
| AI-H-06 | unbuilt `{activity}` slot/substitution |
| AR-B-02 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| AR-C-07 | unbuilt `{location}` slot/substitution |
| AR-G-04 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| AR-H-02 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| DL-C-02 | unbuilt `{location}` slot/substitution |
| DL-G-01 | unbuilt `{location}` slot/substitution |
| DL-H-01 | unbuilt `{location}` slot/substitution |
| DN-B-04 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| DN-C-02 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| DN-G-01 | unbuilt `{location}` slot/substitution |
| DN-H-01 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| EL-B-03 | unbuilt heading outcome gate |
| EL-B-05 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-C-03 | unbuilt heading outcome gate |
| EL-C-04 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-C-08 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-G-01 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-G-03 | unbuilt heading outcome gate |
| EL-G-06 | unbuilt heading outcome gate |
| EL-H-04 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| ES-B-01 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| ES-C-03 | unbuilt staying outcome gate |
| ES-G-03 | unbuilt staying outcome gate |
| ES-H-02 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| ES-H-07 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| HE-B-01 | unbuilt `{location}` slot/substitution |
| HE-G-01 | unbuilt `{location}` slot/substitution |
| HE-H-04 | unbuilt `{location}` slot/substitution |
| HI-B-01 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-C-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-G-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-H-08 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HS-B-02 | unbuilt `{item}` slot/substitution |
| HS-B-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Single Sock` is not selection-ready |
| HS-C-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Single Sock` is not selection-ready |
| HS-G-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Left Boot` is not selection-ready |
| HS-H-02 | unbuilt `{item}` slot/substitution |
| HS-H-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Vintage Comic Book` is not selection-ready |
| HW-B-01 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-B-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-C-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-C-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-G-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-G-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-H-08 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| KO-B-01 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| KO-C-04 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| KO-G-02 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| PC-B-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-B-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PC-C-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-C-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PC-G-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-G-09 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Panic Paddles` is not selection-ready |
| PC-G-12 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Purple Bandage` is not selection-ready |
| PC-H-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-H-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PF-B-07 | unbuilt `{location}` slot/substitution |
| PF-G-02 | unbuilt `{location}` slot/substitution |
| PF-H-02 | unbuilt `{location}` slot/substitution |
| PS-B-04 | unbuilt `{location}` slot/substitution |
| PS-C-04 | unbuilt `{location}` slot/substitution |
| PS-G-04 | unbuilt `{location}` slot/substitution |
| PS-H-07 | unbuilt `{location}` slot/substitution |
| RC-B-02 | unbuilt `{location}` slot/substitution; unbuilt private event/path and Service Depot gate |
| RC-C-03 | unbuilt private event/path and Service Depot gate |
| RC-G-03 | unbuilt private event/path and Service Depot gate |
| RC-H-02 | unbuilt `{location}` slot/substitution; unbuilt private event/path and Service Depot gate |
| RC-H-03 | unbuilt private event/path and Service Depot gate |
| RD-B-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Anxietick` is not selection-ready |
| RD-B-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-C-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-C-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Anxietick` is not selection-ready |
| RD-G-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-H-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-H-03 | unbuilt exact robot-name defeat gate; exact robot-name gate `Passive-Aggressor Drone` is not selection-ready |
| RS-B-01 | unbuilt `{source}` slot/substitution |
| RS-C-05 | unbuilt `{source}` slot/substitution |
| RS-C-07 | unbuilt `{source}` slot/substitution |
| RS-G-01 | unbuilt `{source}` slot/substitution |
| RS-H-01 | unbuilt `{source}` slot/substitution |
| RS-H-05 | unbuilt `{source}` slot/substitution |
| RV-B-01 | unbuilt `{location}` slot/substitution |
| RV-C-01 | unbuilt `{location}` slot/substitution |
| RV-G-02 | unbuilt `{location}` slot/substitution |
| RV-H-01 | unbuilt `{location}` slot/substitution |
| RV-H-02 | unbuilt `{location}` slot/substitution |
| RX-B-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RX-B-03 | unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Passive-Aggressor Drone` is not selection-ready |
| RX-C-04 | unbuilt `{location}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate |
| RX-G-03 | unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Anxietick` is not selection-ready |
| RX-H-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| SH-B-03 | unbuilt positive shield-charge-loss gate |
| SH-B-06 | unbuilt positive shield-charge-loss gate |
| SH-C-03 | unbuilt positive shield-charge-loss gate |
| SH-C-06 | unbuilt positive shield-charge-loss gate |
| SH-G-02 | unbuilt `{location}` slot/substitution; unbuilt positive shield-charge-loss gate |
| SH-G-03 | unbuilt positive shield-charge-loss gate |
| SH-G-08 | unbuilt `{location}` slot/substitution; unbuilt positive shield-charge-loss gate |
| SH-H-03 | unbuilt positive shield-charge-loss gate |
| SH-H-06 | unbuilt positive shield-charge-loss gate |
| SI-B-01 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate |
| SI-B-02 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Single Sock` is not selection-ready |
| SI-C-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Left Boot` is not selection-ready |
| SI-G-04 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate |
| SI-G-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Broken Servo` is not selection-ready |
| SI-H-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Rusted Spork` is not selection-ready |
| SN-B-03 | unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-C-02 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-G-03 | unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-G-04 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-H-04 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SX-B-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-B-03 | unbuilt exact opportunity/location gate |
| SX-C-01 | unbuilt `{location}` slot/substitution |
| SX-C-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-G-03 | unbuilt exact opportunity/location gate |
| SX-H-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-H-03 | unbuilt exact opportunity/location gate |
| UD-B-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |
| UD-C-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |
| UD-H-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |

## Local 24-hour measurement (three seeds, four traits)

Command: `dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --e1-selection`.

| Trait | Mode | Top six share | Repeat previous 20 | Repeat previous 50 | New pool | Fallback | Distinct new |
|---|---|---:|---:|---:|---:|---:|---:|
| Cautious | off | 13.71% | 260 (1.24%) | 4215 (20.09%) | 0 | 20985 | 0 |
| Cautious | on | 12.10% | 226 (1.08%) | 3458 (16.48%) | 1095 | 19890 | 7 |
| Hoarder | off | 23.28% | 2191 (10.41%) | 5900 (28.03%) | 0 | 21046 | 0 |
| Hoarder | on | 20.03% | 938 (4.46%) | 5865 (27.87%) | 1223 | 19823 | 4 |
| Brawler | off | 27.01% | 2635 (12.55%) | 5886 (28.04%) | 0 | 20989 | 0 |
| Brawler | on | 24.72% | 2198 (10.47%) | 5734 (27.32%) | 481 | 20508 | 1 |
| Gadgeteer | off | 26.87% | 2570 (12.40%) | 5789 (27.94%) | 0 | 20722 | 0 |
| Gadgeteer | on | 24.51% | 2355 (11.36%) | 6657 (32.13%) | 1689 | 19033 | 4 |

With the flag on, the cohort used 4,488 new-pool asides and fell back 79,254 times. Sixteen of the 17 selection-ready approved lines fired.

### New-pool use and fallback by event kind

| Event kind | Off fallback / total | On new | On fallback | Distinct new lines |
|---|---:|---:|---:|---:|
| ActivityInterrupted | 620 / 620 | 155 | 465 | 1 |
| AreaActivityCompleted | 7394 / 7394 | 0 | 7394 | 0 |
| AreaActivityStarted | 7933 / 7933 | 0 | 7933 | 0 |
| AreaDiary | 21456 / 21456 | 0 | 21456 | 0 |
| Arrived | 3101 / 3101 | 774 | 2327 | 1 |
| ConditionImpact | 1121 / 1121 | 281 | 840 | 1 |
| ConsumableUsed | 1208 / 1208 | 0 | 1208 | 0 |
| Downed | 61 / 61 | 19 | 42 | 1 |
| DutyAdmission | 673 / 673 | 0 | 673 | 0 |
| EncounterResolved | 580 / 580 | 0 | 580 | 0 |
| Extracted | 605 / 605 | 0 | 605 | 0 |
| ExtractionDecision | 1898 / 1898 | 0 | 1898 | 0 |
| ExtractionStarted | 629 / 629 | 0 | 629 | 0 |
| ExtractionVehicleArrived | 612 / 612 | 0 | 612 | 0 |
| HazardWarning | 1065 / 1065 | 0 | 1065 | 0 |
| HiddenPocketEmpty | 61 / 61 | 19 | 42 | 1 |
| ItemAllocated | 3372 / 3372 | 0 | 3372 | 0 |
| KnockedOut | 61 / 61 | 11 | 50 | 1 |
| PackingCompleted | 1686 / 1686 | 844 | 842 | 2 |
| PackingStarted | 1686 / 1686 | 425 | 1261 | 1 |
| PersonalityChanged | 13730 / 13730 | 0 | 13730 | 0 |
| Resilience | 1917 / 1917 | 1917 | 0 | 5 |
| RobotCombatStarted | 622 / 622 | 0 | 622 | 0 |
| RobotDefeatCargoResolved | 434 / 434 | 0 | 434 | 0 |
| RobotDefeated | 434 / 434 | 0 | 434 | 0 |
| RobotEscaped | 188 / 188 | 0 | 188 | 0 |
| RobotParticipantJoined | 622 / 622 | 0 | 622 | 0 |
| RobotRound | 1261 / 1261 | 0 | 1261 | 0 |
| Search | 1253 / 1253 | 0 | 1253 | 0 |
| SearchCompleted | 672 / 672 | 0 | 672 | 0 |
| SharedExtractionCalled | 629 / 629 | 0 | 629 | 0 |
| ShieldAbsorbed | 2296 / 2296 | 0 | 2296 | 0 |
| Travel | 3103 / 3103 | 0 | 3103 | 0 |
| UnmitigatedDamage | 86 / 86 | 43 | 43 | 2 |
| WorldCondition | 673 / 673 | 0 | 673 | 0 |

## Approved IDs that never fired

| ID | Reason |
|---|---|
| AD-B-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-C-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-G-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-H-01 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AD-H-02 | unbuilt `{location}` slot/substitution; unbuilt Departure/Entry Tunnel location gate |
| AI-B-01 | unbuilt `{activity}` slot/substitution |
| AI-B-02 | unbuilt `{activity}` slot/substitution |
| AI-B-05 | unbuilt `{activity}` slot/substitution |
| AI-C-05 | unbuilt `{activity}` slot/substitution |
| AI-G-06 | unbuilt `{activity}` slot/substitution |
| AI-G-07 | unbuilt `{activity}` slot/substitution |
| AI-H-02 | unbuilt `{activity}` slot/substitution |
| AI-H-06 | unbuilt `{activity}` slot/substitution |
| AR-B-02 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| AR-C-07 | unbuilt `{location}` slot/substitution |
| AR-G-04 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| AR-H-02 | unbuilt `{location}` slot/substitution; unbuilt exact committed arrival-location gate |
| DL-B-03 | rare event: no `DeadlineExpired` event occurred in the 24-hour cohort |
| DL-C-02 | unbuilt `{location}` slot/substitution |
| DL-G-01 | unbuilt `{location}` slot/substitution |
| DL-H-01 | unbuilt `{location}` slot/substitution |
| DN-B-04 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| DN-C-02 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| DN-G-01 | unbuilt `{location}` slot/substitution |
| DN-H-01 | unbuilt `{source}` slot/substitution; unbuilt committed source extraction |
| EL-B-03 | unbuilt heading outcome gate |
| EL-B-05 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-C-03 | unbuilt heading outcome gate |
| EL-C-04 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-C-08 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-G-01 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| EL-G-03 | unbuilt heading outcome gate |
| EL-G-06 | unbuilt heading outcome gate |
| EL-H-04 | unbuilt `{location}` slot/substitution; unbuilt heading outcome gate |
| ES-B-01 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| ES-C-03 | unbuilt staying outcome gate |
| ES-G-03 | unbuilt staying outcome gate |
| ES-H-02 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| ES-H-07 | unbuilt `{location}` slot/substitution; unbuilt staying outcome gate |
| HE-B-01 | unbuilt `{location}` slot/substitution |
| HE-G-01 | unbuilt `{location}` slot/substitution |
| HE-H-04 | unbuilt `{location}` slot/substitution |
| HI-B-01 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-C-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-G-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HI-H-08 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-impact gate |
| HS-B-02 | unbuilt `{item}` slot/substitution |
| HS-B-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Single Sock` is not selection-ready |
| HS-C-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Single Sock` is not selection-ready |
| HS-G-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Left Boot` is not selection-ready |
| HS-H-02 | unbuilt `{item}` slot/substitution |
| HS-H-03 | unbuilt preserved-item event and exact-name gate; exact item-name gate `Vintage Comic Book` is not selection-ready |
| HW-B-01 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-B-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-C-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-C-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-G-02 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-G-05 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| HW-H-08 | unbuilt `{condition}` slot/substitution; unbuilt exact condition-warning gate |
| KO-B-01 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| KO-C-04 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| KO-G-02 | unbuilt `{source}` slot/substitution; unbuilt committed knockout source extraction |
| PC-B-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-B-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PC-C-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-C-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PC-G-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-G-09 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Panic Paddles` is not selection-ready |
| PC-G-12 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Purple Bandage` is not selection-ready |
| PC-H-03 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `White Bandage` is not selection-ready |
| PC-H-06 | unbuilt exact Reason plus Mood/Greed direction gate; exact item-name gate `Blue Bandage` is not selection-ready |
| PF-B-07 | unbuilt `{location}` slot/substitution |
| PF-G-02 | unbuilt `{location}` slot/substitution |
| PF-H-02 | unbuilt `{location}` slot/substitution |
| PS-B-04 | unbuilt `{location}` slot/substitution |
| PS-C-04 | unbuilt `{location}` slot/substitution |
| PS-G-04 | unbuilt `{location}` slot/substitution |
| PS-H-07 | unbuilt `{location}` slot/substitution |
| RC-B-02 | unbuilt `{location}` slot/substitution; unbuilt private event/path and Service Depot gate |
| RC-C-03 | unbuilt private event/path and Service Depot gate |
| RC-G-03 | unbuilt private event/path and Service Depot gate |
| RC-H-02 | unbuilt `{location}` slot/substitution; unbuilt private event/path and Service Depot gate |
| RC-H-03 | unbuilt private event/path and Service Depot gate |
| RD-B-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Anxietick` is not selection-ready |
| RD-B-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-C-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-C-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Anxietick` is not selection-ready |
| RD-G-01 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-H-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot-name defeat gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RD-H-03 | unbuilt exact robot-name defeat gate; exact robot-name gate `Passive-Aggressor Drone` is not selection-ready |
| RS-B-01 | unbuilt `{source}` slot/substitution |
| RS-C-05 | unbuilt `{source}` slot/substitution |
| RS-C-07 | unbuilt `{source}` slot/substitution |
| RS-G-01 | unbuilt `{source}` slot/substitution |
| RS-H-01 | unbuilt `{source}` slot/substitution |
| RS-H-05 | unbuilt `{source}` slot/substitution |
| RV-B-01 | unbuilt `{location}` slot/substitution |
| RV-C-01 | unbuilt `{location}` slot/substitution |
| RV-G-02 | unbuilt `{location}` slot/substitution |
| RV-H-01 | unbuilt `{location}` slot/substitution |
| RV-H-02 | unbuilt `{location}` slot/substitution |
| RX-B-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| RX-B-03 | unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Passive-Aggressor Drone` is not selection-ready |
| RX-C-04 | unbuilt `{location}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate |
| RX-G-03 | unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Anxietick` is not selection-ready |
| RX-H-02 | unbuilt `{robot}` slot/substitution; unbuilt exact robot name plus escape-after-rounds gate; exact robot-name gate `Roomba Prime` is not selection-ready |
| SH-B-03 | unbuilt positive shield-charge-loss gate |
| SH-B-06 | unbuilt positive shield-charge-loss gate |
| SH-C-03 | unbuilt positive shield-charge-loss gate |
| SH-C-06 | unbuilt positive shield-charge-loss gate |
| SH-G-02 | unbuilt `{location}` slot/substitution; unbuilt positive shield-charge-loss gate |
| SH-G-03 | unbuilt positive shield-charge-loss gate |
| SH-G-08 | unbuilt `{location}` slot/substitution; unbuilt positive shield-charge-loss gate |
| SH-H-03 | unbuilt positive shield-charge-loss gate |
| SH-H-06 | unbuilt positive shield-charge-loss gate |
| SI-B-01 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate |
| SI-B-02 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Single Sock` is not selection-ready |
| SI-C-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Left Boot` is not selection-ready |
| SI-G-04 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate |
| SI-G-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Broken Servo` is not selection-ready |
| SI-H-05 | unbuilt `{item}` slot/substitution; unbuilt private ItemAllocated item/recipient gate; exact item-name gate `Rusted Spork` is not selection-ready |
| SN-B-03 | unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-C-02 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-G-03 | unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-G-04 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SN-H-04 | unbuilt `{location}` slot/substitution; unbuilt empty-search outcome and exact completion-prefix gate; unverified empty-search outcome and completion prefix |
| SX-B-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-B-03 | unbuilt exact opportunity/location gate |
| SX-C-01 | unbuilt `{location}` slot/substitution |
| SX-C-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-G-03 | unbuilt exact opportunity/location gate |
| SX-H-02 | unbuilt `{location}` slot/substitution; unbuilt exact opportunity/location gate |
| SX-H-03 | unbuilt exact opportunity/location gate |
| UD-B-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |
| UD-C-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |
| UD-H-02 | unbuilt `{source}` slot/substitution; unbuilt committed damage source extraction |

No approved ID was classified as shared-only: all 33 ineligible shared-capable rows retain the D3 private-event rule, while shared instances fall back to the existing shared aside.

## Gameplay identity

| Trait | Reward off/on | KOs off/on | Extractions off/on | Canonical projection | Event logs |
|---|---:|---:|---:|---|---|
| Cautious | 17285 / 17285 | 19 / 19 | 148 / 148 | identical | identical |
| Hoarder | 18564 / 18564 | 11 / 11 | 154 / 154 | identical | identical |
| Brawler | 17777 / 17777 | 15 / 15 | 151 / 151 | identical | identical |
| Gadgeteer | 20940 / 20940 | 16 / 16 | 152 / 152 | identical | identical |

The fixed-seed 12-pair comparison matched after removing presentation-only fields, and reward values, KOs and extraction counts were identical. The D3 fixture-only run also completed unchanged. Focused diary/compatibility tests passed 77/77 with the loaded production catalog and the flag off; the full server suite passed 594/594. Web tests passed 28/28 and the Vue/TypeScript/Vite production build passed.

## Stop state

No production selection was enabled. No gameplay, rule/version/fingerprint or journal/snapshot/thread contract changed. The worktree is uncommitted and unpushed; review is required before resolving the listed check failures or enabling selection.
