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

- Home lifecycle no longer depends on the Diary pacing flag. Missing or expired
  threads, due minute receipts and readiness now schedule durable Home work
  with or without pacing enabled.
- Visit completion, successor start and interruption are coordinator commits,
  never browser timer effects. Unpaced interruptions retain a private Details
  receipt without adding a paced Comms row.
- Paid visits are eligible only after current-visit preparation is complete,
  with no pending errands, and while the account remains gameplay-authorized.
  The charge, ledger marker, active thread, Raider state and private receipt
  share one rollback boundary.
- Paused Home life uses a renewable activity horizon and resets place rotation
  independently of the admission deadline. Activity-commit history is bounded
  to 200 entries at runtime and across durable capture/restore.
- The durable Raider state includes the active visit identity, location,
  deadlines, logs and committed service charge.
- Lifecycle completions and service charges have explicit server/client event
  registration; the owner-private charge is projected into Activities & Events.
- Existing canon locations cover Last Call Canteen, Hatch Outpost, Water
  Ration Desk, Hydroponic Arguments, Gear Weirdos and Coupon Barons.
- No new item, health, Mood, Greed, readiness, admission, gear or raid perk is
  introduced.

## Verification

Initial focused lifecycle validation passed **65/65** across `DiaryPacingTests`,
`HubErrandTests` and `HubResidenceTests`.

Post-review validation on 2026-12-16 passed **58/58** pacing/lifecycle tests,
**16/16** Hub errand/residence tests and **53/53** diary variety/fingerprint
tests. The added coverage verifies post-charge rollback and exact-once retry,
preparation and access gating, private unpaced interruption facts, paused-window
renewal and place rotation, owner-private charge routing, durable same-thread
restore, bounded 200-entry history and trailing-gap accounting.

The 12 active-duty fixed-seed 24-hour cases cover Cautious, Hoarder, Gadgeteer
and Brawler with seeds 101, 202 and 303. A separate four-trait paused-duty
24-hour matrix requires unique 5-credit Canteen receipts and verifies the exact
balance delta. Both matrices observe no activity gap greater than the
30-second scheduler pulse and Home visit durations within 2-8 minutes.

The post-review Full changed-set run passed **892/892 server tests** and the
exact S6-1 parity hash. Its verifier-driven UI phase timed out on four 90-second
fixture cases under completed Full-suite load; a build-only verifier retry had
one UI timeout. The exact same isolated UI command then passed **28 tests with
2 expected skips**. The production web build passed. All twelve frozen eight-hour
gameplay fingerprints and the narration-compatibility fingerprints remain
unchanged; the remaining evidence gap is verifier-only UI capture flakiness,
not a reproduced UI assertion failure.

Browser presentation uses the existing `Now` projection; no second client-side
simulation or timer authority was added.

## Limitations

The 5-credit visit is an experimental economy exposure, not certified balance.
Its receipt remains owner-private and does not affect preparation reserve or
purchase scoring. Live 24-hour economy behavior should remain an observation
point; this slice does not retune preparation or Canteen frequency.
