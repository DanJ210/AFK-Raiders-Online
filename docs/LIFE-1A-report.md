# LIFE-1A - Raid brain and unified stream

## Summary

LIFE-1A implemented the bounded raid-only decision seam from
[LIFE-1-plan.md §9.1](LIFE-1-plan.md#91-smallest-first-slice): server-owned
search, adjacent movement, exact-location encounter joining and probabilistic
extraction; 8-point stay/go hysteresis; G6 and nuke guards; the separate
default-off below-10%-health arm; and one Current Action + Diary raid stream.

The first measurement exposed a decision-eligibility defect rather than a
balance result: the existing residence beats consumed the exact ticks where
search-here was legal, so Raiders moved without performing the selected
Surveying/Checking/Rummaging search. The correction below changes no combat,
loot generation, danger, extraction formula, ownership or settlement rule.

The corrected implementation passes the deterministic, ownership and projection
guards. Its independent 24-hour option cohort has the intended shape:
**search is the largest action share and movement is far lower**. The proposed
balance
guardrails now mostly pass, but the G6-only median Credits/day remains outside
the proposed 90-110% band. The corrected below-10% arm now passes the credit
band, but its 1.14-point Medium KO-rate increase remains outside the strict
`no >5% relative increase at common tiers` interpretation for that second
experimental arm.

| Metric | Current control | G6-only | G6 + below 10% | Proposed guard | Result |
|---|---:|---:|---:|---:|---|
| Raids/day p5 / median / p95 | 36.50 / 39.75 / 44.25 | 36.00 / 39.50 / 43.50 | 35.50 / 39.25 / 42.50 | median 35.78-43.73; no p5 collapse or >10% p95 increase | Pass |
| Credits/day p5 / median / p95 | -88.75 / 92.25 / 5,281.50 | -79.00 / 74.75 / 7,037.25 | -83.00 / 94.75 / 3,905.50 | median within 90-110% or +5-10% | G6-only fails lower median by 19.0%; below-10 passes |
| KOs/24h p5 / median / p95 | 2 / 6 / 9 | 1 / 5 / 9 | 3 / 6 / 9 | no >5% relative increase at common tiers | Pass at median/common distribution |
| KOs/24-48h p5 / median / p95 | 1 / 4 / 7 | 1 / 4 / 7 | 1 / 4 / 9 | diagnostic | Medians match; below-10 widens the upper tail |
| KOs/48-96h p5 / median / p95 | 1 / 7 / 12 | 1 / 7 / 12 | 2 / 7 / 12 | diagnostic | Mature medians match; below-10 raises the lower tail |
| KOs/96h p5 / median / p95 | 6 / 17 / 25 | 6 / 16 / 25 | 8 / 17 / 25 | diagnostic | Pass for medians; below-10 raises the lower tail |
| Mean extraction age, median seconds | 956.941 | 975.857 | 971.954 | median <=1320 | Pass |
| Median extraction age, median seconds | 1,020 | 1,031 | 1,030.25 | voluntary departures retain route reserve | Pass |
| Nuke deaths, mean per Raider/96h | 0.164 | 0.000 | 0.000 | no increase and <=1.0% deployments | Pass |
| Carry-out value p5 / median / p95 | 11,828 / 14,713 / 29,818 | 11,041 / 15,070 / 33,307 | 11,057 / 15,281 / 30,207 | diagnostic | Stable; below-10 arm preserves control order of magnitude |
| KO-to-next-depart delay, median seconds | 4,330.822 | 4,349.750 | 4,357.706 | distinct from 1-hour recovery + home path | Reported |
| Absent Handler | no scripted input in all rows | same | same | no owed loss | Pass |

24-hour LIFE option/attempt observations (mean / median per Raider):

| Arm | Search here | Move adjacent | Join nearby | Begin extraction | G6 attempts / successes | Below-10 attempts / successes |
|---|---:|---:|---:|---:|---:|---:|
| G6-only | 107.58 / 108 | 102.60 / 102 | 0 / 0 | 36.66 / 37 | 97.91; 36.34 | 0 / 0 |
| G6 + below 10% | 106.11 / 106.5 | 101.07 / 102 | 0 / 0 | 35.92 / 37 | 93.38; 34.24 | 2.98; 1.35 |

Search counts are one committed search start per Raider/opportunity, deduplicated
from the three detail-only Surveying/Checking/Rummaging beat rows. Movement,
join and extraction counts are one committed action each. A Service Depot
robot encounter interrupts the selected search and is not counted as a
separate `join_nearby` decision. The common Medium-tier KO rate is 12.65% in
control, 12.16% in G6-only and 13.79% in the below-10% arm. Low-tier remains
effectively zero; High is 32.57%, 32.93% and 33.87%, respectively.

## Decision-eligibility diagnosis

The pre-fix four-seed diagnostic recorded 198 authoritative decision ticks for
seeds 101, 202, 303 and 404:

- 105 ticks occurred during a search/residence activity and correctly had no
  ready-action choice;
- 54 ticks had search legally eligible, but the forced residence branch
  diverted that tick before `ChooseReadyAction`;
- 15 eligible ready ticks selected movement instead of admitting the
  unresolved exact-location opportunity;
- 8 ticks had no exact-location opportunity, 8 were another non-ready state and
  8 were at the live robot location.

Across the 69 legal/eligible ready ticks, 54 produced no choice because of the
forced residence branch and 15 selected `move_adjacent`; none selected
`search_here`. The defect was therefore eligibility/order, not loot generation.
Unspawned loot was not materialized for variant opportunities, but the
opportunity definition and `RemainingItemCount` retained the finite draw count,
so the correction used unresolved opportunity state rather than current
materialized rows. Full per-tick rows are in
[life-1a-search-eligibility-diagnosis.csv](evidence/life-1a-search-eligibility-diagnosis.csv).

## Rules and replay

- Feature-off rules: `desperanza-bal-4-arm3-econ3b-ko1-v1`.
- Feature-on rules: `desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`.
- Old flag-off S6-1 parity hash:
  `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`
  (55,262 bytes).
- Corrected flag-on S6-1 hash:
  `B31A966CFE1BCF7107C783EAE690C1E614DA07C9C2B2CEE043382632D203B679`
  (55,536 bytes).
- The old hash remains the release-verifier target because `Life:Enabled`
  defaults off and omits LIFE fields from flag-off checkpoint/API bytes.
  The changed enabled hash is caused by route/search/extraction decisions and
  their resulting timing/settlement outcomes, not by combat or loot rules.

Focused tests cover one extraction roll per deadline, replay without reroll,
8-point hysteresis boundaries, nuke-forced exit, Downed/terminal skips,
exact-location joins, connected destinations, unique items, repeated settlement,
three-beat search admission, no movement during search, 15-minute recent-search
boundaries, unsearched-loot movement preference, one visible result line and
30-minute line recency. Ordinary and low-health exits remain probabilistic;
only the nuke hard guard directly commits extraction.

## 20-minute real Diary excerpt

Seed 101, G6-only arm, no Handler actions:

```text
10.00m RaidAdmission: I join another raid. Desperanza stamps me away with suspicious speed.
10.50m Travel: Mira "Refund" Malone launches alone in a Desperanza pod. The tunnel-to-surface trip takes 60s.
15.00m LifeDecision: I am leaving Market for Salvage Yard; waiting here has become less useful than the connected move.
18.55m EncounterResolved: I was steady enough to search Salvage Yard, and the result was Messy Circuit Bundle and Prototype Chip (Faulty).
19.00m LifeDecision: My appetite supports leaving Salvage Yard for Extraction Platform; greed prefers a change of venue.
19.50m LifeDecision: The edge from Extraction Platform to Service Depot is open, and the clock supports my move.
20.00m ActivityInterrupted: My search at Service Depot produced an interruption by Anxietick. I am not making the bag explain more than that.
20.00m RobotCombatStarted: Mira "Refund" Malone encounters Anxietick at Service Depot.
```

The tracked raw excerpt is
[life-1a-diary-seed-101.txt](evidence/life-1a-diary-seed-101.txt). It contains
the existing authored/tiered non-choice rows as well as LIFE decision rows.

## Method

- 64 matched seeds, two Raiders/seed, 96 simulated hours;
- control, G6-only and G6 + default-off below-10%-health arm;
- identical coordinator, IDs, trader and robot state per seed;
- no Handler actions (all rows report `absent_handler=true`);
- a 5-minute scheduler checkpoint sweep; `RaidSimulation.Advance` still drains
  every server-owned deadline in exact order between checkpoints;
- KO-24/KO-96, extraction age, danger, haul, delay and nuke measurements from
  committed settlement telemetry;
- independent matched 24-hour option/attempt observations alongside the
  96-hour cohort, exported separately so retained journal expiry cannot erase
  old choices;
- explicit `knockouts_24_48h` and `knockouts_48_96h` windows derived from the
  matched 48-hour checkpoint, with every cumulative 96-hour row reconciling
  as the sum of the three windows.

Raw per-Raider/seed rows:

- [life-1a-64-seed.csv](evidence/life-1a-64-seed.csv)
- [life-1a-option-distribution-24h.csv](evidence/life-1a-option-distribution-24h.csv)
- [life-1a-s61-on.md](evidence/life-1a-s61-on.md)
- [life-1a-s61-off.md](evidence/life-1a-s61-off.md)
- [life-1a-search-eligibility-diagnosis.csv](evidence/life-1a-search-eligibility-diagnosis.csv)

## UI

The raid Current Action is a server projection with map, zone, exact location,
committed action, participants, The Courtesy Flash stage and a non-interactive
five-step loop. LIFE raid rows appear in Diary/details and remain available in
the authoritative Activities & Events projection. The full 390 px and 1280 px
UI guard generated the two PR attachments:

- `current-action-390.png`
- `current-action-1280.png`

## Ruling

The result is an honest balance failure, not an implementation completion
claim. LIFE remains default off. The result no longer shows the catastrophic choice-eligibility collapse.
G6-only now preserves raids/day, median carry-out and KO distributions while
median Credits/day remains 17.7% below control. Under the proposed
90-110% credit band, that is a balance failure, so LIFE remains default off.
The below-10% arm now passes the credit band with a 94.75 median, but its
Medium KO rate rises from 12.65% to 13.79%, a 9.0% relative increase. That
remains above the strict 5% guardrail. No tuning was attempted.

ACTIVITY-KO-1 is accepted at the replay-safe 46 raids/day with at-KO
Discharge, matching KO-0b and 4.2% below the 48-raid control. `ACTIVITY-1c`
is no longer blocked on
`EXTRACT-RECIPIENT-1`, which merged through PR #59.

## Verification

- Server: the current PR-review remediation passed 127/127 focused tests and
  the full post-review `verify-change-set.mjs` Full tier with flag-off S6-1
  parity.
- Measurement: the corrected below-10% arm reran 64 matched seeds at both 24h
  and 96h; the tracked CSV files retain unchanged control/G6 rows and replace
  only the affected arm.
- UI: 36 passed, 2 intentionally skipped at both viewports; LIFE-specific
  390/1280 checks pass.
- Web production build passed.
- Focused SQL integration tests were added but cannot execute locally without
  `AFK_SQL_INTEGRATION_CONNECTION`; the effective rules-version helper is
  covered by server tests.
- `node tools\copilot\verify-change-set.mjs` passed repository hygiene, full
  server tier, the old S6-1 parity hash and UI guard. The prior web build and
  390/1280 screenshots remain valid because this correction did not change Vue
  layout.
- Read-only invariant and documentation reviewers report no remaining
  blocker/high-confidence or blocker/high mismatch.
