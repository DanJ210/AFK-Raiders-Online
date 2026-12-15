# TEST-SPEED report: server test suite tiers and wall time

Date: 2026-12-14. Branch `TEST-SPEED` from `main` `b4c0cf2`. Test infrastructure
only: no server, web or rules changes. Rules version
`desperanza-bal-4-arm3-econ3b-v1` is unchanged.

## Result

| Run | Configuration | Tests | Wall time | Target |
|---|---|---:|---:|---|
| Baseline | Debug, plain `dotnet test` (parity body env-gated off) | 864 passed | **23m14s** | |
| Baseline S6-1 parity | Debug, parity test alone | 1 | 9m23s | |
| **Fast** | Release, `--filter "Category!=Full"` | 831 passed | **1m03s** | under 5 min: **met** |
| **Full, like-for-like** | Release, every test, parity body env-gated off (same scope as the baseline) | 864 passed | **7m04s** | under 12 min: **met** |
| Full, verifier configuration (measurement run) | Release, every test plus the S6-1 parity matrix (`AFK_S61_PARITY_PATH` set) | 864 passed | 12m18s | missed by 18 s |
| **Full, verifier run 1** | `node tools\copilot\verify-change-set.mjs` (auto-selected Full, parity hash checked) | 864 passed | **10m35s** | under 12 min: **met** |
| **Fast, after review fixes** | as Fast, plus 3 new `ParallelRunsTests` | 834 passed | **1m05s** | under 5 min: **met** |
| **Full, verifier run 2 (final code)** | as verifier run 1 | 867 (864 + 3 new) | **9m45s** | under 12 min: **met** |

The verifier walls include the Release build, the node verifier tests and the
diff checks. The three Full-with-parity measurements (12m18s, 10m35s, 9m45s)
show the laptop's thermal variance. The final pass count is 867: Fast passed
834, the Full tier adds the unchanged 33 Full cases, and `--list-tests`
reports 867. The verifier prints pass or fail, not counts.

The user's brief cited 865 tests in 28m17s. This slice measured 864 tests in
23m14s on the reference machine at `b4c0cf2`.

The Full verifier configuration does more work than the baseline: it also runs
the S6-1 parity matrix (4 nudge policies × 8 seeds × 24 h × 2 Raiders), which
took 9m23s on its own before this slice. With the matrix the suite takes 9m45s
to 12m18s depending on thermal state, against 32m37s for the baseline suite
plus the separate parity run. The parity
matrix adds about 5m14s of CPU-bound simulation. It is a frozen matrix, so this
slice cannot shorten it. See [Remaining gap](#remaining-gap).

All timings come from one laptop: an Intel Core i7-1255U, which has 2
performance and 8 efficiency cores (12 logical processors) at 15 W, with 16 GB
of memory. Repeated identical runs varied by up to about 20% because of thermal
and power state, for example 152-183 s for the G6 eight-hour test alone.

### Frozen evidence

- **S6-1 parity:** report SHA-256
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`, 55,767
  bytes. This matched in every Full run with parity: the PLINQ, per-batch and
  shared-pool variants.
- **Narration fingerprints** (`NarrationCompatibilityTests`, which runs in both
  tiers) passed.
- **The twelve EightHour hashes** (`DiaryVarietyTests.EightHourGameplayOutcomesMatchPreSliceBaseline`)
  passed. Their expected values are unchanged.
- **Pass counts:** 864 baseline and 864 Full. The Fast tier excludes exactly 33
  cases, all tagged Full: G6 3, High Readiness 5, Diary Variety 24 and parity 1.
  No existing test was removed or renamed. A test-name comparison of the TRX
  files shows no missing names. The only additions are the three
  `ParallelRunsTests` added after review, which run in Fast.
- **Test output:** captured stdout matches the baseline for every test except
  `G6RiskRewardTests.FrozenEightHourRecurringCohort…`. That test is
  nondeterministic for reasons that predate this slice; see
  [Pre-existing nondeterminism](#pre-existing-nondeterminism-deferred).

## Profile of the slow classes

The baseline numbers below are Debug serial seconds. xUnit runs the tests
within a class serially and runs classes in parallel, so a class's sum is its
wall span.

### G6RiskRewardTests: 1,369.9 s

| Test | Simulates | Asserts | Baseline |
|---|---|---|---:|
| `FrozenEightHourRecurringCohortMeasuresSettlementsAndNonnegativeBalances` | 2 policies (unattended, attended) × 24 seeds = 48 coordinators. Each has 3 Raiders over 8 h with 5 s ticks. Unattended cohorts read all 3 projections every 30 s; attended cohorts read them every 5 s and spend Calm/CallExtract Signals. | Each cohort checks that journal and stash IDs are unique, coins ≥ 0 and supply stock ≥ 0. Each policy checks that net > 0, that there was at least one extract and one KO, and that unattended cohorts observed High. It prints one measurement line per policy. | 1,337.5 s |
| `FrozenFirstRaidCohortMeetsDangerSupportAndNetThresholds` (×2: starter/staged) | 3 dangers × 2 attendance × 120 seeds × 2 slots = 1,440 single first raids per case | Low unattended extraction ≥ 80% with positive net. The danger ladder needs ≥ 12 extra failures per step. Support gains ≥ 5 pp or ≥ 10% net. At least 95% of extractions occur before the deadline. The median ordinary exit falls in its band. | 30.6 s |
| 15 other facts | Small fixtures | Mechanism checks | < 2 s |

Almost all the time is in the 48 eight-hour cohorts, run one after another.
Within each cohort, the time is spent in `RaidCoordinator.AdvanceRaids`, in
`GetHandlerProjection` polling, which allocates heavily, and in garbage
collection. In Debug with workstation GC, the collector effectively serialized
the parallel attempts.

### HighReadinessGateTests: 1,082.5 s

| Test | Simulates | Asserts | Baseline |
|---|---|---|---:|
| `YoungRaidersNeverDeployToHighWithoutTheReadinessKit` | Seeds {1, 2, 3, 5, 8} × 30 h, Arm 3, 3 Raiders, no polling | Young High deploys carry the kit. Admission is not starved within 24 h. Funnel counters match the events. At least one young High admission is observed. | 433.2 s |
| `GateOutcomesAreDeterministicAndIdenticalForAbsentAndPolledHandlers` | Seed 3 × 26 h, Arm 3: absent, polled every 30 s, and an absent repeat | The serialized telemetry is identical across all three runs. | 282.1 s |
| `Arm5OutcomesAreDeterministicAndIdenticalForAbsentAndPolledHandlers` | The same three runs under Arm 5 | The same check | 227.9 s |
| `Arm5BlockedRaidersReachAnEligibleAdmissionWithoutStarvation` | Seed 3 × 30 h, Arm 5 | Every block is followed by an admission within 1,350 s. | 130.6 s |
| `Arm5ClampsYoungHighWorldsAndStillSettlesEveryRaider` | Seed 2 × 8 h, Arm 5 | No High before 8 h. Every Raider settles. | 8.6 s |
| 29 boundary cases | Pure rule calls | Exact age/readiness boundaries | 0 s |

The 13 long coordinators ran serially. Each one is independent and uses pinned
seeds and IDs.

### DiaryVarietyTests: 762.6 s

| Test | Simulates | Asserts | Baseline |
|---|---|---|---:|
| `ProductionFlagOffKeepsTwentyFourHourNarrationByteIdentical` (×12) | 4 traits × seeds {101, 202, 303}. Each case runs a 24 h baseline simulation and a 24 h simulation with production off. | The journal text and the authoritative JSON are byte-identical between the two runs. | 653.4 s |
| `EightHourGameplayOutcomesMatchPreSliceBaseline` (×12) | The same 12 trait/seed pairs × 8 h | The SHA-256 of the normalized authoritative JSON equals the frozen hash. | 88.9 s |
| 29 other cases | 1 h fixtures | Legacy fallback, replay and polling identity | about 20 s |

The 24 runs of 24 h each dominate.

### Other classes over 60 s

- **DiaryPacingTests, 155.6 s.** About 47 tests, most of which run one Raider
  for 4-8 h. Examples: `PacedJournalEntriesUseAtMostTwoSentences…` (Hoarder,
  seed 303, 8 h, 61.7 s) and `VisibleRaidJournalUsesReleasedSlots…` (4 h,
  30.2 s). Each test asserts a different pacing property on its own run. The
  class is unchanged and runs in Fast, where it takes 59.8 s.
- **BalanceMeasurementTests, S6-1 parity, env-gated.** 32 coordinators of 2
  Raiders for 24 h, with no polling. The harness only calls `AdvanceRaids`, so
  the time is entirely product simulation. It took 9m23s in Debug.

## Changes and reasons

No seed, hour, policy, slot or assertion was removed. Every Full matrix runs
exactly the same simulations as before.

| Change | Where | Reason / why nothing is weakened |
|---|---|---|
| `[Trait("Category","Full")]` (`TestTier.Full`) on the long matrices | G6 FirstRaid ×2 and EightHour; HR Young, Arm5Clamps, Arm5Blocked and both determinism tests; DV 24 h ×12 and EightHour ×12; S6-1 parity | Creates the Fast/Full split the brief asks for. The tag is metadata only, so Full still runs every test. |
| Independent seeded runs execute concurrently on one shared pool (`ParallelRuns`, `TestTier.cs`) | All Full matrices | Each run already builds its own `RaidSimulation`/`RaidCoordinator` with pinned seeds. Results are returned in input order, so aggregates, report text and output lines are assembled exactly as before. The lowest-index failure is rethrown unwrapped. |
| Shared, longest-first pool with ProcessorCount dedicated threads (`AFK_TEST_WORKERS` overrides the count) | `ParallelRuns` | Running PLINQ on the thread pool starved hosted-service and web-host tests: CommsAndPacing went from 2 to 243 s and OIDC from 36 to 404 s. Separate threads for each batch oversubscribed the CPU and made the run 13m29s. Cost hints only change start order. |
| Class batches are `Lazy<Task<…>>` caches that every Full test in the class starts | G6 (first-raid 2,880 runs plus the 48 cohorts), DV (24 h plus 8 h), HR (13 cohorts) | The batches of one class overlap, instead of each test waiting for the previous one. Batches are never started from a constructor, so Fast tests never trigger them. |
| HR determinism repeats are separate keyed runs (`Replica: 1`) | HR | The repeat run is still executed independently; it is not served from a cache. |
| The DV EightHour hash enters `FingerprintCulture` inside each worker delegate | DV | The hash does not depend on the host or thread culture. |
| The test project uses Release in the verifier and `<ServerGarbageCollection>true</ServerGarbageCollection>` | csproj, verifier | The G6 eight-hour test alone took 6m10s with Debug and Server GC, and 2m13s with Release and Server GC. Neither the server nor the tests contain `#if`, `Debug.Assert` or configuration-dependent code, so the build configuration cannot change behavior. |
| Tier selection, parity hash check, `--full` / `--fast` / `--build-only` | `verify-change-set.mjs` | Required by the brief. The old `--fast` flag, which only compiled, is renamed `--build-only`. The hook runs Fast. |
| Hook `timeoutSec` raised from 180 to 300 | `.github/hooks/release-quality-gates.json` | Fast takes 63 s. The budget also covers a cold Release build and the web build. |

Rejected or not adopted:

- **GC knobs.** Non-concurrent GC, a 256 MB gen0 budget and 6 Server GC heaps
  made no improvement beyond the run-to-run noise.
- **Deduplicating the DV 1 h fixtures and DiaryPacing runs.** They are cheap,
  and each asserts on its own separately executed run.
- **Deriving the DV 8 h hashes from the 24 h runs.** This would add a read in
  the middle of the 24 h byte-identity runs, so it was not done.

## Per-class wall time

Before: Debug serial sum, which equals the class span. After: the class span in
Release.

| Class | Tests | Before | Full (no parity) | Full (with parity) | Fast |
|---|---:|---:|---:|---:|---:|
| G6RiskRewardTests | 18 | 1,369.9 s | 418.3 s | 679.8 s | 6.6 s |
| HighReadinessGateTests | 34 | 1,082.5 s | 374.7 s | 374.1 s | 0.0 s |
| DiaryVarietyTests | 53 | 762.6 s | 413.3 s | 681.8 s | 36.4 s |
| DiaryPacingTests | 47 | 155.6 s | 196.7 s | 179.6 s | 59.8 s |
| SurvivalMechanicsTests | 9 | 36.9 s | 64.4 s | 60.2 s | 26.8 s |
| WeaponCombatTests | 13 | 36.9 s | 107.9 s | 105.2 s | 41.7 s |
| OidcIdentityTests | 37 | 36.1 s | 75.7 s | 65.5 s | 29.9 s |
| BalanceMeasurementTests | 11 | 27.9 s | 47.6 s | 712.1 s | 21.4 s |
| IdentityTests | 14 | 23.5 s | 24.7 s | 17.2 s | 11.1 s |
| ShieldTests | 32 | 21.2 s | 35.8 s | 34.3 s | 17.2 s |
| HubErrandTests | 5 | 19.7 s | 34.1 s | 29.5 s | 17.3 s |
| DeadlineStageTests | 28 | 17.5 s | 32.3 s | 29.0 s | 15.6 s |
| HostingGuardTests | 13 | 11.5 s | 32.3 s | 39.8 s | 15.1 s |
| **Suite wall** | 864 | **23m14s** | **7m04s** | **12m18s** | **1m03s** (831) |

During Full, classes that are not tagged Full can take longer than in the
serial baseline, because they share the CPU with the long matrices. Their wall
time is hidden under the critical path. The whole suite is bound by CPU
throughput: about 9.5 of the 12 logical processors are busy throughout, and the
process allocates about 1.9 GB/s with 4 gen2 collections per second.

## Remaining gap

On this laptop, Full with parity measured 12m18s, 10m35s and 9m45s. Two of the
three runs, including both verifier runs, met the 12-minute target. The slowest
missed it by about 18 s, within the measured thermal variance. Without the parity
body the suite takes 7m04s. Nothing on the test side can shorten the remaining
time without changing a frozen matrix:

- The parity harness only advances the coordinator, so its cost is product
  simulation.
- The parity matrix must stay 4 × 8 × 24 h to keep the hash.
- Running independent runs in parallel already saturates the CPU.

Options for the reviewer, none of them taken:

- Run Full on a machine with more performance cores.
- Accept about 12.3 minutes for Full with parity.
- Schedule the parity matrix as its own Full step. This would not shorten total
  time.

## Pre-existing nondeterminism (deferred)

`G6RiskRewardTests.RecurringCohort` builds a `RaidCoordinator` without a
`nextId` factory, so raid and player IDs come from `Guid.NewGuid()`
(`RaidCoordinator.cs`, default `nextId`). Shared-stock and tie-break order then
varies between processes. Running the same seed twice in a row produced
different extraction and KO counts, so the printed aggregate line changes from
run to run. For example, the baseline printed unattended returns=813, and runs
after this slice printed 812 and 825.

The test asserts only invariants that hold under any ID order: unique IDs,
nonnegative coins and stock, net > 0, at least one extract and one KO, and High
observed. Parallel execution therefore does not weaken it. Giving it
deterministic IDs would change what the test measures, so the fix is recorded
as deferred follow-up work in the progress ledger rather than done here.

### G6-DETERMINISM follow-up (2026-12-14)

The recurring cohort now supplies fixed IDs containing the attendance policy,
seed and monotonic counter instead of using `RaidCoordinator`'s production
`Guid.NewGuid()` default. This selects one reproducible ID/tie-break ordering;
it does not change product identity behavior or expand the measured policy.
The exact expected aggregates were updated once from the first fixed-ID run,
then three separate `G6RiskRewardTests` processes printed the same lines:

```text
8h recurring unattended: returns=800, extracts=680, KO=120, net secured=62382, mean per return=77.98, observed danger=High,Low,Medium. Raider economy trades are active; balance is not validated.
8h recurring attended: returns=775, extracts=683, KO=92, net secured=62693, mean per return=80.89, observed danger=Low,Medium. Raider economy trades are active; balance is not validated.
```

All three class runs passed 18/18. The narration compatibility fingerprint and
all twelve EightHour gameplay hashes remained unchanged; the S6-1 parity gate
and changed-set verifier are recorded in the implementation progress ledger.

## Remaining limitations

- The parity hash depends on CRLF line endings, so Full fails its parity check
  outside Windows. This is intentional.
- All numbers come from one thermally variable laptop.
- The DV EightHour hashes were not re-run under a non-English host culture.
  The culture is set explicitly inside each run, as the code shows.
- How the hook behaves when it times out (allow or deny) is not verified.
- Running one Full test with `--filter` runs its class's whole cached batch,
  about 2-6 minutes. This is documented in `docs/COPILOT_WORKFLOW.md`.
- The verifier's parity hash comparison runs only inside a real Full run. The
  node tests cover tier selection and environment isolation, not the hash step.

## Verifier output (final code)

```text
Changed files: 16
Server test tier: full (selected from changed files)
PASS unstaged diff whitespace
PASS staged diff whitespace
PASS Copilot customization syntax
PASS Copilot verifier tests
PASS server tests (Full tier)
PASS S6-1 parity hash
EXIT 0 WALL 00:09:45
```

`git diff --stat b4c0cf2 -- server web .github/workflows` is empty, so no
product or CI code changed.

## Review

Preflight (`afk-invariant-reviewer`): proceed. Final review: **Approve with
nits**. Dispositions:

| Finding | Disposition |
|---|---|
| M1: a focused Full test runs the whole class batch | Documented in COPILOT_WORKFLOW and above. Kept by design. |
| L1: awaits in the Lazy batch factories capture context | Fixed: `ConfigureAwait(false)` in G6, HR and DV. |
| L2: a nested `ParallelRuns` call can deadlock | Fixed: a `[ThreadStatic]` worker flag makes nested `Start` throw `InvalidOperationException`. Covered by `ParallelRunsTests`. |
| L3: only the lowest-index failure is kept | Fixed: the task faults with every failure in input order, and awaiting still rethrows the lowest index. Covered by `ParallelRunsTests`. |
| L4: no tests for env isolation or the hash check | Env isolation is now tested (`isolatedTestEnvironment`). The hash check is exercised by every verifier Full run. It is not unit-tested because that needs the dotnet run. |
| L5: only `AFK_S61_*` was cleared | Fixed: both tiers strip `AFK_S61_*`, `AFK_BALANCE_*`, `AFK_ECON3*` and `AFK_FIX1_*`, and keep `AFK_TEST_WORKERS`. |
| L6: deleted Full files and nested `Directory.Build.props` | Fixed: a deleted test `.cs` file selects Full, and `Directory.Build`/`Packages` `.props`/`.targets` match at any depth. Node tests added. |
| L7: unknown verifier flags were ignored | Fixed: unknown arguments exit 2 with a usage message. Node test added. |

Node verifier tests: 14/14 pass. Release build: 0 warnings.

## Reproduce

```powershell
# Fast
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --filter "Category!=Full"
# Full + parity, as the verifier runs it
node tools\copilot\verify-change-set.mjs --full
```
