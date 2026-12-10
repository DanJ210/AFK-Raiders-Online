# UX-1b - Diary rhythm tuning

**Status:** implementation complete locally and stopped for designer review.
No commit or push. This slice changes presentation scheduling and visible
selection only.

## Frozen boundary

- Rules version remains `desperanza-bal-4-arm3-econ3b-v1`.
- Gameplay, simulation RNG, ownership, settlement, timing, admission and economy
  rules are unchanged.
- The same-machine baseline and UX-1b final parity reports are byte-identical at
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`.
- No authored narration catalog line changed, so all five narration fingerprints
  remain unchanged. Presentation-only `Now` lines are generated from the
  committed current activity and are not inputs to the narration fingerprint.

## Scheduler behavior

The existing presentation scheduler now has three explicit lanes:

| Lane | Visible event kinds | Release rule |
|---|---|---|
| Immediate | Knockout, extraction/raid return result, rare `ItemAllocated`, `FoundWeapon`, Handler action outcome, settlement/hidden-pocket action | Bypasses the normal queue; repeated optional asides may be suppressed, never the fact |
| Fast | Raid start, Downed, robot defeat/escape | Next slot, never earlier than 30 seconds after the prior visible entry |
| Normal | Activity start, travel, search start/outcome, consumable, extraction start, capped personality and other routine Diary candidates | One 90-150 second normal slot; chooses the highest-weight queued fact, then newest; stale rows stay in Details/technical history |

Additional rhythm rules:

- Events for the same non-null thread within 45 seconds are coalesced into one
  visible primary row; every source fact is marked released and retained in
  Technical Details.
- Different-thread lower-tier facts wait for a later slot.
- A raid silence at four minutes releases the best queued normal fact. With no
  queue, a short line is generated from the committed current `Now` thread.
- Home threads use a separate 150-second `Now` cadence; the allowed upper bound
  remains well below ten minutes.
- A Home `Now` line is withheld during the final 30 seconds before the next
  admission, so raid-start fast entries cannot inherit a sub-30-second gap.

## Twenty-four-hour seed-101 measurement

Method: one unattended Cautious Raider, seed 101, 24 simulated hours,
five-second advancement, default-off production aside pool, pacing enabled.
Visible counts come from the released private journal.

| Metric | Target | Before UX-1b | After UX-1b | Result |
|---|---:|---:|---:|---|
| Visible entries/day | — | 1,067 | 733 | Reduced 31.3% |
| Mean visible entries/hour | 25-35 | 44.46 | 30.50 | Pass |
| Median gap | 90-150 s | 15 s | 120 s | Pass |
| p90 gap | — | 300 s | 180 s | Improved |
| Gaps below 45 s | <15% | 58.26% | 11.48% | Pass |
| Longest active-raid silence | <=360 s | 300 s | 240 s | Pass |
| Longest idle-home silence | <=600 s | 625 s | 315 s | Pass |
| Priority share, UX-1b tier definition | 15-25% | 21.84% | 24.56% | Pass |
| Standalone `Arrived` diary rows | Thread only | 184 | 0 | Pass |
| `PersonalityChanged` diary rows | about 6/day max | 272 | 6 | Pass |
| Exact repeat in previous 30 | Report | 3.84% | 4.91% | Report |

The published UX-1 priority share used a broader old definition (37.1% in the
original report; 31.4% on the VOICE-2 baseline). The before/after row above
recomputes both sides with the exact Immediate/Fast definition used by UX-1b.

### Priority distribution

After UX-1b, 180 of 733 rows are Immediate/Fast:

| Lane | Count | Share | Representative kinds |
|---|---:|---:|---|
| Immediate | 64 | 8.73% | `ReturnedHome` 50, `KnockedOut` 7, `FoundWeapon` 6, duty action result 1 |
| Fast | 116 | 15.83% | `RaidAdmission` 58, `RobotDefeated` 27, `RobotEscaped` 24, `Downed` 7 |
| Normal | 553 | 75.44% | Activity, travel, search, consumable, extraction start, `Now` and capped personality |

The minimum observed gap before a Fast row was 30 seconds; no Fast row was
visible earlier than 30 seconds after its predecessor.

### Visible kind totals

| Kind | Before | After | Presentation disposition |
|---|---:|---:|---|
| `PersonalityChanged` | 272 | 6 | 25-point Greed band or resilience-tier crossings, then a rolling six/day cap |
| `Arrived` | 184 | 0 | Kept in the current activity thread; the next Diary row names the place |
| `QuietCap` | 83 | 174 | Replaced with committed `Now` facts and a 4-minute raid/150-second home trigger |
| `AreaActivityStarted` | 0 | 124 | New routine queue input |
| `Travel` | 0 | 82 | New routine queue input |
| `Search` | 0 | 82 | New routine queue input |
| `SearchCompleted` | 47 | 5 | Highest-weight queued outcome, otherwise retained in Details |
| `EncounterResolved` | 49 | 0 | Normal factual outcome remains technical; no fabricated live encounter prose |
| `ExtractionStarted` | 53 | 43 | Normal queue |
| `Extracted` | 50 | 0 | The same-timestamp `ReturnedHome` row is the visible extraction settlement |
| `ItemAllocated` | 53 | 0 | Ordinary cargo remains in search/robot thread details; rare rows remain Immediate |
| `ConsumableUsed` | 71 | 32 | Normal queue |
| `RobotDefeated` | 27 | 27 | Fast |
| `RobotEscaped` | 26 | 24 | Fast |
| `ReturnedHome` | 50 | 50 | Immediate result/end line with varied presentation text |
| `RaidAdmission` | 58 | 58 | Fast, minimum 30-second slot |

### Gap histogram

Histogram includes the start/end boundary gaps, matching the UX-1 report
method. Percentages use those boundary-inclusive gaps.

| Gap | Before count | Before share | After count | After share |
|---|---:|---:|---:|---:|
| 0-1 minute | 644 | 60.30% | 116 | 15.80% |
| 1-2 minutes | 164 | 15.36% | 232 | 31.61% |
| 2-4 minutes | 105 | 9.83% | 346 | 47.14% |
| 4-5 minutes | 39 | 3.65% | 37 | 5.04% |
| 5+ minutes | 116 | 10.86% | 3 | 0.41% |

The exact sub-45-second calculation excludes the start/end boundary:
621/1,066 before (**58.26%**) and 84/732 after (**11.48%**).

### Hourly counts

Before:

`36, 41, 41, 43, 41, 42, 45, 41, 61, 43, 48, 38, 47, 28, 40, 57, 41, 51, 43, 41, 50, 53, 42, 53`

After:

`32, 31, 31, 25, 27, 34, 31, 27, 31, 33, 32, 29, 33, 25, 31, 34, 31, 30, 30, 29, 29, 34, 34, 29`

## Visible-data cleanup

- No visible Diary row contains a raid ID, event sequence, source ID or item
  instance ID.
- `Arrived` remains a thread/technical event and no longer emits a standalone
  Diary row; activity-start, travel, search and terminal rows name the current
  place when needed.
- `PersonalityChanged` is visible only for a meaningful 25-point Greed-band or
  resilience-tier crossing, with a rolling 24-hour cap of six rows.
- Raw committed facts and raw IDs remain in Event Details.

## OIDC investigation

The three failures were test-only:

`Microsoft.IdentityModel.Validators.AadIssuerValidator` was constructed with
its default metadata manager, while the test factory replaced only the OIDC
handler's configuration manager with a static in-memory manager. The validator
therefore attempted live `common` discovery, failed offline, and rejected the
fake concrete-tenant issuer through the remote-failure handler as
`400 BadRequest`.

UX-1b injects the fake `StaticBaseConfigurationManager` into the validator only
inside the test factory. Production authentication code is unchanged. All
37 OIDC tests now pass, including the two tenant cases and the Production
sign-in/callback case that previously failed.

## Frozen narration fingerprints

| Arm | Old | New |
|---|---|---|
| Arm3Baseline | `667A2E1E3F6E383858635039A8D00A82BF1D2B129942B5D37F4B9F10D0758429` | unchanged |
| Arm4A | `366C4E26CB9E0D081CA98C5C7D08A54940FA93C117C9999C22409D8BF281B15D` | unchanged |
| Arm4B | `B89BD4A1E25CAE0BF913CB69AF4E0EE6DA342153C562B32647C4DB7157E54B04` | unchanged |
| Arm5 | `ECE55C19479D44A624342850A20A23906407F8F1DD9BD4A2388458CC2094D3F2` | unchanged |
| Arm4B + Arm5 | `8C6CDF455198CBDC9DFEB483A4B4CAAAED1653F4810BB49CF24958F1ECF46910` | unchanged |

## Verification

- Same-machine gameplay parity: before and after both hashed to
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`;
  `cmp` reported byte identity.
- Matched 24-hour committed raid event and Hub commit streams: identical.
- Twelve frozen 8-hour outcome fixtures plus narration fingerprint assertion:
  13/13 passed.
- Focused diary pacing/OIDC selection: 59/59 passed.
- Full OIDC suite: 37/37 passed.
- Web suite: 78/78; production build passed.
- SQL Server 2022 integration/crash suite: 65/65 passed.
- Full server suite: **758/758 passed**.
- `git diff --check`: **passed**.

## Stop assessment

All requested rhythm targets were reached without gameplay timing, ownership or
settlement changes. Only presentation routing/scheduling changed. The OIDC issue
was test-harness-only, so no production auth change or stop escalation was
required.
