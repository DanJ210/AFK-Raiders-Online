# S6-5 private event journal, cursor and reconnect

**Status:** Stopped before implementation for designer review. The mandatory
S6-4 follow-up found a server-wide concurrency defect: the current schema and
coordinator permit only one active raid world, therefore at most two Raiders
raiding concurrently. No S6-5 code, commit, push, migration or deployment was
performed.

## S6-4 follow-ups completed

- Corrected [S6-4-report.md](S6-4-report.md), [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md),
  [START-HERE.md](START-HERE.md) and [README.md](../README.md) to show S6-4 as
  approved, merged, migrated and deployed.
- Recorded deployment workflow
  [47765537971](https://github.com/DanJ210/AFK-Raiders-Online/actions/runs/47765537971):
  protected migration, firewall-rule cleanup, image deployment and Production
  identity/runtime smoke all succeeded.
- Identified the exact restriction: the filtered unique index on
  `WorldCheckpoints.IsActive = 1` permits one active checkpoint in the whole
  table, and `RaidCoordinator.ActiveAutonomousRaidId` is one global pointer.
- Added repeatable queue instrumentation to the load probe.
- Ran a deterministic four-hour, 200-Raider Ready-Up window: 6 unique Raiders
  admitted, at most one active world, 194 still unadmitted. Observed waits for
  those admitted were 30 seconds minimum, 17 minutes median and 3 hours 39
  minutes 30 seconds p95/maximum.
- Documented four multi-world options in the S6-4 report, including the
  schema/index and lock changes required by each.
- Wrote the non-executing operator procedure for a safe live-S1 synthetic
  namespace test in [S6-4-live-S1-load-test.md](S6-4-live-S1-load-test.md).
  The live test was not run.

## S6-5 scope status

| Requirement | Status |
|---|---|
| SQL private-event outbox in the state-change transaction | Not started |
| Durable monotonic per-account cursor | Not started |
| Ordered reconnect reads and exactly-once client apply | Not started |
| Snapshot reset after cursor is older than 30 days | Not started |
| SignalR as invalidation only | Not started |
| 30-day cleanup independent of gameplay ticks | Not started |
| Account-deletion journal cleanup | Not started |
| Cross-account isolation/adversarial tests | Not started |
| State/journal crash atomicity tests | Not started |
| 1 minute / 1 hour / 1 day / 31 day reconnect tests | Not started |
| Final S6-5 verification matrix | Not started |

This is an intentional stop, not a partial acceptance. Existing in-memory
journal behavior and S6-4 rollback snapshotting remain unchanged.

## Journal growth and S1 storage planning estimate

Diary pacing is frozen off. The applicable measured full-journal volume is
therefore 7,786-7,937 rows per Raider per day, not the lower P3 pacing-on
result. Thirty-day retention requires approximately:

- 233,580-238,110 journal rows per Raider;
- 46.72-47.62 million journal rows for 200 retained Raiders, before
  deduplication metadata and indexes.

An exact byte estimate would be misleading before the S6-5 row shape is
designed. `HandlerJournalEntryView` contains nullable strings and structured
gameplay facts, so fixed-width/narrow/JSON column choices materially affect the
result. The final S6-5 implementation must measure UTF-8/SQL bytes from actual
fixed-seed 24-hour output, index bytes and 30-day growth, and compare them with
the Standard S1 database limit and measured DTU/log-I/O headroom. No current S1
storage charge or capacity claim is made in this blocked report.

## Verification performed before stop

```powershell
dotnet build tools\AFKRaiders.LoadProbe\AFKRaiders.LoadProbe.csproj -c Release --no-restore
dotnet run --project tools\AFKRaiders.LoadProbe\AFKRaiders.LoadProbe.csproj `
  -c Release --no-build -- InMemory 200 --queue-wait --queue-hours=4
```

The build passed with zero warnings/errors. Two Release probe runs completed
with the same queue values and maximum concurrent worlds equal to 1.

## Pending designer decision

The designer must choose and approve one multi-world model and an admission
fairness rule. Only then should S6-5 implementation resume. After that, the
full requested matrix remains required: server suite three times, SQL
integration/crash suites, web tests, web build, EF migration/model check,
`git diff --check`, frozen parity SHA and an updated storage measurement.

Production gameplay remains OFF.
