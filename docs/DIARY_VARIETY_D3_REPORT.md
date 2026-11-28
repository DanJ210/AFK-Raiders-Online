# DIARY VARIETY D3 report (2026-11-28)

Status: **Pending designer review**. D3 is presentation and selection only.
The production aside pool remains empty, `DiaryVariety:NewPoolEnabled` defaults
to `false`, and no line from [the C5 pilot](DIARY_PILOT_LINES.md) is loaded.
The proposed SI wording changes in that pilot are not applied.

## Files changed

- [Aside selector](../server/AFKRaiders.Server/Content/DiaryAsideSelector.cs):
  private-event filtering, committed slot filling, outcome/fact/sign gates,
  existing-governor selection and exact fallback signal.
- [Aside schema reader](../server/AFKRaiders.Server/Content/AsidePoolContent.cs):
  validates outcome, direction and positive-shield-loss gates in the existing
  separately versioned aside schema.
- [Raid simulation](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) and
  [coordinator](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): pass
  the selector to the existing presentation-only `SelectedLine` call site;
  shared and disabled paths continue through the original pool.
- [Server startup](../server/AFKRaiders.Server/Program.cs),
  [default configuration](../server/AFKRaiders.Server/appsettings.json) and
  [server project](../server/AFKRaiders.Server/AFKRaiders.Server.csproj): register
  the default-off empty production selector and expose internals to the
  read-only measurement tool.
- [Fixture](../tests/AFKRaiders.Server.Tests/Fixtures/aside-pool.fixture.json):
  approved test-only ItemAllocated, positive-loss and extraction-outcome lines,
  one missing-opportunity line, and an unapproved draft line.
- [Schema tests](../tests/AFKRaiders.Server.Tests/AsidePoolContentTests.cs),
  [selector tests](../tests/AFKRaiders.Server.Tests/DiaryAsideSelectorTests.cs)
  and [variety integration tests](../tests/AFKRaiders.Server.Tests/DiaryVarietyTests.cs):
  compatibility, approved/private/slot/gate/governor/determinism/fallback coverage.
- [Measurement entry](../tools/DiaryVarietyReadOnlyAnalysis/Program.cs) and
  [measurement runner](../tools/DiaryVarietyReadOnlyAnalysis/D3SelectionMeasurement.cs):
  24-hour on/off fixture comparison.
- [Selection design](DIARY_SELECTION_DESIGN.md),
  [implementation progress](IMPLEMENTATION_PROGRESS.md) and this report.

No file changes gameplay state, outcomes, timing, Raider decisions, item/reward/
Signal/balance values, rules versions or compatibility fingerprints. The
simulation/coordinator files change only their existing presentation selection
call. Journal, snapshot, thread and event contracts are unchanged.

## Verification

Final verification is recorded in
[implementation progress](IMPLEMENTATION_PROGRESS.md): focused
diary/compatibility 76/76, full server 592/592, web tests 28/28 and the Vite
production build passed. The documented timing-sensitive cancellation case
failed once in the default-parallel full run, passed 1/1 in isolation, and the
full suite passed with the repository's established two-processor setting.
Fixed-seed compatibility
tests cover the 101/202/303 seeds for all four traits and confirm that the
disabled setting and enabled-but-empty production pool are byte-identical to
the legacy output.

The test-only fixture contains seven approved lines and one draft; opportunity
names remain empty. The setting-off path never evaluates the new pool. When on
with an empty production pool, it records no presentation selection and falls
back to the current pool. Shared multi-participant events are rejected before
slot extraction. SI in the fixture targets private `ItemAllocated` and fills
`ItemName`; the C5 SI rows remain unloaded and unchanged.

## Fixture-only measurements

Run:

```powershell
dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --d3-selection
```

Cohort: one real Raider per run, 24 simulated hours, seeds 101/202/303, all
four traits. Metrics aggregate the three runs per trait. "Repeat 20/50" counts
an aside whose exact rendered text appeared in the previous 20/50 asides of
that run. Production is not measured because its new-pool catalog is
deliberately empty.

| Trait | Mode | Asides | Top six share | Repeat 20 | Repeat 50 | New pool | Fallback |
|---|---|---:|---:|---:|---:|---:|---:|
| Cautious | Off | 20,985 | 13.71% | 260 (1.24%) | 4,215 (20.09%) | 0 | 20,985 |
| Cautious | On | 20,985 | 13.71% | 260 (1.24%) | 4,215 (20.09%) | 0 | 20,985 |
| Hoarder | Off | 21,046 | 23.28% | 2,191 (10.41%) | 5,900 (28.03%) | 0 | 21,046 |
| Hoarder | On | 21,046 | 23.28% | 2,191 (10.41%) | 5,900 (28.03%) | 0 | 21,046 |
| Brawler | Off | 20,989 | 27.01% | 2,635 (12.55%) | 5,886 (28.04%) | 0 | 20,989 |
| Brawler | On | 20,989 | 24.28% | 2,168 (10.33%) | 6,258 (29.82%) | 1,891 | 19,098 |
| Gadgeteer | Off | 20,722 | 26.87% | 2,570 (12.40%) | 5,789 (27.94%) | 0 | 20,722 |
| Gadgeteer | On | 20,722 | 26.87% | 2,570 (12.40%) | 5,789 (27.94%) | 0 | 20,722 |

The Cautious draft line is not approved, so Cautious continues to fall back.
Hoarder and Gadgeteer likewise have no approved fixture line for their trait.
Brawler uses approved fixture lines for `ExtractionDecision`, `ItemAllocated`
and `ShieldAbsorbed`; all other kinds fall back. The empty opportunity mapping
excludes the approved `{opportunity}` fixture line.

### New-pool use and fallback by event kind

This is the setting-on result across all three seeds. Cautious, Hoarder and
Gadgeteer use zero new-pool lines, so their displayed totals are also their
fallback counts. Only Brawler has approved fixture lines; its use/fallback split
is shown in the final two columns. With the setting off, every displayed trait
total falls back.

| Event kind | Cautious total/fallback | Hoarder total/fallback | Brawler total | Gadgeteer total/fallback | Brawler new | Brawler fallback |
|---|---:|---:|---:|---:|---:|---:|
| ActivityInterrupted | 155 | 157 | 155 | 153 | 0 | 155 |
| AreaActivityCompleted | 1,846 | 1,858 | 1,864 | 1,826 | 0 | 1,864 |
| AreaActivityStarted | 1,978 | 1,994 | 2,000 | 1,961 | 0 | 2,000 |
| AreaDiary | 5,348 | 5,405 | 5,400 | 5,303 | 0 | 5,400 |
| Arrived | 776 | 773 | 778 | 774 | 0 | 778 |
| ConditionImpact | 296 | 281 | 270 | 274 | 0 | 270 |
| ConsumableUsed | 314 | 313 | 281 | 300 | 0 | 281 |
| Downed | 19 | 11 | 15 | 16 | 0 | 15 |
| DutyAdmission | 168 | 167 | 167 | 171 | 0 | 167 |
| EncounterResolved | 149 | 143 | 146 | 142 | 0 | 146 |
| Extracted | 148 | 154 | 151 | 152 | 0 | 151 |
| ExtractionDecision | 473 | 459 | 485 | 481 | 485 | 0 |
| ExtractionStarted | 156 | 158 | 157 | 158 | 0 | 157 |
| ExtractionVehicleArrived | 150 | 156 | 152 | 154 | 0 | 152 |
| HazardWarning | 274 | 277 | 256 | 258 | 0 | 256 |
| HiddenPocketEmpty | 19 | 11 | 15 | 16 | 0 | 15 |
| ItemAllocated | 836 | 852 | 834 | 850 | 834 | 0 |
| KnockedOut | 19 | 11 | 15 | 16 | 0 | 15 |
| PackingCompleted | 418 | 426 | 417 | 425 | 0 | 417 |
| PackingStarted | 418 | 426 | 417 | 425 | 0 | 417 |
| PersonalityChanged | 3,464 | 3,442 | 3,447 | 3,377 | 0 | 3,447 |
| Resilience | 468 | 505 | 481 | 463 | 0 | 481 |
| RobotCombatStarted | 155 | 156 | 158 | 153 | 0 | 158 |
| RobotDefeatCargoResolved | 101 | 116 | 104 | 113 | 0 | 104 |
| RobotDefeated | 101 | 116 | 104 | 113 | 0 | 104 |
| RobotEscaped | 54 | 40 | 54 | 40 | 0 | 54 |
| RobotParticipantJoined | 155 | 156 | 158 | 153 | 0 | 158 |
| RobotRound | 323 | 313 | 328 | 297 | 0 | 328 |
| Search | 317 | 310 | 313 | 313 | 0 | 313 |
| SearchCompleted | 168 | 167 | 167 | 170 | 0 | 167 |
| SharedExtractionCalled | 156 | 158 | 157 | 158 | 0 | 157 |
| ShieldAbsorbed | 603 | 577 | 572 | 544 | 572 | 0 |
| Travel | 776 | 774 | 778 | 775 | 0 | 778 |
| UnmitigatedDamage | 16 | 17 | 26 | 27 | 0 | 26 |
| WorldCondition | 168 | 167 | 167 | 171 | 0 | 167 |

Gameplay identity was checked independently for every trait/seed pair after
removing presentation-only `Text`/aside/thread-log suffixes and normalizing
the random free-starter weapon instance IDs. Canonical projections, factual
event logs, reward values, knockout counts and extraction counts matched for
all 12 pairs:

| Trait | Reward value, off/on | KOs, off/on | Extractions, off/on |
|---|---:|---:|---:|
| Cautious | 17,285 / 17,285 | 19 / 19 | 148 / 148 |
| Hoarder | 18,564 / 18,564 | 11 / 11 | 154 / 154 |
| Brawler | 17,777 / 17,777 | 15 / 15 | 151 / 151 |
| Gadgeteer | 20,940 / 20,940 | 16 / 16 | 152 / 152 |

## 29 priority IDs that matched no event

The IDs below are the D2 pair-cohort `PriorityNeverEligible` set. This report
adds a reason and an editorial suggestion; it does not approve or edit any
line. "Rare event" means that the required event/outcome did not occur in the
three-seed, four-trait, 24-hour solo and same-trait pair cohorts, not that it is
unreachable. No item in this list is blocked only because its kind is
shared-only, and no item in this list is blocked solely by a sign gate.

| ID | Required event kind | Reason | Suggestion |
|---|---|---|---|
| AD-B-02 | Departure | Rare event: `Departure` was not observed with its Entry Tunnel location. | Keep for rare `Departure` coverage or rewrite as slotless DutyAdmission/Deployment wording. |
| AD-C-02 | Departure | Rare event: `Departure` was not observed with its Entry Tunnel location. | Keep for rare coverage or rewrite without `{location}` for DutyAdmission/Deployment. |
| AD-G-02 | Departure | Rare event: `Departure` was not observed with its Entry Tunnel location. | Keep or move to a slotless admission/deployment line without claiming an inspection. |
| AD-H-01 | Departure | Rare event: `Departure` was not observed with its Entry Tunnel location. | Keep for rare coverage or rewrite as a slotless duty-start reaction. |
| AD-H-02 | Departure | Rare event: `Departure` was not observed with its Entry Tunnel location. | Keep or rewrite as a slotless admission/deployment reaction. |
| DL-B-03 | DeadlineExpired | Rare event: no `DeadlineExpired` event occurred. | Keep only if deadline-loss coverage is worth a rare line; otherwise drop. |
| DL-C-02 | DeadlineExpired | Rare event: no `DeadlineExpired` event occurred. | Keep for a deliberate rare pool or drop after review. |
| DL-G-01 | DeadlineExpired | Rare event: no `DeadlineExpired` event occurred. | Keep for a deliberate rare pool or drop; do not move it to a routine exit check without rewriting the loss claim. |
| DL-H-01 | DeadlineExpired | Rare event: no `DeadlineExpired` event occurred. | Keep for a deliberate rare pool or drop. |
| DN-B-04 | Downed | Missing slot: `Downed` exposes `Reason`, but the committed original text does not expose an exact `{source}`. | Replace `{source}` with `{location}` and remove the causal phrasing. |
| DN-C-02 | Downed | Missing slot: the exact downing source cannot be extracted from the committed receipt. | Rewrite around `{location}`/the downed posture without asserting cause. |
| DN-H-01 | Downed | Missing slot: the exact downing source cannot be extracted from the committed receipt. | Replace `{source}` with `{location}` or a slotless downed reaction. |
| HS-B-02 | HiddenPocketSalvaged | Rare event: owner-private pocket preservation did not occur. | Keep for KO/pocket regression coverage or move to `ItemAllocated` only after changing preservation to recovery. |
| HS-B-03 | HiddenPocketSalvaged | Rare event plus the exact Single Sock preservation gate was not observed. | Hold for a rare exact-item case or rewrite for a private `ItemAllocated` Single Sock. |
| HS-C-03 | HiddenPocketSalvaged | Rare event plus the exact Single Sock preservation gate was not observed. | Hold for a rare exact-item case or rewrite the fact to recovery and retarget to `ItemAllocated`. |
| HS-G-03 | HiddenPocketSalvaged | Rare event plus the exact Left Boot preservation gate was not observed. | Hold for a rare exact-item case or retarget with new recovery wording. |
| HS-H-02 | HiddenPocketSalvaged | Rare event: owner-private pocket preservation did not occur. | Keep for rare coverage or rewrite for `ItemAllocated` as ordinary recovery. |
| HS-H-03 | HiddenPocketSalvaged | Rare event plus the exact Vintage Comic Book preservation gate was not observed. | Hold for the rare exact-item case or retarget/rewrite to `ItemAllocated`. |
| RD-B-02 | RobotDefeated | Another reason: its exact `Roomba Prime` robot-name gate matched no observed defeat in these cohorts. | Keep for a rare Roomba defeat, retarget to an observed robot with fully changed cleaning wording, or drop. |
| RD-C-01 | RobotDefeated | Another reason: its exact `Roomba Prime` robot-name gate matched no observed defeat in these cohorts. | Keep for a rare Roomba defeat or rewrite to a generic `{robot}` line after confirming fit. |
| RV-B-01 | RecoveryStarted / RecoveryCompleted | Rare event: no recovery phase event occurred. | Keep for a targeted recovery fixture or drop; move to `Resilience` only with fact-specific wording. |
| RV-C-01 | RecoveryStarted / RecoveryCompleted | Rare event: no recovery phase event occurred. | Keep for rare coverage or rewrite as a committed `Resilience` reaction. |
| RV-G-02 | RecoveryStarted / RecoveryCompleted | Rare event: no recovery phase event occurred. | Keep for rare coverage or retarget to a factually supported recovery receipt. |
| SN-B-03 | SearchCompleted | Another reason: the exact lost-and-found empty-award outcome was not observed. | Hold behind an empty-search fixture; otherwise rewrite for an owner-private `ItemAllocated` or drop. |
| SN-C-02 | SearchCompleted | Another reason: the exact tool-cage empty-award outcome was not observed. | Hold for an exact empty-search case or rewrite/drop. |
| SN-G-03 | SearchCompleted | Another reason: the exact Staycation empty-award outcome was not observed. | Hold for an exact empty-search case or rewrite/drop. |
| SN-G-04 | SearchCompleted | Another reason: the exact tool-cage empty-award outcome was not observed. | Hold for an exact empty-search case or rewrite/drop. |
| SN-H-04 | SearchCompleted | Another reason: the exact retail-shelf empty-award outcome was not observed. | Hold for an exact empty-search case or rewrite/drop. |
| SX-C-01 | OpportunityExhausted | Missing slot: `{opportunity}` has no approved display-name mapping. | Replace it with `{location}`, make it slotless, or defer until a specific opportunity name is approved. |

## Open questions for the designer

1. Approve, revise or reject the ten proposed SI wording changes in
   [the pilot](DIARY_PILOT_LINES.md); D3 has not applied them.
2. Approve an explicit opportunity-ID display-name mapping, or keep
   `{opportunity}` ineligible.
3. Rewrite, move or drop each of the 29 no-match IDs above.
4. Confirm the future gate values implemented in the fixture contract:
   extraction outcomes, up/down personality directions and positive shield
   loss.
5. Should the production setting remain permanently present while its catalog
   stays empty, or should production expose it only after line approval?

