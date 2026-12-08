# S6-4 live Azure SQL S1 load-test procedure

**Status:** Operator-run workflow and isolated tool added; **not run**. The
workflow is [live-s1-load-test.yml](../.github/workflows/live-s1-load-test.yml)
and the tool is [AFKRaiders.LiveS1LoadProbe](../tools/AFKRaiders.LiveS1LoadProbe/).
The current one-active-world topology is
a blocker, so no operator should execute this procedure until the designer
approves and the multi-world schema, queue fairness, and isolated-load tool are
implemented and reviewed.

## Non-negotiable safety gates

The live test must:

- use the existing S1 Azure SQL database and a unique synthetic namespace;
- keep the live Production configuration unchanged (`AllowList` for the
  designer account) for the entire run;
- never use `AFKRaiders.AlphaReset` and never run the existing
  `AFKRaiders.LoadProbe` SQL mode against the live connection;
- never issue `EnsureDeleted`, `DROP`, `TRUNCATE`, table-wide `DELETE`, or a
  whole-database reset;
- never load or advance real accounts;
- provision and clean only rows whose synthetic namespace matches the run ID;
- fail closed if the preflight checks, cleanup, or post-cleanup counts fail.

The current SQL load-probe mode recreates its entire target database and is
therefore forbidden on the live database. The isolated live tool owns a
generated run namespace in
every generated account, Raider, raid and stock key and must reject a
connection target unless the operator also supplies the exact run
confirmation.

## Proposed workflow inputs

Add a manually dispatched GitHub Actions workflow protected by the
`live-test-database` environment:

| Input | Safe range/default | Meaning |
|---|---|---|
| `raider_count` | 2-500; default 200 | Synthetic enrollment count |
| `window_minutes` | 10-60; default 30 | Fixed gameplay window |
| `seed` | positive integer; default fixed at review | Reproducible gameplay seed |
| `confirmation` | exact `RUN_SYNTHETIC_S1_LOAD` | Second-person intent confirmation |

Generate the run namespace as
`s1load-<utc-date>-<GITHUB_RUN_ID>-<GITHUB_RUN_ATTEMPT>`. Persist it in the
artifact and step summary. Do not accept an arbitrary namespace that could
match a real record.

The workflow must serialize with the deployment/reset workflows by using the
same `afk-raiders-live-database` concurrency group and
`cancel-in-progress: false`.

## Operator procedure

1. Confirm S6-4b is merged, its migration is applied,
   and the `LiveSqlIsolated` tool has passed adversarial namespace tests.
2. Confirm the workflow preflight reports `Production`,
   `statePersistence = SqlServer`, one replica, live `AllowList`, and the
   configured 200 cap. It does not change those values.
3. Confirm Azure SQL has no active real-world checkpoint, recovery marker or
   gameplay transaction outside the synthetic namespace. Abort otherwise.
4. Confirm the active live schema migration is the reviewed load-test schema.
   Record the schema version and application commit.
5. Dispatch the workflow with the approved N, fixed window and seed. Require the
   exact confirmation string; use the generated namespace only.
6. The workflow creates its temporary runner-IP SQL firewall rule and retries
   only the documented 40615 propagation failure.
7. The isolated tool provisions exactly N synthetic accounts/Raiders under the
   generated namespace, records a manifest of every account, Raider, raid and
   stock key, and verifies zero existing rows for that namespace.
8. The tool starts one fixed replay window and records, from the authoritative
   coordinator/SQL path: admission wait, active worlds, tick duration, SQL
   command count, p50/p95/p99 operation latency, journal/ledger rows and any
   SQL error 10928, 10929 or 10936.
9. While the tool runs, the workflow samples Azure Monitor for the database
   resource on a one-minute interval. Capture:
   - `dtu_consumption_percent`;
   - `cpu_percent`, `data_io_percent` and `log_write_percent`;
   - `workers_percent` and `sessions_percent`;
   - connection failures and deadlocks;
   - tool-reported request/transaction latency and throttling exceptions.
10. Stop synthetic ticks at the fixed window; do not extend the run because a
    percentile is missing. Cancelled or failed jobs enter cleanup next.
11. The cleanup path, guarded by `always()`, deletes only rows in the recorded
    manifest. It handles accounts, sessions, Raider/inventory/balance state,
    request receipts, recovery markers, world checkpoints, shared stock,
    domain transactions/ledger entries, settlement receipts and private-journal
    rows where applicable.
12. Re-run exact manifest and namespace counts for every affected table and
    require zero residual rows. Verify non-synthetic account and checkpoint
    counts are byte-for-byte unchanged.
13. Remove the exact temporary firewall rule. Publish the metrics, tool
    latencies, pre/post manifests, cleanup receipt and error summary as a
    short-lived workflow artifact. Do not publish journal text, tokens, names,
    claim values, or connection strings.
14. Recheck `/health`: gameplay is still disabled and the prior Production
    revision/configuration is unchanged.

## Stop conditions and cleanup contract

Stop before provisioning if any preflight is false. Stop the workload
immediately if an unexpected non-synthetic row changes, a real account becomes
eligible, an active real checkpoint appears, or cleanup cannot identify a row
from the manifest.

Cleanup must run in the reverse dependency order and remain available as a
separate, manifest-only retry mode. The workflow must fail if cleanup is
incomplete. Production gameplay must not be enabled to make this test work;
the test process owns only the isolated coordinator and synthetic namespace.

## Required acceptance report

The operator records:

- exact commit, schema version, run ID, namespace, N, window and seed;
- SQL S1 min/average/p50/p95/max for DTU, log I/O, CPU and data I/O;
- app/SQL p50/p95/p99 tick and transaction latency;
- counts and durations of throttling/error 10928/10929/10936 events;
- active worlds and queue wait distribution;
- rows and estimated database bytes created during the window;
- cleanup counts before/after and zero-residue proof;
- workflow duration and limitations.

No live load result exists yet. This procedure is a gate artifact, not
evidence of S1 capacity or permission to run gameplay.

Meaningful 200/500 admission results depend on S6-4b removing the
one-active-world gate. The tool is intentionally safe to build/review now,
but the current operator must not interpret a pre-S6-4b run as representative
of the approved future topology.
