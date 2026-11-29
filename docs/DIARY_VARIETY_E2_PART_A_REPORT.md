# DIARY VARIETY E2 Part A report (2026-11-29)

Status: **Part A complete; stopped before Part B for designer review**. `DiaryVariety:NewPoolEnabled` remains `false`; no commit or push was made.

## Part A metadata rulings

- Recorded the approved Cautious office/record exception at 19/156 (12.18%) and the Brawler `My`-opener exception at 19/156. No wording changed.
- Replaced `DL-G-01` exactly with `The deadline arrived at {location} before my calculations did.` and kept it approved.
- Changed the 12 J-shape slot-position failures to M without changing their wording: `RS-B-01`, `EL-C-04`, `SI-B-01`, `SI-B-02`, `SN-H-04`, `SX-C-01`, `PS-B-04`, `PS-C-04`, `PS-H-07`, `RD-B-01`, `RD-C-01`, `DL-G-01`. All 100 candidate sets still contain J, M and O shapes; no set lost a shape.
- Updated the protected baseline to the E1-approved `EL-B-03` wording and added `{activity}` to the final grounded-slot dictionary.
- Removed stale exact item-name gates from `SI-B-02`, `SI-C-05`, `SI-G-05` and `SI-H-05`. They remain private `ItemAllocated` lines with a required `{item}` slot and are now selection-ready. The other approved gate values still match their approved wording; no further mismatch was found.

The production pool now contains 152 approved lines: 21 selection-ready and 131 dependency-blocked. The D3 fixture remains separate.

## Sparse-pool blend rule

E2 Part A uses the named setting `DiaryVariety:NewPoolLegacyWeight`, with `K=8`. For a private event kind/trait with `L` eligible new lines, the existing LRU governor chooses among `L` new-line channels plus `K` legacy channels. The intended steady-state new-pool share is `L / (L + K)`. A legacy channel then selects from the full existing pool with the same `NarrationSelectionMemory`; no gameplay RNG or second repetition governor is added. The path is skipped completely when the production flag is false.

With one new line, the expected new share is about 11.11%; with two it is 20.00%. Resilience therefore no longer receives 100% replacement from a one- or two-line sparse pool.

## 24-hour on/off measurement

| Trait | Mode | Top six share | Repeat previous 20 | Repeat previous 50 | New pool | Fallback | Distinct new |
|---|---|---:|---:|---:|---:|---:|---:|
| Cautious | off | 13.71% | 260 (1.24%) | 4215 (20.09%) | 0 | 20985 | 0 |
| Cautious | on | 13.45% | 233 (1.11%) | 4023 (19.17%) | 254 | 20731 | 7 |
| Hoarder | off | 23.28% | 2191 (10.41%) | 5900 (28.03%) | 0 | 21046 | 0 |
| Hoarder | on | 22.91% | 2019 (9.59%) | 5810 (27.61%) | 233 | 20813 | 5 |
| Brawler | off | 27.01% | 2635 (12.55%) | 5886 (28.04%) | 0 | 20989 | 0 |
| Brawler | on | 26.76% | 2572 (12.25%) | 5832 (27.79%) | 147 | 20842 | 2 |
| Gadgeteer | off | 26.87% | 2570 (12.40%) | 5789 (27.94%) | 0 | 20722 | 0 |
| Gadgeteer | on | 26.61% | 2502 (12.07%) | 5733 (27.67%) | 281 | 20441 | 5 |

No trait regressed: none. The flag-on cohort used 915 new-pool asides, fell back 82,827 times, and fired 19 of 21 selection-ready IDs. `DL-B-03` saw no deadline-expiry event; `UD-C-03` was eligible for UnmitigatedDamage but the weighted channel did not select it in this cohort.

### New-pool use, fallback and distinct lines by event kind

| Event kind | Total | On new | On fallback | Distinct new lines |
|---|---:|---:|---:|---:|
| ActivityInterrupted | 620 | 17 | 603 | 1 |
| AreaActivityCompleted | 7394 | 0 | 7394 | 0 |
| AreaActivityStarted | 7933 | 0 | 7933 | 0 |
| AreaDiary | 21456 | 0 | 21456 | 0 |
| Arrived | 3101 | 85 | 3016 | 1 |
| ConditionImpact | 1121 | 31 | 1090 | 1 |
| ConsumableUsed | 1208 | 0 | 1208 | 0 |
| Downed | 61 | 2 | 59 | 1 |
| DutyAdmission | 673 | 0 | 673 | 0 |
| EncounterResolved | 580 | 0 | 580 | 0 |
| Extracted | 605 | 0 | 605 | 0 |
| ExtractionDecision | 1898 | 0 | 1898 | 0 |
| ExtractionStarted | 629 | 0 | 629 | 0 |
| ExtractionVehicleArrived | 612 | 0 | 612 | 0 |
| HazardWarning | 1065 | 0 | 1065 | 0 |
| HiddenPocketEmpty | 61 | 2 | 59 | 1 |
| ItemAllocated | 3372 | 378 | 2994 | 4 |
| KnockedOut | 61 | 2 | 59 | 1 |
| PackingCompleted | 1686 | 92 | 1594 | 2 |
| PackingStarted | 1686 | 47 | 1639 | 1 |
| PersonalityChanged | 13730 | 0 | 13730 | 0 |
| Resilience | 1917 | 256 | 1661 | 5 |
| RobotCombatStarted | 622 | 0 | 622 | 0 |
| RobotDefeatCargoResolved | 434 | 0 | 434 | 0 |
| RobotDefeated | 434 | 0 | 434 | 0 |
| RobotEscaped | 188 | 0 | 188 | 0 |
| RobotParticipantJoined | 622 | 0 | 622 | 0 |
| RobotRound | 1261 | 0 | 1261 | 0 |
| Search | 1253 | 0 | 1253 | 0 |
| SearchCompleted | 672 | 0 | 672 | 0 |
| SharedExtractionCalled | 629 | 0 | 629 | 0 |
| ShieldAbsorbed | 2296 | 0 | 2296 | 0 |
| Travel | 3103 | 0 | 3103 | 0 |
| UnmitigatedDamage | 86 | 3 | 83 | 1 |
| WorldCondition | 673 | 0 | 673 | 0 |

Resilience used 256 new asides and 1,661 legacy asides across the four traits, preserving the existing pool as the dominant source. Top-six, previous-20 and previous-50 shares improved for every trait.

## Gameplay identity

| Trait | Reward off/on | KOs off/on | Extractions off/on | Canonical projection | Event logs |
|---|---:|---:|---:|---|---|
| Cautious | 17285 / 17285 | 19 / 19 | 148 / 148 | identical | identical |
| Hoarder | 18564 / 18564 | 11 / 11 | 154 / 154 | identical | identical |
| Brawler | 17777 / 17777 | 15 / 15 | 151 / 151 | identical | identical |
| Gadgeteer | 20940 / 20940 | 16 / 16 | 152 / 152 | identical | identical |

## Checks and verification

- 624/152/472 candidate/approved/unapproved counts passed.
- Slot declarations and D2 forms passed; zero J/M slot-placement failures.
- Raw `ARC` spelling, generic-by-design caps and repeated-opening screens passed.
- The two 12.18% cap exceptions are recorded as approved: Cautious office/record 19/156 and Brawler `My` 19/156.
- The embedded C5 lexical checker passed with no failures after the approved protected baseline and DL-G-01 update.
- Historical C3 strict output still lists 37 pre-existing concrete/stem findings and 120 legacy unresolved per-set screens. The final historical screen now passes `{activity}` and next stops at `PC-B-03` because its grounded-anchor dictionary omits White Bandage. These historical screens were not broadened beyond the E2 ruling.
- Focused diary/compatibility tests passed 78/78; full server tests passed 595/595; web tests passed 28/28; Vue/TypeScript/Vite build passed.
- Changed-document local links and `git diff --check` passed. Flag-off fixed-seed narration remains byte-identical.

## Files changed

- Pilot rulings/metadata and checker baselines in `docs/DIARY_PILOT_LINES.md`.
- Blend/readiness design in `docs/DIARY_SELECTION_DESIGN.md`.
- Selection blend in `DiaryAsideSelector.cs`, `RaidSimulation.cs`, `Program.cs`, and default-off `appsettings.json`.
- Approved catalog metadata in `Content/aside-pool-catalog.json`.
- Focused selector/content/compatibility tests and this Part A report.

## Stop state

Part B was not started. `{location}`, `{activity}`, `{source}`, extraction outcome gates and shield-loss gate building remain pending designer go-ahead. Opportunity names, item/robot/condition gates, personality directions, empty-search reachability, the cargo gate and departure gate remain deferred. No gameplay, item/reward/Signal/balance/outcome, rules/fingerprint or journal/snapshot/thread contract changed.

The worktree is uncommitted and unpushed.
