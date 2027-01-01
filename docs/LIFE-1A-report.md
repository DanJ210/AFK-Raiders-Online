# LIFE-1A - Raid brain and unified stream

## Summary

LIFE-1A implemented the bounded raid-only decision seam from
[LIFE-1-plan.md §9.1](LIFE-1-plan.md#91-smallest-first-slice): server-owned
search, adjacent movement, exact-location encounter joining and probabilistic
extraction; 8-point stay/go hysteresis; G6 and nuke guards; the separate
default-off below-10%-health arm; and one Current Action + Diary raid stream.

The implementation passes deterministic, ownership and projection guards, but
**both enabled balance arms fail the proposed activity/throughput guardrails**.
No tuning was attempted outside the plan.

| Metric | Current control | G6-only | G6 + below 10% | Proposed guard | Result |
|---|---:|---:|---:|---:|---|
| Raids/day p5 / median / p95 | 36.50 / 39.75 / 44.25 | 24.75 / 26.25 / 28.00 | 24.75 / 26.25 / 28.25 | median 35.78-43.73; no p5 collapse or >10% p95 increase | Fail |
| Credits/day p5 / median / p95 | -88.75 / 92.25 / 5281.50 | -132.50 / -129.00 / -91.00 | -132.50 / -128.75 / -87.75 | median within 90-110% or +5-10% | Fail |
| KOs/24h p5 / median / p95 | 2 / 6 / 9 | 11 / 14 / 16 | 11 / 14 / 16 | no >5% relative increase at common tiers | Fail |
| KOs/96h p5 / median / p95 | 6 / 17 / 25 | 47 / 51 / 54 | 46 / 51 / 54 | diagnostic | Fail |
| Mean extraction age, median seconds | 956.94 | 1068.26 | 1067.05 | median <=1320 | Pass |
| Median extraction age, median seconds | 1020.00 | 1058.00 | 1058.00 | voluntary departures retain route reserve | Pass on age; replay/guard tests pass |
| Nuke deaths, mean per Raider/96h | 0.164 | 0.000 | 0.000 | no increase and <=1.0% deployments | Pass |
| Carry-out value p5 / median / p95 | 11,828 / 14,712.5 / 29,818 | 0 / 147 / 439 | 0 / 154 / 538 | diagnostic | Fail alongside throughput |
| KO-to-next-depart delay, median seconds | 4330.82 | 4306.25 | 4306.28 | distinct from 1-hour recovery + home path | Reported |
| Absent Handler | no scripted input in all rows | same | same | no owed loss | Pass |

24-hour LIFE option/attempt observations (mean / median per Raider):

| Arm | Search here | Move adjacent | Join nearby | Begin extraction | G6 attempts / successes | Below-10 attempts / successes |
|---|---:|---:|---:|---:|---:|---:|
| G6-only | 0.55 / 0 | 76.79 / 75 | 0.01 / 0 | 13.07 / 13 | 32.21 / 30; 12.73 / 12 | 0 / 0 |
| G6 + below 10% | 0.53 / 0 | 76.58 / 75 | 0.01 / 0 | 13.05 / 13 | 32.12 / 30; 12.69 / 12 | 0.08 / 0; 0.03 / 0 |

The common Medium-tier KO rate rose from 12.65% in control to 87.20% in
G6-only. Below 10% did not materially alter the failed G6-only outcome, while
eliminating the sampled nuke deaths. High-tier admissions disappeared from the
enabled arms under the existing recurring-recovery/readiness behavior, so the
report does not claim a High survival improvement; it reports the loss of
High-tier coverage as part of the throughput failure.

## Rules and replay

- Feature-off rules: `desperanza-bal-4-arm3-econ3b-ko1-v1`.
- Feature-on rules: `desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`.
- Old S6-1 parity hash:
  `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`
  (55,262 bytes).
- New flag-on S6-1 hash:
  `DBAE17F19D59CA58AF1EFBDF698F6D6604CF751D3C367FA154296922BB628CE5`
  (41,573 bytes).
- The old hash remains the release-verifier target because `Life:Enabled`
  defaults off and omits LIFE fields from flag-off checkpoint/API bytes.
  The changed enabled hash is caused by route/search/extraction decisions and
  their resulting timing/settlement outcomes, not by combat or loot rules.

Focused tests cover one extraction roll per deadline, replay without reroll,
8-point hysteresis boundaries, nuke-forced exit, Downed/terminal skips,
exact-location joins, connected destinations, unique items, repeated settlement
and Home/A&E retirement. Ordinary and low-health exits remain probabilistic;
only the nuke hard guard directly commits extraction.

## 20-minute real Diary excerpt

Seed 101, G6-only arm, no Handler actions:

```text
10.00m RaidAdmission: I join another raid. Desperanza stamps me away with suspicious speed.
10.50m LifeDecision: My condition is good enough for the short route; I am not asking the long route for references.
11.50m AreaActivityStarted: I begin surveying the approach and exit markings at Market.
14.00m AreaActivityStarted: I begin rummaging through empty fittings for route clues at Market.
15.50m LifeDecision: This edge is open and the clock still supports it, so I am taking the adjacent route.
15.50m Travel: I leave Market for Salvage Yard. ETA 8s.
18.50m AreaActivityStarted: I begin rummaging through empty fittings for route clues at Salvage Yard.
19.50m LifeDecision: My condition is good enough for the short route; I am not asking the long route for references.
20.00m AreaActivityStarted: I begin surveying the approach and exit markings at Market.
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
- option/attempt observations from the dedicated 24-hour checkpoint export so
  retained journal expiry cannot erase old choices.

Raw per-Raider/seed rows:

- [life-1a-64-seed.csv](evidence/life-1a-64-seed.csv)
- [life-1a-option-distribution-24h.csv](evidence/life-1a-option-distribution-24h.csv)
- [life-1a-s61-on.md](evidence/life-1a-s61-on.md)
- [life-1a-s61-off.md](evidence/life-1a-s61-off.md)

## UI

The raid Current Action is a server projection with map, zone, exact location,
committed action, participants, The Courtesy Flash stage and a non-interactive
five-step loop. LIFE raid rows stay in Diary/details; Activities & Events retains
only non-raid entries. The full 390 px and 1280 px UI guard generated the two PR
attachments:

- `current-action-390.png`
- `current-action-1280.png`

## Ruling

The result is an honest balance failure, not an implementation completion
claim. LIFE remains default off. The implementation evidence is suitable for
designer review, but enabled balance should not be accepted or shipped from
this slice. A later approved tuning slice would need new targets and one-lever
measurements; no such tuning is included here.

ACTIVITY-KO-1 is accepted at 41 raids/day with at-KO Discharge, 15% below the
48-raid control. `ACTIVITY-1c` is no longer blocked on
`EXTRACT-RECIPIENT-1`, which merged through PR #59.

## Verification

- Server: 986/986 passed.
- UI: 36 passed, 2 intentionally skipped at both viewports; LIFE-specific
  390/1280 checks pass.
- Web production build passed.
- `node tools\copilot\verify-change-set.mjs` passed repository hygiene, full
  server tier, the old S6-1 parity hash, UI guard and web build.
