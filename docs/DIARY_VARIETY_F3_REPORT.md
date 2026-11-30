# DIARY VARIETY F3 human-review and selection report (2026-11-30)

Status: **implemented locally; stopped for designer review**. The production
flag remains `false`; `DiaryVariety:NewPoolLegacyWeight` remains `8`.

## Frozen scope

- Loaded only the 54 F2 rows approved by the designer. The 73 rejected rows
  remain history, and undecided `AD2-B-05` remains `draft`; none is loaded.
- Added exact committed-activity eligibility for `AreaDiary`,
  `AreaActivityStarted` and `AreaActivityCompleted`. A missing or different
  `Activity` value makes the line ineligible.
- Trait-voiced new-pool lines remain private-event-only. Shared events retain
  the existing shared aside.
- Added no gameplay, simulation-state, timing, Raider-decision, item, reward,
  Signal, balance, outcome, event-payload, rules-version, fingerprint,
  journal/snapshot/thread or narrator-contract behavior.
- The seven pending SI wording changes remain pending. No catalog text contains
  the periodless acronym; A.R.C. spelling remains perioded.
- No F3 commit is present in the worktree history, and no push occurred.

## Human-review decisions

[DIARY_PILOT_LINES.md](DIARY_PILOT_LINES.md) records all 128 F2 decisions:

| Decision | Count | Reviewer note |
|---|---:|---|
| Approved as written | 40 | `Human review 2026-11-30` |
| Approved with rewrite | 14 | `Human review 2026-11-30; designer rewrite` |
| Rejected | 73 | `Human review 2026-11-30` |
| Undecided (`AD2-B-05`) | 1 | remains `draft` |

The 14 rewritten rows changed Shape `J` to `O` and Slots to `-`; their Gate
values and exact designer wording were preserved:

`AD2-B-01`, `AD2-C-04`, `AD2-H-01`, `PC2-B-04`, `AS-B-01`, `AS-B-04`,
`AS-C-01`, `AS-G-01`, `AS-H-04`, `AC-B-01`, `AC-B-04`, `AC-C-01`,
`AC-G-01`, `AC-H-01`.

## Approved load readiness

All 54 approved F2 rows have exact committed event/trait/slot support and are
selection-ready in the catalog: **54 ready / 0 dependency-blocked**. The
approved production pool is now **206** total, with **141 ready / 65
dependency-blocked**. Approved sets are intentionally incomplete; no set is
failed for having fewer than eight lines or fewer than all J/M/O shapes.

| Set | Approved | Shapes (J/M/O) | Ready / blocked |
|---|---:|---:|---:|
| AD2-B | 4 | 0 / 1 / 3 | 4 / 0 |
| AD2-C | 3 | 0 / 0 / 3 | 3 / 0 |
| AD2-G | 3 | 1 / 0 / 2 | 3 / 0 |
| AD2-H | 4 | 1 / 1 / 2 | 4 / 0 |
| PC2-B | 4 | 0 / 1 / 3 | 4 / 0 |
| PC2-C | 2 | 0 / 0 / 2 | 2 / 0 |
| PC2-G | 2 | 0 / 0 / 2 | 2 / 0 |
| PC2-H | 3 | 1 / 0 / 2 | 3 / 0 |
| AS-B | 5 | 0 / 1 / 4 | 5 / 0 |
| AS-C | 2 | 0 / 0 / 2 | 2 / 0 |
| AS-G | 3 | 0 / 0 / 3 | 3 / 0 |
| AS-H | 5 | 1 / 1 / 3 | 5 / 0 |
| AC-B | 4 | 0 / 0 / 4 | 4 / 0 |
| AC-C | 3 | 0 / 0 / 3 | 3 / 0 |
| AC-G | 3 | 0 / 0 / 3 | 3 / 0 |
| AC-H | 4 | 0 / 1 / 3 | 4 / 0 |
| **Total** | **54** | **4 / 6 / 44** | **54 / 0** |

## 24-hour repetition measurement

Cohort: 24 hours, seeds 101/202/303, Cautious, Hoarder, Brawler and Gadgeteer;
flag off versus on locally. The E2B comparison is the measured cohort in
[DIARY_VARIETY_E2B_REPORT.md](DIARY_VARIETY_E2B_REPORT.md).

| Trait | Mode | Asides | Top-six share | Repeat previous 20 | Repeat previous 50 |
|---|---|---:|---:|---:|---:|
| Cautious | Off | 20,985 | 13.71% | 260 (1.24%) | 4,215 (20.09%) |
| Cautious | E2B | 20,985 | 12.97% | 123 (0.59%) | 3,585 (17.08%) |
| Cautious | F3 | 20,985 | 12.30% | 97 (0.46%) | 3,151 (15.02%) |
| Hoarder | Off | 21,046 | 23.28% | 2,191 (10.41%) | 5,900 (28.03%) |
| Hoarder | E2B | 21,046 | 21.98% | 1,567 (7.45%) | 5,511 (26.19%) |
| Hoarder | F3 | 21,046 | 18.16% | 915 (4.35%) | 4,442 (21.11%) |
| Brawler | Off | 20,989 | 27.01% | 2,635 (12.55%) | 5,886 (28.04%) |
| Brawler | E2B | 20,989 | 25.77% | 2,241 (10.68%) | 5,560 (26.49%) |
| Brawler | F3 | 20,989 | 20.32% | 1,318 (6.28%) | 4,723 (22.50%) |
| Gadgeteer | Off | 20,722 | 26.87% | 2,570 (12.40%) | 5,789 (27.94%) |
| Gadgeteer | E2B | 20,722 | 25.54% | 2,148 (10.37%) | 5,442 (26.26%) |
| Gadgeteer | F3 | 20,722 | 22.28% | 1,551 (7.48%) | 5,316 (25.65%) |

**No trait is worse than E2B** on any measured repetition metric. E2B used 2,761
new-pool selections and 80,981 fallbacks; F3 used **16,810 new-pool selections
and 66,932 fallbacks**. F3 fired 131 distinct production IDs overall, including
**all 54 approved F2 IDs**.

## Target-kind use

| Event kind | Total | New-pool uses | Fallbacks | Distinct F2 IDs fired |
|---|---:|---:|---:|---:|
| All kinds | 83,742 | 16,810 | 66,932 | 54 |
| `AreaDiary` | 21,456 | 5,984 | 15,472 | 14 |
| `PersonalityChanged` | 13,730 | 3,455 | 10,275 | 11 |
| `AreaActivityStarted` | 7,933 | 2,411 | 5,522 | 15 |
| `AreaActivityCompleted` | 7,394 | 2,203 | 5,191 | 14 |

All 54 approved F2 IDs fired, so there is no never-fired F2 reason to report.

## Most-used single F2 line

| Trait | Kind | ID | Uses | Rendered line |
|---|---|---|---:|---|
| Brawler | AreaActivityCompleted | `AC-B-03` | 157 | Done. Helmet upright, swagger louder. |
| Brawler | AreaActivityStarted | `AS-B-07` | 156 | The first step gets my helmet's full endorsement. |
| Brawler | AreaDiary | `AD2-B-07` | 468 | The task continues. My reputation has begun preparing the highlight reel. |
| Brawler | PersonalityChanged | `PC2-B-03` | 287 | A setting changed. My confidence is treating that as fresh material. |
| Cautious | AreaActivityCompleted | `AC-C-03` | 170 | Done. Socks aligned; caution restored. |
| Cautious | AreaActivityStarted | `AS-C-03` | 200 | The first step gets one cautious sock adjustment. |
| Cautious | AreaDiary | `AD2-C-03` | 499 | My socks prefer measured steps, even during a slow minute. |
| Cautious | PersonalityChanged | `PC2-C-07` | 347 | My priorities moved; my socks request ten seconds. |
| Gadgeteer | AreaActivityCompleted | `AC-G-03` | 167 | Done. Buckle tension is back on the dial. |
| Gadgeteer | AreaActivityStarted | `AS-G-07` | 180 | The zipper has begun its least scientific maintenance phase. |
| Gadgeteer | AreaDiary | `AD2-G-07` | 501 | My backpack now hums at one unofficial frequency. |
| Gadgeteer | PersonalityChanged | `PC2-G-03` | 338 | The configuration changed. Naturally, I already have a theory. |
| Hoarder | AreaActivityCompleted | `AC-H-03` | 156 | The task is complete; the imaginary shelf reports unchanged occupancy. |
| Hoarder | AreaActivityStarted | `AS-H-03` | 154 | A fresh start, and one pocket has volunteered for duty. |
| Hoarder | AreaDiary | `AD2-H-01` | 373 | My map pouch is guarding this route like a family heirloom. |
| Hoarder | PersonalityChanged | `PC2-H-03` | 314 | My priorities shifted; my pockets adjusted their furniture. |

## Top 20 rendered lines versus E2B

Counts are grouped by trait and rendered line across all event kinds.

| F3 rank | Trait | F3 count | Pool / ID | Rendered line | E2B rank / count |
|---:|---|---:|---|---|---|
| 1 | Gadgeteer | 770 | legacy | Every spare component is essential once the correct component is known. | 7 / 883 |
| 2 | Gadgeteer | 770 | legacy | This battery has been assigned three jobs and a supervisory title. | 10 / 882 |
| 3 | Gadgeteer | 769 | legacy | I am optimizing the plan around the device I brought by mistake. | 8 / 883 |
| 4 | Gadgeteer | 769 | legacy | I have a tool for this. The tool is currently evaluating me. | 11 / 881 |
| 5 | Gadgeteer | 769 | legacy | I packed the adapter. Now I need to identify what it adapts. | 9 / 882 |
| 6 | Gadgeteer | 769 | legacy | The equipment is ready. Its instructions remain theoretical. | 12 / 881 |
| 7 | Brawler | 713 | legacy | I am keeping my shield charged and my argument louder. | 1 / 902 |
| 8 | Brawler | 711 | legacy | I have elected to make this problem regret its posture. | 2 / 902 |
| 9 | Brawler | 711 | legacy | My tactical reserve consists of forward momentum and one bandage. | 3 / 902 |
| 10 | Brawler | 711 | legacy | The plan is direct. The paperwork can catch up afterward. | 5 / 901 |
| 11 | Brawler | 710 | legacy | I am applying confidence at a range best measured in apologies. | 6 / 900 |
| 12 | Brawler | 710 | legacy | I heard a problem. It appears to have volunteered for a meeting. | 4 / 901 |
| 13 | Hoarder | 638 | legacy | I consider restraint an optional accessory. | 15 / 771 |
| 14 | Hoarder | 638 | legacy | I prefer to call it inventory ambition. | 16 / 771 |
| 15 | Hoarder | 637 | legacy | I consider hoarding a form of long-term strategic planning. | 14 / 771 |
| 16 | Hoarder | 637 | legacy | I have a system. Please don't audit it. | 19 / 770 |
| 17 | Hoarder | 637 | legacy | I'm budgeting for regret. It's a renewable resource. | 17 / 771 |
| 18 | Hoarder | 636 | legacy | I'm emotionally invested in the phrase 'could be useful'. | 18 / 771 |
| 19 | Hoarder | 635 | legacy | I can justify this in writing. My handwriting is classified. | 13 / 771 |
| 20 | Gadgeteer | 501 | new / `AD2-G-07` | My backpack now hums at one unofficial frequency. | not in E2B top 20 |

## Gameplay identity and flag-off compatibility

All 12 flag-off/on pairs (4 traits × seeds 101/202/303) had identical canonical
projection state and event logs, with identical reward value, KO count and
extraction count.

| Trait | Reward off/on | KOs off/on | Extractions off/on | Identical seed pairs |
|---|---:|---:|---:|---:|
| Cautious | 17,285 / 17,285 | 19 / 19 | 148 / 148 | 3 / 3 |
| Hoarder | 18,564 / 18,564 | 11 / 11 | 154 / 154 | 3 / 3 |
| Brawler | 17,777 / 17,777 | 15 / 15 | 151 / 151 | 3 / 3 |
| Gadgeteer | 20,940 / 20,940 | 16 / 16 | 152 / 152 | 3 / 3 |

The 24-hour focused test compared complete flag-off journal `Text`
byte-for-byte against the unchanged legacy selector for every seed and trait:
12/12 passed.

## 30 F3 asides in committed event context

Each sample below is from a real F3 cohort run; the event receipt precedes the
rendered Raider aside.

1. **Brawler / AreaActivityCompleted / `AC-B-03`**  
   Mira "Refund" Malone completed surveying at Market. No loot or stat changes.  
   Raider: Done. Helmet upright, swagger louder.
2. **Brawler / AreaActivityStarted / `AS-B-08`**  
   Mira "Refund" Malone begins surveying the approach and exit markings at Market (60s). Reconnaissance only; no new loot opportunity.  
   Raider: During surveying, my zipper enters with unnecessary confidence.
3. **Brawler / AreaDiary / `AD2-B-03`**  
   Mira "Refund" Malone takes notes on retail archaeology at Market. No loot, damage or new actor created.  
   Raider: That shelf gets my shoulder-level respect, briefly.
4. **Brawler / PersonalityChanged / `PC2-B-08`**  
   Staying deeper: Greed 15 -> 16; Mood 2 -> 2; resilience 1.  
   Raider: My pockets at Market have a different view of enough.
5. **Cautious / AreaActivityCompleted / `AC-C-03`**  
   Mira "Refund" Malone completed surveying at Market. No loot or stat changes.  
   Raider: Done. Socks aligned; caution restored.
6. **Cautious / AreaActivityStarted / `AS-C-03`**  
   Mira "Refund" Malone begins checking footing, straps, and cover at Market (60s). Reconnaissance only; no new loot opportunity.  
   Raider: The first step gets one cautious sock adjustment.
7. **Cautious / AreaDiary / `AD2-C-03`**  
   Mira "Refund" Malone compares exit signs with the actual connected paths at Market. No loot, damage or new actor created.  
   Raider: My socks prefer measured steps, even during a slow minute.
8. **Cautious / PersonalityChanged / `PC2-C-07`**  
   Staying deeper: Greed 18 -> 19; Mood 2 -> 2; resilience 1.  
   Raider: My priorities moved; my socks request ten seconds.
9. **Gadgeteer / AreaActivityCompleted / `AC-G-03`**  
   Mira "Refund" Malone completed surveying at Market. No loot or stat changes.  
   Raider: Done. Buckle tension is back on the dial.
10. **Gadgeteer / AreaActivityStarted / `AS-G-07`**  
    Mira "Refund" Malone begins checking footing, straps, and cover at Salvage Yard (65s). Reconnaissance only; no new loot opportunity.  
    Raider: The zipper has begun its least scientific maintenance phase.
11. **Gadgeteer / AreaDiary / `AD2-G-01`**  
    Mira "Refund" Malone compares exit signs with the actual connected paths at Market. No loot, damage or new actor created.  
    Raider: My compass distrusts the folded map from Market.
12. **Gadgeteer / PersonalityChanged / `PC2-G-07`**  
    Staying deeper: Greed 18 -> 19; Mood 2 -> 2; resilience 1.  
    Raider: A variable changed, and the machine metaphors became slightly more convincing.
13. **Hoarder / AreaActivityCompleted / `AC-H-03`**  
    Mira "Refund" Malone completed checking at Market. No loot or stat changes.  
    Raider: The task is complete; the imaginary shelf reports unchanged occupancy.
14. **Hoarder / AreaActivityStarted / `AS-H-06`**  
    Mira "Refund" Malone begins checking footing, straps, and cover at Market (60s). Reconnaissance only; no new loot opportunity.  
    Raider: My spare pocket opens with unreasonable enthusiasm near Market.
15. **Hoarder / AreaDiary / `AD2-H-01`**  
    Mira "Refund" Malone compares exit signs with the actual connected paths at Market. No loot, damage or new actor created.  
    Raider: My map pouch is guarding this route like a family heirloom.
16. **Hoarder / PersonalityChanged / `PC2-H-01`**  
    Staying deeper: Greed 35 -> 36; Mood 1 -> 1; resilience 0.  
    Raider: My pockets greet the new priorities like returning relatives at Market.
17. **Brawler / AreaActivityCompleted / `AC-B-07`**  
    Mira "Refund" Malone completed checking at Market. No loot or stat changes.  
    Raider: Completion noted. Bragging has requested a separate review.
18. **Brawler / AreaActivityStarted / `AS-B-08`**  
    Mira "Refund" Malone begins surveying the approach and exit markings at Market (63s). Reconnaissance only; no new loot opportunity.  
    Raider: During surveying, my zipper enters with unnecessary confidence.
19. **Brawler / AreaDiary / `AD2-B-07`**  
    Mira "Refund" Malone reads an expired shop directory at Market. No loot, damage or new actor created.  
    Raider: The task continues. My reputation has begun preparing the highlight reel.
20. **Brawler / PersonalityChanged / `PC2-B-08`**  
    Staying deeper: Greed 15 -> 16; Mood 2 -> 2; resilience 1.  
    Raider: My pockets at Market have a different view of enough.
21. **Cautious / AreaActivityCompleted / `AC-C-01`**  
    Mira "Refund" Malone completed surveying at Market. No loot or stat changes.  
    Raider: The map goes away in one careful fold.
22. **Cautious / AreaActivityStarted / `AS-C-03`**  
    Mira "Refund" Malone begins rummaging through empty fittings for route clues at Market (63s). Reconnaissance only; no new loot opportunity.  
    Raider: The first step gets one cautious sock adjustment.
23. **Cautious / AreaDiary / `AD2-C-03`**  
    Mira "Refund" Malone compares exit signs with the actual connected paths at Market. No loot, damage or new actor created.  
    Raider: My socks prefer measured steps, even during a slow minute.
24. **Cautious / PersonalityChanged / `PC2-C-07`**  
    Staying deeper: Greed 19 -> 20; Mood 3 -> 3; resilience 1.  
    Raider: My priorities moved; my socks request ten seconds.
25. **Gadgeteer / AreaActivityCompleted / `AC-G-01`**  
    Mira "Refund" Malone completed surveying at Market. No loot or stat changes.  
    Raider: Map closed after one final north check.
26. **Gadgeteer / AreaActivityStarted / `AS-G-01`**  
    Mira "Refund" Malone begins surveying the approach and exit markings at Market (65s). Reconnaissance only; no new loot opportunity.  
    Raider: The folded map opens. North is under review.
27. **Gadgeteer / AreaDiary / `AD2-G-01`**  
    Mira "Refund" Malone compares exit signs with the actual connected paths at Market. No loot, damage or new actor created.  
    Raider: My compass distrusts the folded map from Market.
28. **Gadgeteer / PersonalityChanged / `PC2-G-03`**  
    Staying deeper: Greed 18 -> 19; Mood 1 -> 1; resilience 0.  
    Raider: The configuration changed. Naturally, I already have a theory.
29. **Hoarder / AreaActivityCompleted / `AC-H-07`**  
    Mira "Refund" Malone completed surveying at Service Depot. No loot or stat changes.  
    Raider: The last buckle still looks worth keeping.
30. **Hoarder / AreaActivityStarted / `AS-H-07`**  
    Mira "Refund" Malone begins rummaging through empty fittings for route clues at Market (65s). Reconnaissance only; no new loot opportunity.  
    Raider: The first strap adjustment makes the backpack sentimental.

## Verification and changed files

Commands and results:

- Focused diary suite: `103/103`.
- Full server suite: `624/624`. The first run had one unrelated
  cancellation-timing failure at
  `CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt`; that
  test passed immediately in isolation, and the complete rerun was clean.
- Web tests: `28/28`.
- Vue/Vite build: pass.
- Changed-document local links: pass.
- `git diff --check`: pass.
- Measurement command:
  `dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --e1-selection`.

- `server/AFKRaiders.Server/Content/AsidePoolContent.cs`
- `server/AFKRaiders.Server/Content/DiaryAsideSelector.cs`
- `server/AFKRaiders.Server/Content/aside-pool-catalog.json`
- `tests/AFKRaiders.Server.Tests/AsidePoolContentTests.cs`
- `tests/AFKRaiders.Server.Tests/DiarySlotExtractorTests.cs`
- `tools/DiaryVarietyReadOnlyAnalysis/D3SelectionMeasurement.cs`
- `docs/DIARY_PILOT_LINES.md`
- `docs/DIARY_VARIETY_F3_REPORT.md`
- `docs/IMPLEMENTATION_PROGRESS.md`
- `docs/START-HERE.md`
- `README.md`
