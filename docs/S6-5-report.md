# S6-5 private event journal, cursor and reconnect

**Status:** Implemented locally and stopped for designer review. No commit,
push, migration, live database update or deployment was performed. S6-4b,
Gameplay mode changes, Raider naming, the Signal split, Google and payments
remain out of scope.

## Part A follow-ups

### S6-4 / OPS-2 status

The release documents now record S6-4 and OPS-2 as approved and deployed.
Production is explicitly configured as `Gameplay__Mode=AllowList`, and the
designer verified solo gameplay on the live site. `Off` remains the
application default; it does not describe the current live environment.

### One-active-world gate and S6-4b

The S6-4 index still permits one active world and the coordinator still has
one global active ID. Four-hour Ready-Up probes measured the same admission
results in memory and in SQL Server 2022:

| Eligible | Admitted | Max worlds | Min / median / p95-max wait | Waiting |
|---:|---:|---:|---|---:|
| 3 | 3 | 1 | 30s / 30s / 12m30s | 0 |
| 10 | 6 | 1 | 30s / 5m30s / 13m30s | 4 |
| 200 | 6 | 1 | 30s / 17m / 3h39m30s | 194 |

The local SQL samples were 8 median commands, zero full-table reloads, and
138-153 ms median material ticks at 3/10/200. The 200-Raider maximum sampled
tick was 469 ms. See
[S6-4b-concurrency-options.md](S6-4b-concurrency-options.md) for fixed-lane,
fair-pair and bounded-shard designs. The recommendation is bounded queue
shards with stable account hashing, per-shard fairness and per-world/shard
locks. S6-4b must migrate and pass 200/500 probes before gameplay expands.

### Safe live S1 workflow/tool

[live-s1-load-test.yml](../.github/workflows/live-s1-load-test.yml) is a manual,
environment-protected operator workflow. It accepts 2-500 Raiders, a 10-60
minute window, a seed and the exact `RUN_SYNTHETIC_S1_LOAD` confirmation.
[AFKRaiders.LiveS1LoadProbe](../tools/AFKRaiders.LiveS1LoadProbe/) owns a
workflow-generated `s1load-...` namespace, refuses an active real checkpoint
or wrong schema, runs only an isolated coordinator/store view and writes a
sanitized ID manifest. Normal Production stores and the 200-account cap
exclude `s1load-` rows, and a restart cannot expose them to real users.

The always-run cleanup deletes only manifest-namespace rows, verifies zero
residue and checks the real-account count. The workflow samples DTU, CPU, data
I/O and log-write percentages; the tool reports p50/p95/p99 latency and SQL
10928/10929/10936 throttling. The workflow and tool were **not run** against
the live database. Meaningful 200/500 results depend on S6-4b.

## D7/D8 implementation

### SQL journal/outbox and atomicity

`PrivateEventOutbox` is written by `SqlGameStateStore` in the same EF/SQL
transaction as Raider, inventory, balance, world and ledger changes. Each row
contains account ownership, a monotonic delivery sequence, stable source-event
ID, occurrence/expiry timestamps and a Brotli-compressed event payload.
`PrivateEventCursors` stores the account's durable last sequence and retention
floor. Unique account/sequence and account/source indexes enforce the stream
invariants.

AI enrichment updates reuse the stable source ID for client deduplication but
receive a newer delivery sequence, so a client that already advanced its
cursor still receives the updated entry. The private source remains
account-qualified.

Read projections no longer mutate the journal. SQL-backed Handler projections
do not return a full 30-day journal. Durable journal reads use the paged
outbox endpoint.

### Cursor and reconnect

`/api/dev/handler/comms` now:

1. returns a snapshot reset when the client has no cursor;
2. pages account-owned rows in strict sequence order;
3. reports a `cursor_expired` reset when `sinceSequence` is below the retained
   floor;
4. reports a snapshot reset for an impossible future cursor;
5. applies page size 1-200;
6. returns the server's replacement cursor with every reset.

The Vue client persists an account-keyed cursor in local storage, merges
updates by `sourceEventId`, and advances the cursor only after a complete page
is applied. A lost response is safe: the same page is merged idempotently and
the cursor resumes at the same point. Missed 1-minute, 1-hour and 1-day
history is paged in order. A 31-day cursor produces a snapshot reset instead
of a silent gap.

`SnapshotChanged` is the only SignalR gameplay event. It contains no gameplay
or private payload; the client refreshes its snapshot and durable journal.

### Retention and deletion

The retention service runs at startup and hourly, independently of
`RaidClock`, and deletes events older than 30 days. Deletion advances the
account's retention-floor sequence in the same cleanup transaction, so an old
client cannot mistake retained rows for a complete stream.

A soft-deleted account retains its journal during the approved 30-day recovery
grace period. Final account cleanup deletes the account, cursor and outbox in
one SQL cascade/transaction. Adversarial authenticated tests confirm another
allowed account cannot read a private source.

### Existing pre-migration history

S6-4 did not persist private journal history, so the S6-5 migration cannot
backfill rows that existed only in a prior process. It creates a zeroed
cursor for every existing SQL account. There is one explicit rule:

- no saved client cursor: establish a new snapshot and current cursor;
- a cursor saved by any future/new client that is ahead of the migrated stream:
  return `cursor_ahead_of_stream` with a snapshot reset;
- after the reset, only events committed after the migration are replayable.

This is deliberate data loss bounded to ephemeral pre-migration history, not
to committed account/Raider state.

## Growth and S1 storage

Diary pacing remains off. A fixed-seed 24-hour SQL measurement on the
S6-5 schema generated **7,929 outbox rows per Raider**:

- compressed payload: **3,874,398 bytes/day/Raider** (3.70 MiB);
- reserved table plus indexes: **10,125,312 bytes/day/Raider** (9.66 MiB);
- 30-day rows: **237,870/Raider**;
- 30-day reserved space: **289.7 MiB/Raider**.

Linear 30-day extrapolation, before other game tables, transaction log and
database working headroom:

| Raiders | Rows | Reserved journal space |
|---:|---:|---:|
| 1 | 237,870 | 0.28 GiB |
| 200 | 47,574,000 | 56.6 GiB |
| 500 | 118,935,000 | 141.5 GiB |

At the stated 250 GiB S1 database ceiling, the 200-Raider journal footprint is
about 22.6% and the 500-Raider footprint about 56.6%. No additional per-GB
journal line item is asserted: the fixed S1 provision is the cost model while
the database remains within its selected included/maximum storage boundary.
Actual Azure log I/O, DTU pressure and bill must come from the approved live
workflow after S6-4b. The S1 result is a local SQL-container byte measurement,
not a live capacity claim.

## Crash, migration and isolation evidence

- Every S6-4 admission crash phase now asserts that the active world and its
  `hub:admit` journal row are either both absent or both committed.
- Before-save and after-save faults roll back state and journal together;
  after-commit faults replay exactly one committed journal stream.
- A populated S6-4 migration test preserves an account, active checkpoint and
  recovery row while seeding the S6-5 cursor.
- Final account deletion is tested after the recovery grace; outbox/cursor rows
  are removed. Soft deletion retains them.
- Synthetic `s1load-` rows are excluded from normal Production hydration and
  account-cap calculations; a separate coordinator can use its own namespace
  without loading/counting real accounts.

## Verification matrix

Final evidence is recorded here only after the commands pass:

| Check | Result |
|---|---|
| Full server suite x3 | **741/741** in three consecutive Release runs (19m59s, 15m05s, 16m08s) |
| SQL integration/crash suite | **59/59** against SQL Server 2022 (2m35s final run) |
| Web tests | **63 passed, 9 expected skips, 0 failed** |
| Vue production build | Passed |
| EF migration/pending-model check | No model drift; S6-5 migration generated |
| Live-S1 tool build | Passed, Release |
| `git diff --check` | Passed |
| Frozen parity SHA | `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` |

No migration, deployment, live load test or Gameplay mode change is part of
this report.

The exact stable-step acceptance is complete locally: transactional SQL
journal, account cursor/reset, reconnect reads, retention, deletion, isolation,
crash atomicity, populated S6-4 migration, follow-up reports and measured
storage all have evidence. The slice is stopped for designer review; S6-4b
remains the next prerequisite before wider access.
