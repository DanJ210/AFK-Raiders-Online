# S6-4b multi-world concurrency options

**Status:** Measurement and design only. No multi-world implementation is part
of S6-5. Production remains at `Gameplay__Mode=AllowList` for the designer
account only. `RaidSimulation.MaxRaiders` stays frozen at **2**.

## Measured S6-4 gate

The S6-4 filtered unique index on `WorldCheckpoints.IsActive = 1` and the one
`ActiveAutonomousRaidId` permit one active world for the whole database. A
two-Raider world therefore limits the server to at most two simultaneous
Raiders.

The Ready-Up queue probe was run for a fixed four-hour simulated window after
every eligible Raider was queued. The in-memory and isolated SQL Server 2022
container runs produced the same admissions and waits:

| Eligible Raiders | Admitted | Max concurrent worlds | Min wait | Median wait | p95 / max wait | Still waiting |
|---:|---:|---:|---:|---:|---:|---:|
| 3 | 3 | 1 | 30s | 30s | 12m30s | 0 |
| 10 | 6 | 1 | 30s | 5m30s | 13m30s | 4 |
| 200 | 6 | 1 | 30s | 17m | 3h39m30s | 194 |

The current admission eligibility has no first-time queue-age priority.
Returning Raiders can recycle ahead of Raiders that have never entered, so
linear estimates such as 200 / 2 x the 22-minute deadline are invalid.

SQL measurement for the first five material/no-op pulses: 8 median SQL
commands, zero full-table reloads, 138-153 ms median material tick at 3/10/200,
469 ms maximum at 200, and 0.65-1.59 ms no-op median. These are local-container
latencies, not Azure S1 DTU measurements.

## Option A - fixed world lanes

Add `WorldLaneId` to each checkpoint and keep one active world per lane. A
filtered unique index on `(WorldLaneId)` for `IsActive = 1` replaces the
global boolean index. A rowversioned `WorldLane` row stores lane status and is
locked with `UPDLOCK, ROWLOCK`; coordinator admission chooses from an ordered
set of lanes. Set 100 lanes for 200 Raiders and 250 for 500.

**Lock model.** The current coordinator `gate` still serializes admission and
all world ticks, and the S6-4 `StoreMetadata` row remains a global SQL lock for
each commit. Lanes create logical parallel capacity, not parallel execution.
The implementation would need short per-lane critical sections; leaving the
global locks untouched makes this option a concurrency-capacity fix only.

**Checkpoint/recovery.** Checkpoints already contain complete state. Recovery
loads all active lanes and must advance/settle them in stable lane/raid order.
Corrupt fallback remains per Raider. A migration backfills every existing
checkpoint into lane 1, preserving the existing single active row.

**Admission fairness.** Lanes alone do not provide fairness. Add a
first-eligible monotonic queue position and never sort returning and
first-time Raiders differently. Otherwise the measured starvation persists.

**Load-probe expectation.** At 200, the probe should observe up to 100 worlds
and admit every eligible Raider in the first admission pulse if stock and
preparation are ready. At 500, it should observe up to 250. Wall-clock tick
latency is the risk: 100/250 checkpoints must complete inside the pulse
budget under one coordinator and one global SQL metadata lock. This option
requires p95/p99 tick evidence at both sizes.

**Risk.** Small schema delta and clear recovery, but a fixed lane count is
operational tuning, and the existing global locks can hide the schema fix
behind a single-process bottleneck. Uneven lane occupancy needs explicit
rebalance policy.

## Option B - durable fair pair queue and dynamic worlds

Add durable queue entries with an account/Raider ID, monotonic
`QueuedSequence`, readiness time and status. Admission locks a queue head with
`UPDLOCK, ROWLOCK`, atomically claims the next two eligible Raiders, creates a
world-membership row for each and inserts the active checkpoint. Remove the
global filtered active index; enforce no more than two active membership rows
per world in a checked transactional insert/procedure. A global queue is the
fairness authority; admission can still open many worlds from it.

**Lock model.** Queue-head claiming is serialized briefly to preserve fair
pairing. World state thereafter uses a world rowversion plus
`UPDLOCK, ROWLOCK`; the current global coordinator and `StoreMetadata` locks
must be narrowed or removed from the world commit path. Shared trader stock
retains a separately keyed lock. One replica remains, but world writes are not
all one lock scope.

**Checkpoint/recovery.** Queue claim, world row, memberships and initial
checkpoint commit together. Recovery first reconciles an existing membership
with its checkpoint, then advances active worlds. Orphan queue claims receive
an explicit resumable status; the worker must never pair the same Raider
twice.

**Admission fairness.** Strongest model: strict queue sequence, with pairs
formed in deterministic order after readiness. A returning Raider receives a
new sequence and cannot jump a never-admitted Raider. The only permitted
exception is an unpairable gate state, recorded as an explicit skip rather
than hidden reordering.

**Load-probe expectation.** At 200/500, the first admission pass can create
100/250 worlds and give every eligible Raider a world immediately. Queue p95
wait should approach one 30-second pulse, with added database claim latency.
The required probe must report pair-claim latency, max active worlds, global
tick p95/p99, lock waits and deadlocks. Dynamic capacity should reach 500
without a migration to add lanes.

**Risk.** Largest schema/coordinator change. Mistakes can orphan queue claims or
double-assign a Raider, and many checkpoints expose the current global lock.
It needs stronger crash/concurrency tests than the fixed-lane option.

## Option C - bounded queue shards

Create a fixed `WorldQueueShard` table and assign eligible Raiders to shards by
a stable hash. Each shard has one rowversioned queue head and one active
two-Raider world at a time. The unique active index becomes
`(ShardId, IsActive = 1)`. Queue entries hold monotonic sequence and first
admission time. Shard creation is versioned configuration (for example 100
shards at 200 and 250 at 500) rather than account-time data migration.

**Lock model.** Admission locks only its shard. SQL commits lock the shard plus
the checkpoint/world rows; `StoreMetadata` no longer protects every world
write. The process still has one top-level scheduler, but world advancement
can acquire bounded per-shard locks in deterministic shard order. This is the
smallest model that removes both global admission and global SQL-commit
bottlenecks.

**Checkpoint/recovery.** The existing checkpoint gains `ShardId`. Recovery scans
and repairs one shard at a time; lane corruption still uses S6-4 pre-admission
fallback. Membership and the checkpoint commit atomically.

**Admission fairness.** Fair within a shard by queue sequence. Across shards,
strict global order is intentionally not promised: stable assignment keeps
the workload deterministic, and shard head-of-line latency is bounded by two
Raiders per world. Rehashing is prohibited while accounts occupy shards.
The option needs a defined count increase/rebalance procedure.

**Load-probe expectation.** At 200 and 500, nearly all ready Raiders should be
paired in one or two admission pulses, bounded by one active world per shard.
The workload distributes across shard locks; 100/250 shards should expose
SQL/log-I/O pressure instead of one row lock. At 500, DTU and transaction
latency are expected to become the limiting signal, not queue age.

**Risk.** Stable hashing can leave lightly loaded shards while another shard
waits. Reconfiguration is operationally sensitive, and fairness is per-shard
rather than one global order. The schema and recovery work are moderate.

## Recommendation

Choose **Option C, bounded queue shards**, for S6-4b. It is smaller and easier
to reason about than the dynamic pair queue, removes the global active index
and global world-commit lock, and gives admission a deterministic fairness
rule without a persistent lane controller. Use one stable queue sequence per
shard, hash by opaque account/Raider ID, preserve two Raiders per world, and
require no shard-count change while an active account occupies the old map.

S6-4b must land, migrate and pass 200/500 in-memory and SQL load probes before
`Gameplay__Mode` expands beyond a few testers. The live S1 workflow must remain
non-executed until that prerequisite is approved. The 200 live cap is not a
concurrency guarantee until the lock and fairness probes pass.
