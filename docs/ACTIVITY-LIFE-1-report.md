# ACTIVITY-LIFE-1 - Continuous Raider activity lifecycle

Date: 2026-12-15

## Bounded scope

ACTIVITY-LIFE-1 keeps one server-owned current activity for every enrolled
Raider at Home or in a raid. Home visits use existing Desperanza canon, continue
while duty is paused or the Handler is absent, and transition at the committed
server timestamp. Raid admission interrupts the current visit without undoing
an already committed visit charge.

During paused duty, Last Call Canteen costs 5 credits at visit start. The coordinator verifies
funds, appends one deterministic domain-ledger transaction, records a private
receipt and persists the active thread. Insufficient funds select another
activity. Active-duty Home visits remain free, so this service cannot perturb
the frozen preparation or raid outcome baseline. The visit grants no gameplay
benefit.

Only optional Diary cadence changed:

- ordinary minimum: 120 seconds;
- quiet range: 120-180 seconds;
- Home silence cap: 180 seconds;
- hard cap: 240 seconds.

Rules version `desperanza-bal-4-arm3-econ3b-v1`, raid deadlines, ownership,
settlement, private projections and Handler action authority remain unchanged.

## Implementation evidence

- Home lifecycle no longer depends on the Diary pacing flag.
- Visit completion, successor start and interruption are coordinator commits,
  never browser timer effects.
- The durable Raider state includes the active visit identity, location,
  deadlines, logs and committed service charge.
- Existing canon locations cover Last Call Canteen, Hatch Outpost, Water
  Ration Desk, Hydroponic Arguments, Gear Weirdos and Coupon Barons.
- No new item, health, Mood, Greed, readiness, admission, gear or raid perk is
  introduced.

## Verification

Focused lifecycle validation passed **65/65**:

- `DiaryPacingTests`
- `HubErrandTests`
- `HubResidenceTests`

The new cases cover polling idempotency, exact-once Canteen charging, no debt,
admission interruption, durable restart, same-thread restore and the
pacing-disabled authoritative activity path.

The 12 fixed-seed 24-hour measurement cases cover Cautious, Hoarder, Gadgeteer
and Brawler with seeds 101, 202 and 303. They observed no activity gap greater
than the 30-second scheduler pulse, Home visit durations within 2-8 minutes,
unique Canteen receipts and no negative balances.

The Full server tier and all twelve frozen eight-hour gameplay fingerprints
passed. The exact S6-1 parity hash and gameplay cohort totals are unchanged.
The production web build passed. Playwright passed **28 UI surface checks with
2 expected project skips**. `node tools\copilot\verify-change-set.mjs` passed
the Full server tier and exact S6-1 parity guard.

Browser presentation uses the existing `Now` projection; no second client-side
simulation or timer authority was added.

## Limitations

The 5-credit visit is an experimental economy exposure, not certified balance.
Its receipt remains owner-private and does not affect preparation reserve or
purchase scoring. Live 24-hour economy behavior should remain an observation
point; this slice does not retune preparation or Canteen frequency.
