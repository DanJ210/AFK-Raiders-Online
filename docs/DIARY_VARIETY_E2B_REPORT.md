# DIARY VARIETY E2 Part B report (2026-11-29)

Status: **implemented; stopped for designer review**. This slice changes only
presentation eligibility and rendering. `DiaryVariety:NewPoolEnabled` remains
`false`; `DiaryVariety:NewPoolLegacyWeight` remains `8`. E2 Part B was committed
and pushed to main.

## Frozen scope

- Added no gameplay, simulation-state, timing, Raider-decision, item, reward,
  Signal, balance, outcome, event-payload, rules-version, fingerprint,
  journal/snapshot/thread or narrator-contract behavior.
- Trait-voiced new-pool lines remain private-event-only. Shared events retain
  their existing shared aside.
- Missing slot values or failed gates are ineligible; no empty or placeholder
  names are rendered.
- No wording or approval changed in [DIARY_PILOT_LINES.md](DIARY_PILOT_LINES.md).
  The seven pending SI wording changes remain pending.
- Production content still uses `A.R.C.`; no approved line contains raw `ARC`.

## Ordered readiness unlocks

The 152 approved rows started at **21 ready / 131 blocked**. Readiness was
rerun after every step.

| Step | Added support | New unlocks | Ready / blocked after step |
|---:|---|---:|---:|
| 1 | `{location}`: exact committed event location; missing location stays ineligible | 23 | 44 / 108 |
| 2 | `{activity}`: grounded lowercase raid and Hub activity forms | 8 | 52 / 100 |
| 3 | `{source}`: strict receipt/source names where present | 12 | 64 / 88 |
| 4 | Extraction heading/staying: exact committed outcome receipt | 14 | 78 / 74 |
| 5 | Positive shield charge loss: parsed loss is strictly greater than zero | 9 | 87 / 65 |

### Step 1 IDs (23)

`AR-B-02`, `AR-C-07`, `AR-G-04`, `AR-H-02`, `DL-C-02`, `DL-G-01`,
`DL-H-01`, `DN-G-01`, `HE-B-01`, `HE-G-01`, `HE-H-04`, `PF-B-07`,
`PF-G-02`, `PF-H-02`, `PS-B-04`, `PS-C-04`, `PS-G-04`, `PS-H-07`,
`RV-B-01`, `RV-C-01`, `RV-G-02`, `RV-H-01`, `RV-H-02`.

### Step 2 IDs (8)

`AI-B-01`, `AI-B-02`, `AI-B-05`, `AI-C-05`, `AI-G-06`, `AI-G-07`,
`AI-H-02`, `AI-H-06`.

### Step 3 IDs (12)

`KO-B-01`, `KO-C-04`, `KO-G-02`, `RS-B-01`, `RS-C-05`, `RS-C-07`,
`RS-G-01`, `RS-H-01`, `RS-H-05`, `UD-B-02`, `UD-C-02`, `UD-H-02`.

### Step 4 IDs (14)

`EL-B-03`, `EL-B-05`, `EL-C-03`, `EL-C-04`, `EL-C-08`, `EL-G-01`,
`EL-G-03`, `EL-G-06`, `EL-H-04`, `ES-B-01`, `ES-C-03`, `ES-G-03`,
`ES-H-02`, `ES-H-07`.

### Step 5 IDs (9)

`SH-B-03`, `SH-B-06`, `SH-C-03`, `SH-C-06`, `SH-G-02`, `SH-G-03`,
`SH-G-08`, `SH-H-03`, `SH-H-06`.

Final readiness by trait:

| Trait | Ready | Blocked |
|---|---:|---:|
| Brawler | 19 | 18 |
| Cautious | 23 | 15 |
| Gadgeteer | 23 | 15 |
| Hoarder | 22 | 17 |
| **Overall** | **87** | **65** |

## Grammar audit

All 66 newly unlocked IDs were rendered with three real fixed-seed slot values
when they used a slot, and reviewed for articles, capitals, plurals and
preposition/`the` use. Representative banks came from the same
24h × 3-seed × 4-trait cohort:

- Activity: `checking`, `fighting a robot`, `recovering`.
- Location, depending on the event family: `Extraction Platform`, `Market`,
  `Salvage Yard`, `Service Depot`.
- Resilience/unmitigated source: `Anxietick kinetic swipe`, `Apology Weather`,
  `Light Fog` / `Overtime Red`.
- Knockout source: `Apology Weather`, `Overtime Red`,
  `Passive-Aggressor Drone kinetic swipe`.

No unlocked line read incorrectly with the three observed values, so none was
reworded or globally removed. One known sentence-shaped knockout cause,
`World deadline expired before extraction`, is excluded at event time from
prepositional `{source}` wording; quoted/colon constructions remain eligible.
This presentation guard avoids a grammatical failure without changing the
line or payload.

## 24-hour repetition measurement

Cohort: 24 hours, seeds 101/202/303, each of Cautious, Hoarder, Brawler and
Gadgeteer; flag off versus on locally.

| Trait | Mode | Top-six share | Repeat previous 20 | Repeat previous 50 | New pool | Fallback | Distinct new IDs |
|---|---|---:|---:|---:|---:|---:|---:|
| Cautious | Off | 13.71% | 260 (1.24%) | 4,215 (20.09%) | 0 | 20,985 | 0 |
| Cautious | E2A | 13.45% | 233 (1.11%) | 4,023 (19.17%) | 254 | 20,731 | 7 |
| Cautious | Part B | 12.97% | 123 (0.59%) | 3,585 (17.08%) | 725 | 20,260 | 21 |
| Hoarder | Off | 23.28% | 2,191 (10.41%) | 5,900 (28.03%) | 0 | 21,046 | 0 |
| Hoarder | E2A | 22.91% | 2,019 (9.59%) | 5,810 (27.61%) | 233 | 20,813 | 5 |
| Hoarder | Part B | 21.98% | 1,567 (7.45%) | 5,511 (26.19%) | 680 | 20,366 | 19 |
| Brawler | Off | 27.01% | 2,635 (12.55%) | 5,886 (28.04%) | 0 | 20,989 | 0 |
| Brawler | E2A | 26.76% | 2,572 (12.25%) | 5,832 (27.79%) | 147 | 20,842 | 2 |
| Brawler | Part B | 25.77% | 2,241 (10.68%) | 5,560 (26.49%) | 580 | 20,409 | 17 |
| Gadgeteer | Off | 26.87% | 2,570 (12.40%) | 5,789 (27.94%) | 0 | 20,722 | 0 |
| Gadgeteer | E2A | 26.61% | 2,502 (12.07%) | 5,733 (27.67%) | 281 | 20,441 | 5 |
| Gadgeteer | Part B | 25.54% | 2,148 (10.37%) | 5,442 (26.26%) | 776 | 19,946 | 21 |

No trait got worse than E2A. Part B selected **2,761** new-pool asides and
**80,981** fallbacks. It fired **78 distinct IDs**.

Most-used new line per trait:

| Trait | ID | Uses |
|---|---|---:|
| Brawler | `SI-B-02` | 94 |
| Cautious | `SI-C-05` | 92 |
| Gadgeteer | `SI-G-05` | 94 |
| Hoarder | `SI-H-05` | 96 |

Most-used single rendered line overall by trait:

| Trait | Rendered line | Uses |
|---|---|---:|
| Cautious | Desperanza defines a shortcut as two stamps and a witness. | 454 |
| Hoarder | I can justify this in writing. My handwriting is classified. | 771 |
| Brawler | I am keeping my shield charged and my argument louder. | 902 |
| Gadgeteer | Every spare component is essential once the correct component is known. | 883 |

## Per-event-kind use and fallback

Bold rows highlight the requested Area diary, activity start/finish and
personality-change surfaces.

| Event kind | Total | New | Fallback | Distinct fired new IDs |
|---|---:|---:|---:|---:|
| ActivityInterrupted | 620 | 133 | 487 | 9 |
| **AreaActivityCompleted** | **7,394** | **0** | **7,394** | **0** |
| **AreaActivityStarted** | **7,933** | **0** | **7,933** | **0** |
| **AreaDiary** | **21,456** | **0** | **21,456** | **0** |
| Arrived | 3,101 | 258 | 2,843 | 5 |
| ConditionImpact | 1,121 | 31 | 1,090 | 1 |
| ConsumableUsed | 1,208 | 0 | 1,208 | 0 |
| Downed | 61 | 3 | 58 | 2 |
| DutyAdmission | 673 | 0 | 673 | 0 |
| EncounterResolved | 580 | 0 | 580 | 0 |
| Extracted | 605 | 0 | 605 | 0 |
| ExtractionDecision | 1,898 | 502 | 1,396 | 14 |
| ExtractionStarted | 629 | 0 | 629 | 0 |
| ExtractionVehicleArrived | 612 | 0 | 612 | 0 |
| HazardWarning | 1,065 | 0 | 1,065 | 0 |
| HiddenPocketEmpty | 61 | 8 | 53 | 4 |
| ItemAllocated | 3,372 | 376 | 2,996 | 4 |
| KnockedOut | 61 | 7 | 54 | 4 |
| PackingCompleted | 1,686 | 225 | 1,461 | 5 |
| PackingStarted | 1,686 | 225 | 1,461 | 5 |
| **PersonalityChanged** | **13,730** | **0** | **13,730** | **0** |
| Resilience | 1,917 | 484 | 1,433 | 11 |
| RobotCombatStarted | 622 | 0 | 622 | 0 |
| RobotDefeatCargoResolved | 434 | 0 | 434 | 0 |
| RobotDefeated | 434 | 0 | 434 | 0 |
| RobotEscaped | 188 | 0 | 188 | 0 |
| RobotParticipantJoined | 622 | 0 | 622 | 0 |
| RobotRound | 1,261 | 0 | 1,261 | 0 |
| Search | 1,253 | 0 | 1,253 | 0 |
| SearchCompleted | 672 | 0 | 672 | 0 |
| SharedExtractionCalled | 629 | 0 | 629 | 0 |
| ShieldAbsorbed | 2,296 | 498 | 1,798 | 9 |
| Travel | 3,103 | 0 | 3,103 | 0 |
| UnmitigatedDamage | 86 | 11 | 75 | 5 |
| WorldCondition | 673 | 0 | 673 | 0 |

The high-volume Area diary, activity and personality-change rows remain on
legacy narration because no Part B gate or approved ready line targets those
kinds. `PersonalityChanged` dependencies remain explicitly deferred.

## Ready IDs that never fired

Part B ready IDs with no selection in the cohort:

- `DL-B-03`, `DL-C-02`, `DL-G-01`, `DL-H-01`: no
  `DeadlineExpired` event occurred in this 24-hour cohort. `DL-B-03` is the
  first E2A never-fired ID and remains unobserved.
- `RV-B-01`, `RV-C-01`, `RV-G-02`, `RV-H-01`, `RV-H-02`: recovery
  start/completion is not emitted by these one-Raider selection runs; the
  current contested-recovery path requires a multiplayer search contest.

The second E2A never-fired ID, `UD-C-03`, fired **during Part B** after the
source pool expanded. It was not sampled by the K=8 channel in E2A.

## Gameplay identity and flag-off compatibility

All 12 flag-off/on pairs (4 traits × seeds 101/202/303) matched canonical
projection state and event logs, with identical reward value, KO count and
extraction count.

| Trait | Reward off/on | KOs off/on | Extractions off/on | Three-seed event/projection pairs |
|---|---:|---:|---:|---|
| Cautious | 17,285 / 17,285 | 19 / 19 | 148 / 148 | 3/3 identical |
| Hoarder | 18,564 / 18,564 | 11 / 11 | 154 / 154 | 3/3 identical |
| Brawler | 17,777 / 17,777 | 15 / 15 | 151 / 151 | 3/3 identical |
| Gadgeteer | 20,940 / 20,940 | 16 / 16 | 152 / 152 | 3/3 identical |

The 24-hour focused test also compares the complete flag-off journal `Text`
byte-for-byte against the unchanged legacy selector for all 12 pairs.

## Still blocked: deliberate stops and dependencies

The 65 remaining blocked rows are mutually partitioned by their current
family dependency:

| Dependency | Count | IDs / reason |
|---|---:|---|
| Departure / Entry Tunnel | 5 | AD family remains blocked |
| Downed source absent from receipt text | 3 | `DN-B-04`, `DN-C-02`, `DN-H-01` |
| `{condition}` exact facts and condition-ID gates | 11 | HI/HW approved lines |
| Preserved hidden-pocket item | 6 | HS family remains blocked |
| Personality-change Reason/Mood/Greed direction | 9 | PC family remains blocked |
| Service Depot cargo | 5 | RC family remains blocked |
| Robot defeat exact names | 7 | RD family remains blocked |
| Escape-after-rounds | 5 | RX family remains blocked |
| Other item-slot SI lines | 2 | `SI-B-01`, `SI-G-04`; item scope not built |
| Empty search | 5 | SN family remains blocked |
| Opportunity identity/display mapping | 7 | SX family; mapping remains empty/unapproved |

Within that family partition, 13 item exact-name gates are deferred (4 HS and
9 PC), 11 robot exact-name gates are deferred (7 RD and 4 RX), and the 9
personality-change rows use the still-deferred PC exact Reason/Mood/direction
dependency. These gate counts intentionally overlap the family partition and
are not additive. The only slot stopped for unavailable rendered data is the
Downed `{source}`: its existing `Reason` is not present in the committed downed
receipt text, so Part B does not expose it.

## Verification and changed files

Focused diary tests passed 70/70 and the full server suite passed 611/611. Web
tests passed 28/28 and the Vue/Vite build passed. Changed-document local links
and `git diff --check` passed for this review stop.

Changed files:

- `server/AFKRaiders.Server/Content/DiarySlotExtractor.cs`
- `server/AFKRaiders.Server/Content/DiaryAsideSelector.cs`
- `server/AFKRaiders.Server/Content/aside-pool-catalog.json`
- `tests/AFKRaiders.Server.Tests/DiarySlotExtractorTests.cs`
- `tests/AFKRaiders.Server.Tests/DiaryAsideSelectorTests.cs`
- `tests/AFKRaiders.Server.Tests/DiaryVarietyTests.cs`
- `tests/AFKRaiders.Server.Tests/AsidePoolContentTests.cs`
- `tools/DiaryVarietyReadOnlyAnalysis/D3SelectionMeasurement.cs`
- `README.md`
- `docs/DIARY_VARIETY_E2B_REPORT.md`
- `docs/IMPLEMENTATION_PROGRESS.md`
- `docs/START-HERE.md`

No production flag, K weight, gameplay rules, fingerprint/content version or
pilot-line wording changed.
