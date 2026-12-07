# S6-3 Azure SQL foundation, durable state and alpha capacity

**Status:** Designer-approved and deployed on Azure SQL S1 (2026-12-06).
Production gameplay remains OFF.

## Completed dependency

Microsoft S6-2 is **COMPLETE** as designer-verified on the live site on
2026-12-05: sign-in, sign-out, revoke-all and delete account. Google remains
deferred. Key Vault remains deferred.

## Designer ruling applied

The 2026-12-04 ruling replaces PostgreSQL with Azure SQL Database in S6
D2/D4/D10/D11:

- EF Core SQL Server provider;
- rowversion optimistic concurrency;
- short `UPDLOCK, ROWLOCK` store lock for serialized aggregate commits;
- Entra/managed-identity authentication with no SQL password;
- SQL Server container for integration tests;
- public endpoint plus the approved Azure-services firewall rule for alpha.

The decision pack is updated; the implementation does not revise gameplay.

## Part A - startup resilience

Incomplete Microsoft or Google provider configuration now disables only that
provider. Startup logs one warning containing provider names and no values,
and `/api/auth/providers` reports the provider disabled. Four partial-config
cases (client ID only/client secret only for each provider) plus the absent
provider cases are covered.

## Part B - persistence foundation

### Durable in S6-3

The SQL store persists:

- accounts and provider identities;
- revocable 14-day server-side cookie tickets;
- SQL-backed ASP.NET Data Protection keys with a stable application name, so
  existing cookies remain decryptable across Container App replacement;
- Raider/home snapshots;
- inventory, stash, owned/equipped weapon and shield state;
- coins and separate free/banked Signal balances;
- staged/owned supply state;
- shared trader-cycle stock;
- request receipts and their response payloads;
- active-raid void recovery markers.

The unchanged S6-1 contract suite runs against in-memory and SQL Server
stores. The SQL integration project uses real EF migrations on a SQL Server
container.

### Intentionally still in memory

- **Domain ledger:** S6-4. S6-3 request receipts and materialized durable
  snapshots protect the current bounded command/restart contract, but the
  append-only economic ledger is not migrated yet.
- **Private event journal/cursor:** S6-5.
- **World state / active simulation checkpoint:** S6-4.

### Restart policy selected

S6-3 uses the task-authorized fallback: active raid checkpoints are not durable.
Before an admission becomes committed, the database retains the exact
pre-admission home state. The admission transaction adds a rowversioned active
raid marker. On restart, that marker is consumed exactly once and the Raider is
returned home with the pre-admission inventory, staged gear, balances and
Signal; its next normal home-availability time is based on restart time. No
world reward is synthesized and no offline raids are created. Settlement after
a durable restart checkpoint remains S6-4 work.

Crash/restart integration coverage includes:

- crash before unit-of-work commit: no partial state;
- committed account/balance/receipt restart: all durable;
- idempotent receipt replay: identical;
- stale rowversion: commit rejected;
- durable cookie ticket/revocation restart;
- active raid restart: pre-admission assets restored and marker removed once;
- account-retaining alpha reset: fresh Raider provisioned on next sign-in.
- soft-deleted account recovery after an account-retaining reset:
  reprovisioned Raider, inventory and balance in one rollback boundary;
- paced Hub preparation after restart: remaining errands restored in order
  without replaying committed stops;
- stale home world references and committed active-raid duty pauses;
- concurrent ticket renewal/expired deletion, unrelated-row rowversion
  adoption and persisted Data Protection key reuse.

## Part C - live-Raider cap

The fixed identity slots are replaced by a configurable live-Raider cap,
default `Alpha:LiveRaiderCap=200`. One Raider/account remains enforced. The
two-Raider **per-world** gameplay cap is frozen and unchanged. New identities
receive deterministic numbered internal slots while the two existing
Development identities retain their names.

Provider callback/sign-in can complete when alpha is full, but no Raider is
created. `/api/auth/session` returns `capacity-full`; the Raider area renders
**“Alpha is full — try again later.”**

## Migrations and reset

- EF migration:
  `Persistence/Migrations/20261205231317_S6_3AzureSqlFoundation.cs`.
- Production startup never auto-migrates.
- CI builds an exact `afk-migrate` bundle.
- The `live-test-database` deploy job must apply it before the image update.
- The application runtime identity receives only data-reader/data-writer
  roles; schema migration rights stay with a separate identity.
- `tools/AFKRaiders.AlphaReset` and the manual `Alpha reset` workflow require
  an explicit confirmation. `--keep-accounts` independently controls account
  retention. The workflow shares a concurrency group with deployment,
  deactivates the active Container App revision, waits for all replicas to
  terminate, performs the reset, and reactivates the original revision from an
  exit trap on success or failure.

## Population and SQL measurements

The repeatable load probe is `tools/AFKRaiders.LoadProbe`. It measured five
30-second ticks after enrollment/Ready Up for each population. Local SQL used
SQL Server 2022 in a container. These are local development measurements, not
an Azure tier benchmark; the S6-3 world remains limited to two participants.

| Population | In-memory median tick | In-memory max tick | SQL median tick | SQL max/first admission burst | SQL max commands | Median commands |
|---:|---:|---:|---:|---:|---:|---:|
| 2 | 10.79 ms | 187.39 ms | 6.13 ms | 281.85 ms | 50 | 0 |
| 50 | 1.88 ms | 4.92 ms | 3.46 ms | 387.80 ms | 50 | 0 |
| 200 | 2.24 ms | 6.32 ms | 2.43 ms | 1,948.54 ms | 50 | 0 |

Median later ticks perform no S6-3 SQL write because active-world transitions
remain in-memory for S6-4. The burst rows-read/query count is implementation
overhead from two serialized admissions, not 50 material gameplay transitions.

Linear extrapolation only:

- **500 Raiders:** about 4.9 seconds for the observed first admission burst and
  roughly 6 ms steady tick at the local implementation shape; this is an
  estimate, not an Azure test.
- **5,000 Raiders:** about 49 seconds for the observed first burst and roughly
  61 ms steady tick by linear scaling. That exceeds the 30-second admission
  pulse and is not acceptable without eliminating table-wide reloads or
  otherwise proving a redesigned S6-4 hot path. No 5,000-tier claim is made.

## Azure SQL tier recommendation

Recommend **Standard S1 (20 DTU)** for the 200-Raider alpha:

| Option | Approximate monthly US list range | S6-3 fit |
|---|---:|---|
| Free offer | $0 within 100,000 vCore-seconds + 32 GB limits | Reject: a continuously active game consumes the allowance in roughly 28 hours at an average 1 vCore, then may auto-pause; PITR is only seven days. |
| Serverless General Purpose | about $190/month compute at minimum 0.5 vCore × 730 hours using the official $0.5218/vCore-hour display rate, plus about $0.25/GB-month storage and burst usage | Technically valid, but a continuously connected/active game usually prevents useful auto-pause; cost is materially above fixed S1. |
| Basic 5 DTU | about $4.90/month; 2 GB | Too little headroom/space for the recommended alpha boundary. |
| S0 10 DTU | about $14.72/month | Viable low floor, but less burst headroom. |
| **S1 20 DTU** | **about $29.43/month** | **Recommended fixed alpha floor.** |
| S2 50 DTU | about $73.61/month | Candidate only if Azure load tests at 500 show S1 throttling. |

Microsoft warns that serverless can auto-pause only after an inactivity delay
(15 minutes minimum for General Purpose) and open sessions can block
auto-pause. The game server's continuously active one-replica design therefore
must not assume pause savings.

Sources:

- [Azure SQL Database single-database pricing](https://azure.microsoft.com/en-us/pricing/details/azure-sql-database/single/)
- [Azure SQL Database free tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql)
- [Serverless auto-pause and resume](https://learn.microsoft.com/en-us/azure/azure-sql/database/serverless-tier-auto-pause-resume?view=azuresql)

## Production gameplay decision

**Leave Production gameplay OFF.** SQL now makes accounts/home assets durable,
but full active-world checkpoints, settlement ledger and private event cursor
are still in memory. Enabling gameplay would still lose committed in-flight
world outcomes on restart. The S6-3 void policy restores the Raider safely, but
that is not evidence that live rewards/world progression are durable enough for
an alpha enablement decision. The flag remains closed for the designer.

## Designer approval and live verification

S6-3 was approved for its protected Azure SQL S1 deployment. The migration and
Container App deployment completed successfully on 2026-12-06, and the live
Production smoke reported SQL Server persistence, Microsoft enabled,
development sign-in disabled and gameplay disabled. A live Microsoft account
then survived a Container App restart, verifying the deployed account and
Raider persistence path rather than only the local SQL-container path.

Production gameplay remains disabled; S6-4 must replace the active-raid void
path with durable checkpoints and exactly-once settlement before any gameplay
enablement review.

## Frozen and validation checklist

- [x] Full server suite ×3 on the in-memory path: 727/727, 727/727, 727/727.
- [x] SQL integration suite on the container after review fixes: 31/31.
- [x] Web suite/build: 45 passed, two expected Windows Bash skips; production
      build passed.
- [x] EF pending-model check and migration bundle passed.
- [x] `git diff --check` passed.
- [x] parity SHA-256 remains
      `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- [x] served rules, Arm 3, ECON-3b, diary pacing off, no payments, Google
      deferred and one replica unchanged.

An earlier pre-final full run exposed a concrete DI regression in the
SignalR hub after the ticket-store abstraction changed. That issue was fixed
and its focused test passed before the final 727/727 ×3 rerun; it was not
suppressed.

## Files for designer review

Review [S6-3 setup](S6-3-setup.md), the SQL model/migration, store and session
adapter, capacity/restart tests, migration/reset workflows, and this report.
