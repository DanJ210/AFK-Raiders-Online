# Copilot CLI workflow

This repository adds focused Copilot CLI customizations for the recurring
slice, review, validation and PR workflows. The stable rules remain in
[`.github/copilot-instructions.md`](../.github/copilot-instructions.md); the
components below carry process-specific detail only when relevant.

## Components

| Component | Use |
| --- | --- |
| `/afk-slice` | Start a bounded design, implementation, review or handoff slice from the authoritative ledger. |
| `afk-invariant-reviewer` | Read-only preflight of a proposed multi-file change against product, ownership, determinism, privacy and progress invariants. |
| `tools\copilot\verify-change-set.mjs` | Select server tests, the web build, tooling checks and whitespace checks from the current changed files. |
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

## Validate before a handoff or release operation

Run from the repository root:

```powershell
node tools\copilot\verify-change-set.mjs
```

The verifier inspects staged, unstaged and untracked files:

- server or test changes run the server test project;
- web changes run the production build;
- skill, agent, hook or verifier changes validate customization syntax and
  run the verifier's focused tests;
- all changes run whitespace checks.

For a bounded preflight that compiles server code instead of running the full
server suite, add `--fast`:

```powershell
node tools\copilot\verify-change-set.mjs --fast
```

The repository hook uses staged files for `git commit` and branch plus current
worktree files for `gh pr create`. It automatically uses the fast gate so
release operations remain bounded. Run the command without `--fast` before the
final handoff when the full server suite is in scope. The hook is deliberately
a guard, not an auto-approval mechanism: a failing check denies the tool call,
while a passing check leaves the normal Copilot approval policy unchanged.

The hook recognizes direct `git commit` and `gh pr create` commands. It rejects
compound shell commands, `git commit -a`/`-am`, and path-specific commits:
stage the exact files in a separate tool call, then commit the index without
path arguments. For staged releases, the hook also rejects unstaged or
untracked changes in a selected validation suite when the worktree would no
longer match the staged snapshot. Deleted server, web and tooling paths still
select their suites, while deleted customization files are skipped by the
syntax parser.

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
