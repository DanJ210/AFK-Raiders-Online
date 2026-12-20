# Copilot CLI workflow

This repository adds focused Copilot CLI customizations for the recurring
slice, review, validation and PR workflows. The stable rules remain in
[`.github/copilot-instructions.md`](../.github/copilot-instructions.md); the
components below carry process-specific detail only when relevant.

## Components

| Component | Use |
| --- | --- |
| `/afk-slice` | Start a bounded design, implementation, review or handoff slice from the authoritative ledger. |
| `/afk-content` | Add an exact count of effect-free staged activities from `context + theme + count`, using only activity JSON and the linter. |
| `afk-invariant-reviewer` | Read-only preflight of a proposed multi-file change against product, ownership, determinism, privacy and progress invariants. |
| `afk-docs-reviewer` | Read-only documentation alignment review of a branch/slice against the current contract, checkpoint, rules-version declaration, plans and reports. |
| `tools\copilot\verify-change-set.mjs` | Select server tests (Fast or Full tier), the web build, tooling checks and whitespace checks from the current changed files. |
| `.github\hooks\release-quality-gates.json` | Block a shell-based `git commit` or `gh pr create` when the changed-file quality gate fails. |

The skill and agent are repository resources. After adding or changing them in
an existing interactive CLI session, run `/skills reload` for skills and restart
the CLI to reload custom agents and hooks.

## Start a substantial slice

For broad or cross-layer work, enter Plan mode before implementation. A concise
prompt is enough because the repository instructions and skill carry the stable
rules:

```text
Use /afk-slice for <slice name>.

Goal: <one bounded outcome>
Delta from existing design: <only new decisions>
Mode: plan only | design only | implementation
Definition of done: <observable checks>
Control: stop for review | commit locally | create PR
```

The first response should identify the authoritative active step, scope,
frozen behavior, prerequisites, unresolved decisions, planned files, tests and
stop conditions. Correct that plan before implementation instead of correcting
the same multi-hour session after it has crossed slice or branch boundaries.

Slice screenshots, browser recordings and other review media belong on the
pull request as attachments, not in the repository. Retain prose verification
results and deterministic artifacts in reports. The only tracked review images
are the curated 390 px WebP references in
[`docs/ui-reference/`](ui-reference/), each below 300 KB; update them only when
the current UI meaningfully changes.

Reports must put their summary tables first: a reader should see the decision
surface before method, assumptions or evidence navigation. Keep bulk
per-seed, per-event and per-checkpoint rows under `docs/evidence/` rather than
embedding them in the human-readable report. Reports remain linked to the
exact evidence files and preserve the original row values.

Keep one branch and one active objective per CLI session. If the next request
is a different stable step, PR, incident or design slice, start a new session
rather than changing the purpose of a long one.

## Run an invariant preflight

Ask the main agent to delegate before editing:

```text
Use afk-invariant-reviewer on the proposed UX-4 plan and the files in the
planned diff. Report blockers, exact implementation/test surfaces and any
conflict with the progress checkpoint. Do not edit.
```

The reviewer has only read and search tools. A separate main agent should own
the implementation and decide how to address its findings.

## Align documentation before a PR

Run `afk-docs-reviewer` before opening any PR that changes gameplay, rules,
authored content or a design document. Give it the branch or slice name and the
complete changed-file list, then resolve all blocker/high findings:

```text
Use afk-docs-reviewer on branch docs-align-1. Changed files: <complete list>.
Compare GAME_DESIGN, SYSTEMS_CONTRACT, START-HERE, README rules-version, the
active Agent handoff checkpoint and every touched plan/report. Do not read the
progress archive. Return a ranked mismatch table with file and section.
```

The docs reviewer is intentionally read/search-only and may not commit, push,
edit or create a PR. Include its output in the slice report and require zero
blocker/high findings before release.

## Author new staged activities

Use:

```text
Use /afk-content with context=HUB, theme="<setting or joke target>", count=<n>.
```

The skill follows [CONTENT_AUTHORING.md](CONTENT_AUTHORING.md), writes only
activity JSON, keeps every effect list empty and stops before any server-code,
schema, timing, rules, ownership or Handler-action change. The current runtime
loads the existing bundled Hub catalog, so the skill adds to that catalog rather
than creating an unbundled file that would only pass lint.

## Validate before a handoff or release operation

Run from the repository root:

```powershell
node tools\copilot\verify-change-set.mjs
```

The verifier inspects staged, unstaged and untracked files:

- staged additions and modifications, and branch-new files for PR verification,
  fail when they are under generated build/test output paths (`artifacts`,
  `bin`, `obj`, `TestResults`, `test-results`, Playwright reports, `dist` or
  `node_modules`) or in a `.trx` file;
- staged or branch-new files larger than 5 MiB (`5,242,880` bytes) also fail;
  deletions are allowed so generated output can be removed from history;
- tracked Markdown additions or modifications over 200 KB (`200,000` bytes)
  fail; Markdown under `docs/archive/` may be up to 1 MB (`1,000,000` bytes);
- CSV additions or modifications under `docs/evidence/` over 1 MB
  (`1,000,000` bytes) fail, so bulk evidence should be split by logical
  horizon, arm or batch before commit;
- staged or branch-new WebM/MP4 files fail anywhere; images over 500 KB fail
  outside `docs/ui-reference/`, whose curated images must remain below 300 KB;
- server or test changes run the server test project in Release (the tier is
  described below);
- web changes run the production build;
- skill, agent, hook or verifier changes validate customization syntax and
  run the verifier's focused tests;
- all changes run whitespace checks.

### Server test tiers (TEST-SPEED)

Long measurement, parity and frozen-hash matrices carry
`[Trait("Category", "Full")]` (`TestTier.Full`). The tiers are:

| Tier | Command run by the verifier | Contents |
|---|---|---|
| Fast | `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --filter "Category!=Full"` | Every test that is not tagged Full. |
| Full | `dotnet test ... -c Release`, with `AFK_S61_PARITY_PATH` set to a temporary file. The verifier strips every inherited test report switch (`AFK_S61_*`, `AFK_BALANCE_*`, `AFK_ECON3*`, `AFK_FIX1_*`) from both tiers. | Every test, including the G6 first-raid and eight-hour cohorts, the High Readiness 26-30 h cohorts, the Diary 24 h byte-identity and EightHour hashes, and the default S6-1 parity matrix. The verifier then requires the parity report SHA-256 to equal `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`. The hash uses Windows line endings, so Full fails its parity check on other platforms. |

With no flag, the verifier selects **Full** when a changed path matches any of
these:

- `server/AFKRaiders.Server/Domain/**`. This covers RaidSimulation,
  RaidCoordinator, balance and rules (`BalanceExperimentRules`), RaidNarrator,
  DiaryEventRouting and Diary pacing.
- `server/AFKRaiders.Server/Content/**`, except catalog JSON below
  `Content/Activities/**`. This includes narration, aside-pool, loot, shop,
  robot and deadline catalogs and the selectors. Activity schema or loader
  changes still select Full.
- `server/AFKRaiders.Server/AI/**`, because template narration feeds the
  narration fingerprints.
- The server or test `.csproj`, any `Directory.Build`/`Directory.Packages`
  `.props` or `.targets` file at any depth, `global.json` or `*.slnx`.
- These Full-tier test files and their helpers: `G6RiskRewardTests`,
  `HighReadinessGateTests`, `DiaryVarietyTests`, `BalanceMeasurementTests`,
  `NarrationCompatibilityTests`, `FingerprintCulture` and `TestTier`.
- Any other changed test file whose content contains `TestTier.Full`, and any
  deleted test `.cs` file, because it may have held Full-tier tests.

Any other server or test change runs **Fast**. That includes hosting,
identity, persistence, realtime, `Program.cs`, appsettings, pure catalog JSON
under `server/AFKRaiders.Server/Content/Activities/**` and ordinary test files.
Pure activity content is still required to run the activity linter and its
fixture suite; the Fast server tier also runs the pinned Hub narration
fingerprint test and the narration compatibility fingerprint test. This is the
cheapest tier that preserves both content checks without expanding a JSON-only
addition into the long gameplay matrices.

Override the automatic choice with one flag:

```powershell
node tools\copilot\verify-change-set.mjs --full        # force Full
node tools\copilot\verify-change-set.mjs --fast        # force Fast
node tools\copilot\verify-change-set.mjs --build-only  # compile only (old --fast behavior)
```

Any other argument is rejected, so a mistyped flag cannot silently fall back
to the automatic choice.

Run Full (automatically or with `--full`) before merging any slice that
touches server gameplay, rules, balance or narration. To reproduce a tier
outside the verifier, run the `dotnet test` command from the table. A plain
Debug `dotnet test` still runs every test except the env-gated parity matrix,
but it is several times slower. Full-tier matrices run their independent
seeded simulations on one shared, longest-first worker pool
(`ParallelRuns` in `TestTier.cs`, sized to the processor count; override with
`AFK_TEST_WORKERS`). Worker count only affects scheduling, never results.
A run must not start nested `ParallelRuns` work; the pool rejects it.

Full-tier tests in G6RiskReward, HighReadinessGate and DiaryVariety share one
cached batch per class. As a result, running a single Full test with
`--filter` runs that class's whole batch: about 2-6 minutes on the reference
laptop instead of the one case. This trades focused-run latency for one
simulation per seed in the full suite. To iterate on one case, temporarily
narrow the batch inputs locally, but do not commit the narrowed inputs.

The repository hook uses staged files for `git commit` and branch plus current
worktree files for `gh pr create`. It always runs the **Fast** tier so
release operations remain bounded. Its `timeoutSec` is 300: Fast measured
63 seconds on the reference laptop, and the budget also covers a cold Release
build and the web build. It does not run Full, even for gameplay
paths, so run the verifier yourself before the final handoff when Full is
selected. The hook is deliberately a guard, not an auto-approval mechanism: a
failing check denies the tool call, while a passing check leaves the normal
Copilot approval policy unchanged.

The hook recognizes direct `git commit` and `gh pr create` commands. It rejects
compound shell commands, `git commit -a`/`-am`, and path-specific commits:
stage the exact files in a separate tool call, then commit the index without
path arguments. For staged releases, the hook also rejects unstaged or
untracked changes in a selected validation suite when the worktree would no
longer match the staged snapshot. Deleted server, web and tooling paths still
select their suites, while deleted customization files are skipped by the
syntax parser.

To create a PR with a multiline body, write the body file in a separate tool
call, then run `gh pr create --body-file <path>`.

Manual repository operations and specialized non-shell tools are still covered
by running the verifier yourself.

## Programmatic one-shot patterns

Use programmatic mode for repeatable, bounded operations rather than extending
a 15-turn interactive session.

Review only the branch diff:

```powershell
copilot -p '/review the changes on this branch compared to main. Focus on correctness, scope drift and missing tests.' -s --allow-tool='shell(git:*)'
```

Run the read-only repository invariant agent:

```powershell
copilot --agent afk-invariant-reviewer -p 'Review the proposed changes and report blockers, exact test surfaces and checkpoint conflicts. Do not edit.' -s
```

Diagnose one CI job with an exact URL:

```powershell
copilot -p 'Diagnose this failed GitHub Actions job, identify the first causal failure and stop with a proposed fix: <job-url>' -s --assisted-approval --no-ask-user
```

Keep permissions narrow. Do not use `--allow-all-tools` for normal repository
work; explicitly scope git, shell, write or MCP access to the one-shot task.
