# DIARY PACING P1+P2 implementation and measurement report (2026-11-30)

Status: **implemented locally, default-off, uncommitted, and stopped for
designer review**. F4 diary line approval remains paused. Short Thoughts and
Part 6 remain design-only. No commit or push occurred.

## Scope and frozen contracts

Implemented:

- `DiaryVariety:PacingEnabled`, default `false`;
- per-Raider pressure, release thresholds, the three-entry/90-second burst cap,
  seeded quiet gaps, a 120-second active-thread quiet cap, and a separate
  hash-derived narration substream;
- fact-immediate journal projection with only the Raider aside paced;
- the authorized AreaDiary, ordinary `PersonalityChanged`, and Hub minute
  demotions into current-thread logs/ticks;
- the shared `ActivityThreadView` presentation model and one Handler
  `CurrentThread`, selecting exactly one raid or Hub thread;
- five effect-free Hub visits, fit-before-admission selection, place cooldowns
  per Home stay, draft lines, and admission interruption;
- one Vue thread panel with server-tick progress and mobile wrapping.

The simulator, committed raid event sequence/timestamp/payloads, gameplay RNG,
gameplay timers, decisions, items, rewards, Signal, balance, ownership,
settlement, admission, `HomeAvailableAt`, rules version and fingerprints were
not changed. `Raider's Own Outpost` occurs as the single
`RaidersOwnOutpostName` constant.

## Meaningful personality threshold

`PersonalityChanged` reaches the journal only when:

- Greed crosses a 10-point band (`old / 10 != new / 10`), or
- Mood crosses a resilience tier, where resilience is
  `floor(clamp(Mood, 0, 10) / 2)`.

All other minute-boundary changes remain committed simulation events and are
added to the active thread log. A future/unrecognized payload is conservatively
treated as meaningful and remains in the journal.

## Implementation notes

The pacing identity is derived from `diary-pacing-v1`, Raider identity,
enrollment narration seed, narration epoch, world seed and stable event/order
discriminators. Quiet and follow-up rolls use SHA-256-derived values and never
call the simulator RNG. The disabled branch does not allocate pacing state or
evaluate pressure, pacing deadlines or pacing rolls.

Material facts remain at their committed timestamp and source ID. While an
aside is pending, its journal row contains the factual text and full
`FactsText`; releasing the aside updates that same source ID. Demoted routine
events are not added to the journal, but remain in the authoritative
`RaidProjection.Events` and are copied into the active thread log when pacing
is on.

If the active thread would otherwise be silent for 120 seconds, the quiet cap
adds an owner-private presentation row by reusing an existing eligible line
from that thread. It does not invent a fact. A source-ID-based release list
keeps replay and polling deterministic.

Hub visit selection reads only committed trait/Mood/Greed/outcome/equipment
state and remaining Home time. The five activities have no gameplay callbacks:
visiting the pub, browsing a trader, tending their outpost, resting, and gear
upkeep. Their lines and completion/interruption copy are explicitly marked
`[DRAFT]`. Admission clears the visit and records the corresponding draft
interruption line.

## 24-hour measurement

Method:

- 24 hours, 5-second coordinator advancement;
- seeds 101, 202 and 303;
- Cautious, Hoarder, Brawler and Gadgeteer;
- unattended one-Raider run;
- default narration content with the D3 new pool off;
- matched pacing-off and pacing-on runs;
- journal gaps include start-to-first and last-to-24-hours gaps;
- thread coverage is sampled every 5 seconds;
- "active-thread longest silence" measures only contiguous intervals where a
  raid or Hub thread exists, including presentation releases and quiet caps.

Values below are means across the three seeds except longest values, which are
the worst seed.

### Flag-off baseline

| Trait | Journal / day | Raid / Hub | p10 / median / p90 gap | Longest silence | Thread coverage | Repeat 20 / 50 |
|---|---:|---:|---:|---:|---:|---:|
| Cautious | 7,874 | 6,937 / 937 | 0s / 3.67s / 34s | 90s | 60.00% | 1.05% / 19.17% |
| Hoarder | 7,829 | 6,877.3 / 951.7 | 0s / 4s / 35s | 90s | 59.55% | 10.17% / 27.95% |
| Brawler | 7,796.3 | 6,851.7 / 944.7 | 0s / 4s / 35s | 90s | 59.21% | 12.95% / 28.22% |
| Gadgeteer | 7,801.7 | 6,867 / 934.7 | 0s / 3.67s / 38.67s | 135s | 59.65% | 11.84% / 27.67% |

### Pacing-on result

| Trait | Journal / day | Raid / Hub | p10 / median / p90 gap | Longest silence | Active-thread longest | Thread coverage | Burst windows / reactions | Pacing releases | Quiet caps | Repeat 20 / 50 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Cautious | 5,096 | 4,308.7 / 787.3 | 0s / 0s / 60s | 360s | 120s | 98.56% | 83.3 / 137.7 | 1,824.7 | 4.0 | 52.21% / 65.93% |
| Hoarder | 5,030.7 | 4,266 / 764.7 | 0s / 0s / 60s | 405s | 120s | 82.66% | 93.0 / 149.0 | 1,651.3 | 4.0 | 59.51% / 73.07% |
| Brawler | 5,015.3 | 4,258 / 757.3 | 0s / 0s / 60s | 360s | 120s | 95.31% | 87.7 / 139.3 | 1,794.3 | 5.0 | 60.61% / 73.56% |
| Gadgeteer | 5,017.7 | 4,253.7 / 764 | 0s / 0s / 60s | 360s | 120s | 97.33% | 86.7 / 140.3 | 1,805.7 | 4.3 | 59.52% / 73.95% |

The active-thread 120-second cap passed. The global longest silence is longer
because it includes intervals with no current thread.

## Target review

- **150-400 journal entries/day:** not met. Full-journal facts remain at about
  5,000 rows/day. Pacing-visible reaction releases are 1,651-1,825/day. The
  approved pressure weights and 20-second ordinary release threshold, combined
  with the requirement not to delay or hide material facts, do not produce the
  requested volume target.
- **Uneven spacing:** partially met. The p90 moved from roughly 34-39 seconds to
  60 seconds, but the p10 and median remain zero because material events still
  form same-time factual bursts.
- **No active-thread silence over 120 seconds:** met in all 12 on runs; measured
  active-thread maximum 120 seconds.
- **Current thread for at least 85%:** Cautious, Brawler and Gadgeteer passed;
  Hoarder measured 82.66% and did not.
- **Repetition:** not met. Visible repeat-20/50 worsened under pacing because
  hidden selection still consumes the existing narration recency governor,
  leaving the presentation release stream more repetitive than the full
  baseline.

These are report-only results. No gameplay, pressure value or release parameter
was silently retuned beyond the approved proposal.

## Frozen-outcome identity

All 12 matched pairs had identical committed raid event logs, Hub activity
commits and canonical gameplay fingerprints. Seed values below are off/on:

| Trait | Reward value, seeds 101 / 202 / 303 | KOs | Extractions |
|---|---|---|---|
| Cautious | 4,707 / 4,969 / 5,632 | 7 / 11 / 5 | 50 / 45 / 50 |
| Hoarder | 5,441 / 4,332 / 5,792 | 5 / 13 / 8 | 50 / 46 / 48 |
| Brawler | 4,738 / 3,513 / 5,628 | 8 / 16 / 5 | 48 / 45 / 49 |
| Gadgeteer | 4,479 / 4,741 / 5,652 | 10 / 11 / 6 | 47 / 47 / 49 |

Hub activity source IDs, timestamps and selected payload text were also equal
off/on. Pacing changed only whether those commits became journal rows or thread
ticks.

## 30-minute seed-101 excerpts

The samples below cover 00:10-00:12 after one 10-minute Home stay. Factual
journal rows remain on the left; the one active thread is on the right.

### Cautious

| Time | Journal | Current thread |
|---|---|---|
| 00:10:00 | Hub visit interrupted; RaidAdmission; pod Travel committed. | `Travel to Market`, 0/3 ticks; "Arrival is the part the schedule mentions in smaller print." |
| 00:11:00 | `Arrived`; `Search` starts Lost-and-Found Recovery. | Search 0/1; "I consider my confidence provisional, like the flooring." The ordinary personality beat is thread-only. |
| 00:12:00 | Search completes; item allocation and packing facts remain immediate. | `Surveying`, 2/3; "I'm treating this as routine. Routine has declined to comment." AreaDiary beats remain thread-only. |

### Hoarder

| Time | Journal | Current thread |
|---|---|---|
| 00:10:00 | Hub interruption, admission and pod Travel committed. | `Travel to Market`, 0/3; shared arrival fact. |
| 00:11:00 | `Arrived`; Lost-and-Found Recovery starts. | Search 0/1; "I can justify this in writing. My handwriting is classified." |
| 00:12:00 | Search completion, allocations and packing remain immediate. | `Surveying`, 2/3; "I prefer to call it inventory ambition." |

### Brawler

| Time | Journal | Current thread |
|---|---|---|
| 00:10:00 | Hub interruption, admission and pod Travel committed. | `Travel to Market`, 0/3; shared arrival fact. |
| 00:11:00 | `Arrived`; Lost-and-Found Recovery starts. | Search 0/1; "My tactical reserve consists of forward momentum and one bandage." |
| 00:12:00 | Search completion, allocations and packing remain immediate. | `Surveying`, 2/3; "The plan is direct. The paperwork can catch up afterward." |

### Gadgeteer

| Time | Journal | Current thread |
|---|---|---|
| 00:10:00 | Hub interruption, admission and pod Travel committed. | `Travel to Market`, 0/3; shared arrival fact. |
| 00:11:00 | `Arrived`; Lost-and-Found Recovery starts. | Search 0/1; "The equipment is ready. Its instructions remain theoretical." |
| 00:12:00 | Search completion, allocations and packing remain immediate. | `Surveying`, 2/3; "This battery has been assigned three jobs and a supervisory title." |

## Verification

- Focused pacing tests: flag-off projection identity/poll stability, fixed-seed
  replay, burst cap, 120-second active-thread cap, no gameplay RNG/outcome
  drift, Hub interruption, and committed Hub/Raid event identity.
- Shared/private journal tests remain covered by the existing owner-filtered
  Comms suite; pacing changes do not broaden event participants.
- Web unit tests: 29/29, including server-tick progress that is independent of a
  changing client clock.
- Vue/Vite build: pass.
- Isolated browser check at 390x844: Hub `Resting` thread rendered outside the
  raid-only container; populated logs and boundary details wrapped with no
  horizontal overflow (`345px` client width / `345px` scroll width).
- Full 12-pair measurement command:
  `dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --pacing`.

## Review stop

This implementation is intentionally stopped for designer review because the
approved parameters and frozen factual feed do not satisfy the 150-400 volume
target, the Hoarder coverage target, or the repeat-20/50 target. A follow-up
needs a designer decision on the target's meaning (full fact rows versus paced
Raider reactions) and/or a separately authorized pacing/selection change.
