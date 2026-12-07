# S6-4 durable ledger, settlement and raid checkpoints

**Status:** Implemented locally and verified; stopped uncommitted for designer
review. No commit, push, migration or deployment was performed. Production
gameplay remains OFF.

## Approved dependency and live verification

S6-3 was designer-approved and deployed to Azure SQL Database Standard S1 on
2026-12-06. The protected migration, image deployment and Production smoke
checks passed. The deployed Production health metadata reported SQL Server
persistence, Microsoft enabled, Development sign-in disabled and gameplay
disabled. The live Microsoft account survived a Container App restart, proving
the deployed durable account/Raider path.

## Frozen scope

This slice preserves:

- served Arm 3 and rules version `desperanza-bal-4-arm3-econ3b-v1`;
- ECON-3b values and the in-memory balance harness;
- gameplay rules, diary pacing off and the current one-replica topology;
- two Raiders per world and the 200-Raider Production cap;
- no payments, no Google provider and no private event cursor;
- no Raider naming, Signal pool split or Production gameplay enablement.

S6-5 remains responsible for the private journal/outbox/cursor. S6-7 remains
responsible for Raider naming.

## Implemented

### Durable append-only domain ledger

The SQL schema now has:

- `DomainTransactions`, keyed by immutable transaction ID;
- `DomainLedgerEntries`, keyed by immutable entry ID, with coin, free Signal,
  banked Signal and item-instance deltas;
- `RaidSettlementReceipts`, with unique settlement ID and one unique
  `(RaidId, RaiderId)` pair;
- keyed indexes for Raider time, transaction and item-instance reads.

The SQL commit materializes deterministic entries for changed coin/Signal
balances, owned equipment condition, item custody and stash/supply movement.
World-item transitions also emit durable custody entries. The snapshot update,
ledger insert and settlement receipt are in one EF Core transaction. SQL
primary/unique constraints enforce entry and settlement uniqueness; coordinator
code does not supply the only guard. Entry and transaction IDs are Raider-
qualified where their source stream would otherwise collide. One-item
transactions index the actual item; multi-item batches index the Raider or an
explicit batch identity. SQL commits persist only entries appended since the
transaction checkpoint rather than rescanning committed ledger history.

The in-memory store and balance harness remain unchanged by database-generated
ledger records. Ledger rows survive restart and SQL account cleanup/reset does
not reinterpret prior ledger entries as mutable snapshot state.

### Durable active-world checkpoints

`WorldCheckpoints` stores the authoritative raid seed, start/deadline context,
rules version, balance arm, constructor inputs, serialized simulation state,
revision and active marker. A filtered unique index permits only one active
world.

Material world advancement, admission, terminal Downed/KO/extraction and final
settlement are committed through explicit coordinator transactions. Admission
now creates a world and admits the eligible batch in one transaction, so a
restart can never inherit an empty committed world. The active world's
checkpoint is updated before a terminal settlement is attempted.

On restart, valid in-flight checkpoints are restored, then due transitions
through the current recovery time complete deterministically. Recovery does not
schedule future offline raids or process unrelated Home errands. A completed
world is settled and closed under the same IDs and unique receipts as an
uninterrupted run.

The S6-3 void policy remains only for a missing, corrupt or unreadable
checkpoint. Complete item identities, opportunity IDs, ownership and loss flags
are included in the checkpoint rather than restoring flags by array index.
Structural validation rejects invalid item identity/opportunity mappings and
missing opportunity state. Knockout commits the forfeited world-item loss
state while hidden-pocket salvage remains extracted.

Each active recovery marker also contains the exact pre-admission Raider,
inventory and balance snapshots. Corrupt checkpoint rows are removed while the
affected Raider is atomically restored from those snapshots and receives a
`RestartRaidCheckpointFallback` event. Private journal mutations participate in
the same rollback checkpoint as world advancement.

### SQL hot path

`SqlGameStateStore` no longer executes table-wide `SELECT` reloads during an
admission or settlement transaction. Each facet derives changed keys from the
in-process aggregate, then reads and writes only those Raider, account,
receipt, stock or world rows. The existing global store lock remains a single
bounded metadata row; aggregate rowversions remain the stale-write guard.

The load probe now records first material tick, median/max material ticks,
no-op polling ticks, SQL command counts and full-table reload counts.

## Crash evidence

SQL-container fault injection exercised every explicit commit phase for
admission, mid-raid checkpoint and settlement:

1. before opening the database transaction;
2. after opening it;
3. after the aggregate lock;
4. before `SaveChanges`;
5. after `SaveChanges` but before commit;
6. after database commit.

Before-commit failures leave no partial rows and retry safely. After-commit
faults keep the live in-memory unit aligned with SQL instead of leaving a
permanently stale rowversion cache. Mid-raid and settlement recovery produce
the same normalized end state as uninterrupted runs with the same seed. Each
settlement has exactly one ledger-start row and one SQL settlement receipt.
The outage test completes the last committed raid without starting a new raid.

## Load probe

Local SQL Server 2022 container, one application coordinator, two-Raider
worlds, five 30-second material ticks plus five same-time no-op pulses:

| Raiders | First material tick | Material median | Material max | No-op median | No-op max | Median/full-reload max |
|---:|---:|---:|---:|---:|---:|---:|
| 2 | 255.35 ms | 48.19 ms | 255.35 ms | 0.16 ms | 0.28 ms | 4 commands / 0 |
| 50 | 98.97 ms | 71.81 ms | 148.57 ms | 0.48 ms | 1.49 ms | 8 commands / 0 |
| 200 | 77.66 ms | 77.66 ms | 241.29 ms | 0.93 ms | 2.06 ms | 8 commands / 0 |
| 500 | 79.79 ms | 81.79 ms | 353.50 ms | 3.40 ms | 19.95 ms | 8 commands / 0 |

The 500-Raider first admission burst is 79.79 ms, below the 2-second target.
The worst sampled material tick at 500 is 353.50 ms. Every sampled population and
tick reported zero table-wide reloads. No-op timer behavior remains database-
free and unchanged in shape.

## Azure SQL S1 estimate

These are local-container timings, not an Azure DTU benchmark. The 500-Raider
first burst consumes about 4% of the 2-second latency budget; even the sampled
worst tick consumes about 18%, leaving roughly 1.65 seconds of combined
Azure/network/DTU overhead before the threshold (about 5.7 times the sampled
worst-case application/database latency).

That gives Standard S1 (20 DTU) a plausible alpha margin for this one-replica,
two-Raider-world workload: at most 21 measured SQL commands on the worst 500
Raider material sample, with only affected keys read. S1 DTU utilization,
network latency, burst throttling, log IO and ledger growth were not measured
against the live database in this slice, so this is not a tier guarantee. A
live 500-Raider S1 run remains required before enabling gameplay; scale to S2
if DTU consumption consumes the latency margin or causes throttling. No
5,000-Raider capacity claim is made.

## Verification

- [x] Final Release server suite: **727/727** in three consecutive runs
      (7m20s, 6m42s, 6m53s).
- [x] SQL Server-container contract/integration/crash suite: **51/51**.
- [x] Post-review server and SQL rerun: **728/728** server tests and **54/54**
      SQL integration tests; the 12 frozen parity fingerprints passed.
- [x] Every admission/checkpoint/settlement commit phase faulted and recovered.
- [x] SQL load probe: 2/50/200/500, first 500 admission 79.79 ms, zero
      table-wide hot-path reloads.
- [x] Web suite: **46 passed, 9 skipped, 0 failed**; Vue/Vite production build
      passed.
- [x] EF pending-model check: no drift.
- [x] EF migration bundle built successfully.
- [x] `git diff --check` passed.
- [x] Eight-seed, 24-hour, four-policy in-memory parity SHA-256:
      `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.

## Readiness and stop point

Evidence supports designer review of local S6-4 correctness and alpha S1
capacity suitability. It does **not** authorize applying the S6-4 migration,
releasing an image, enabling Production gameplay or changing a replica count.
The live deployed database remains the S6-3 schema until the protected
migration is separately approved.

Designer review should decide:

1. whether deterministic immediate completion through the server-time recovery
   boundary is accepted for in-flight raids;
2. whether the documented corrupt-checkpoint void fallback is acceptable;
3. whether the local 500-Raider S1 estimate is sufficient to authorize the
   protected live migration/load test.

No private journal cursor, naming flow, Signal purchase/split, payment path or
Google provider was changed.
