# S6-1 storage interfaces and in-memory parity

**Status:** Implemented locally, PR review feedback addressed and stopped
uncommitted for re-review.

**Scope:** S6-1 only. This slice introduces persistence boundaries and an
in-memory implementation. It does not add a database, authentication,
schema, package, infrastructure or gameplay behavior.

## Implemented

- Added named store interfaces for:
  - accounts and provider identities;
  - Raider state;
  - active/shared world state;
  - trader/shared stock;
  - inventory, stash, equipment and shields;
  - coins, free Signal and future banked Signal;
  - the domain transaction ledger;
  - idempotent Handler request receipts;
  - the private event journal and cursor.
- Added `InMemoryGameStateStore`, including rollback checkpoints for account,
  inventory, balance, ledger, receipt, journal and state-repository changes.
  Transactional Raider, world and stock aggregates expose mutable-state
  checkpoints, so rollback restores existing values in place rather than only
  repository membership.
- Refactored `RaidCoordinator` so its authoritative dictionaries and
  collections are owned by those interfaces rather than by private coordinator
  fields. `HandlerState` now exposes inventory and balance façades backed by
  the stores.
- Added explicit unit-of-work boundaries for enrollment, duty/Ready Up,
  support actions, pocket designation, admissions, due autonomous economy
  errands and settlement. No-op 5-second ticks do not allocate a rollback
  snapshot.
- Replaced the coordinator's in-memory idempotency sets/dictionaries with
  durable-contract request receipts and ledger transaction IDs.
- Moved private journal append/update/page behavior behind the event store.
  `sourceEventId` updates remain idempotent and the cursor remains monotonic.
  Rollback preserves both prior entry values and appended-entry boundaries.
- Ready Up scheduler advancement commits before the command transaction opens.
  Support and Hidden Pocket checkpoints include mutable Raider and world
  state. The domain ledger keeps an entry-ID hash index and rebuilds it from
  the restored ordered stream.
- Added separate `FreeSignal` and `BankedSignal` values. Spending consumes free
  Signal first; banked Signal is always zero in S6-1 and there is no purchase
  or payment path.
- No SQL, EF Core, database package, cookie, auth middleware, configuration or
  infrastructure file was added.

## Transaction boundaries

| Transition | Boundary |
|---|---|
| Handler enrollment/account creation | One unit of work around identity, inventory/balance initialization, journal seed and initial preparation |
| Duty/Ready Up | One unit of work; request retry receives the stored receipt/current authoritative projection without another effect |
| Support Signal action | One unit of work for idempotency receipt, Signal debit, pending nudge and private journal |
| Hidden Pocket designation | One unit of work for receipt, simulation command and journal |
| Autonomous world creation/close | One unit of work for active-world registration/removal and close journal |
| Autonomous admission | One unit of work for staged-supply custody, world participation, pending-nudge expiry/refund and admission journal |
| Due economy errand | One unit of work per due Handler commit |
| Raid settlement | One unit of work per Raider for terminal detection, item/equipment custody, stash/coins, statistics, receipt and journal |

The in-memory unit of work uses rollback checkpoints and restores committed
store facets if a transition throws. PostgreSQL transaction mapping remains
S6-3/S6-4 work.

## Frozen-rule evidence

- `RaidSimulation.RulesVersion` remains
  `desperanza-bal-4-arm3-econ3b-v1`.
- Served experiment arm remains `Arm3Baseline`.
- ECON-3b Signal starts at 3, regenerates once per 60 minutes, caps at 9, and
  Spend/Save costs 3. The reserve shift remains ±20 percentage points.
- Diary selection/pacing configuration was not changed.
- No compatibility fingerprint, rules fixture, catalog, client gameplay rule
  or content path changed.
- Temptrest, once-per-raid wear, unique ownership, settlement, extraction/KO,
  pocket, no-PvP/theft and autonomous economy rules remain unchanged.
- The 24h representative parity matrix is byte-identical for seeds 1-8,
  two Raiders/seed, served Arm 3 and all four policies (None, Spend, Save,
  Alternate). SHA-256 before and after:

  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`

## Tests

New reusable contract tests live in
[GameStateStoreContractTests.cs](../tests/AFKRaiders.Server.Tests/GameStateStoreContractTests.cs)
and are structured so a future PostgreSQL store can inherit the same contract:

- account/provider uniqueness and state lookup;
- Raider/world/shared-stock round trip;
- inventory, stash, coin, free/banked Signal and ledger round trip;
- stable request-receipt replay;
- private-event source-ID upsert and cursor paging;
- free Signal before banked Signal;
- rollback leaving no account, world, stock, balance, inventory, receipt,
  ledger or event residue;
- rollback of existing mutable Raider/world/stock aggregates;
- rollback of `RaidSimulation` admission and support-action effects;
- rollback of updates to existing private-event entries;
- Ready Up scheduler admission surviving a rejected command.

The existing ECON-3 suite verifies duplicate `requestId` replay through
`RaidCoordinator`, including a changed action on retry and insufficient-Signal
retries.

### Results

> Supersession note (2026-12-13): this report's
> `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` value
> is the pre-COMBAT-ATTACK-1A report hash. Designer-approved current S6-1
> gameplay parity is
> `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`
> (55,767 bytes). COMBAT-ATTACK-1A changed only `KnockOutCause` strings;
> no gameplay outcomes changed.s

- PR review rollback hardening (2026-12-04): focused storage/coordinator
  coverage passed 34/34; the full server suite passed 678/678; the
  deployment-gate regression passed 1/1 with two expected Windows skips;
  `npm run build` and `git diff --check` passed.
- Store contracts plus ECON-3 focused suite: 15/15.
- ReadyUp retry regression check: passed after preserving its existing “return
  current authoritative projection” behavior.
- Full server run excluding only the known load-sensitive inference test:
  all remaining tests passed in **188.208 seconds**, including the complete
  attended/unattended G6 cohort that had intermittently failed on
  `HandlerActionPending` earlier.
- Exact full server command: one load-sensitive failure,
  `CommsAndPacingTests.DeadlineWhileWaitingForModelDoesNotStartInferenceOrReleaseUnownedGate`,
  in **228.213 seconds**. The same test passed in isolation in 121ms. The
  attended/unattended G6 cohort did not fail in this final run.
- Web tests: 31/31.
- `npm run build`: passed.
- `git diff --check`: passed.
- Representative 8-seed/four-policy output: passed byte-for-byte.
- S6-1 added no fingerprint failure. All tests except the one known
  load-sensitive inference test ran in the broad server pass; that test
  passed in isolation.

## Performance

The untouched baseline full command completed in 126.904 seconds because the
attended G6 test aborted early at `HandlerActionPending`. The final exact full
command took 228.213 seconds and failed only at the known concurrent
inference timing test. The raw command therefore exceeds 10%, but it is not an
apples-to-apples gameplay regression: the final attended G6 case runs to
completion and the baseline did not.

The broader pre-change/follow-up run used to isolate storage overhead excluded
the original G6 baseline failure; it completed in 130.501 seconds versus the
126.904-second baseline command, **2.8% above** and inside the 10% gate. The
final 188.208-second run additionally includes the now-complete attended G6
workload.

Standalone 24h seed-1 no-Signal cohort, with the same one-hour warm-up:

| Build | Samples (ms) | Median | Range |
|---|---:|---:|---:|
| Unchanged HEAD | 10,731 / 5,263 / 4,518 | 5,263 | 4,518-10,731 |
| S6-1 | 3,551 / 3,311 / 3,793 | 3,551 | 3,311-3,793 |

Median is about **32.5% faster** after moving unit-of-work creation from
no-op 5-second ticks to material admission/errand/settlement transitions.
Single-host timings are operationally noisy; the byte-identical output is the
correctness gate.

## Files

- [GameStateStores.cs](../server/AFKRaiders.Server/Domain/GameStateStores.cs)
- [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs)
- [HomeStash.cs](../server/AFKRaiders.Server/Domain/HomeStash.cs)
- [GameStateStoreContractTests.cs](../tests/AFKRaiders.Server.Tests/GameStateStoreContractTests.cs)
- [StorageTransactionIntegrationTests.cs](../tests/AFKRaiders.Server.Tests/StorageTransactionIntegrationTests.cs)
- [BalanceMeasurementTests.cs](../tests/AFKRaiders.Server.Tests/BalanceMeasurementTests.cs)
- [S6_DECISION_PACK.md](S6_DECISION_PACK.md)

## Limitations and open work

- `RaidSimulation` and transient scheduler objects are still process-live.
  S6-1 creates transaction boundaries; durable world snapshots and leases are
  S6-3/S6-4.
- Before the 2026-12-04 re-run, one concurrent full-suite attempt failed the
  documented load-sensitive inference cancellation test; it passed in
  isolation. The earlier attended G6 `HandlerActionPending` race passed in
  isolation and in the final all-but-one run. No unrelated production or test
  behavior was changed to suppress either result.
- The later 2026-12-04 full server rerun passed 678/678 after rollback
  hardening.
- The earlier performance sample predates deep rollback hardening and should
  be repeated before it is treated as evidence for the final S6-1 patch.
- No provider sign-in, database, migrations, durable restart, external
  connection or infrastructure is implemented.
- The in-memory journal-retention rule is still a contract only; durable 30-day
  retention belongs to S6-3/S6-5.

## Review gate

Designer review should accept or revise:

1. the named repository/unit-of-work boundary;
2. the in-memory domain-ledger/request/journal model;
3. transition-level commit points;
4. the reusable contract and fault-injection transaction tests;
5. whether the known unrelated load-sensitive full-suite test should be fixed
   in a separate test-maintenance slice.

Stop here. Do not begin S6-2, add PostgreSQL packages, change auth, commit or
push without explicit approval.
