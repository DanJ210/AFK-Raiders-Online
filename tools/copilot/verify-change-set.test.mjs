import test from "node:test";
import assert from "node:assert/strict";

import {
  analyzeReleaseCommand,
  classifyChangedFiles,
  extractHookCommand,
  releaseVerificationMode,
  stagedSnapshotHazard,
  validateCustomizationContent,
} from "./verify-change-set.mjs";

test("extractHookCommand reads shell hook commands", () => {
  assert.equal(
    extractHookCommand({ toolName: "shell", toolArgs: { command: "git commit -m test" } }),
    "git commit -m test"
  );
  assert.equal(extractHookCommand({ toolName: "read", toolArgs: { path: "README.md" } }), "");
});

test("releaseVerificationMode recognizes release mutations only", () => {
  assert.equal(releaseVerificationMode("git commit -m test"), "staged");
  assert.equal(releaseVerificationMode("git -c core.editor=true commit --amend"), "staged");
  assert.equal(releaseVerificationMode("gh pr create --fill"), "branch");
  assert.equal(releaseVerificationMode("git diff --check"), null);
  assert.equal(releaseVerificationMode("git push origin main"), null);
});

test("release analysis rejects commands that do not match the staged snapshot", () => {
  for (const command of [
    "git commit -am test",
    "git commit -a -m test",
    "git commit --all=true -m test",
    "git commit README.md -m test",
    "git add . && git commit -m test",
    "git add .\ngit commit -m test",
    'git commit -m "$(git add .)"',
    "git commit -m test; git status",
  ]) {
    const analysis = analyzeReleaseCommand(command);
    assert.equal(analysis.mode, "staged", command);
    assert.ok(analysis.reason, command);
  }

  assert.equal(analyzeReleaseCommand('git commit -m "docs: update a & b"').reason, null);
});

test("classifyChangedFiles selects only relevant validation", () => {
  const result = classifyChangedFiles([
    "README.md",
    ".github/skills/afk-slice/SKILL.md",
    "server\\AFKRaiders.Server\\Program.cs",
    "web\\src\\App.vue",
  ]);

  assert.equal(result.server, true);
  assert.equal(result.web, true);
  assert.equal(result.tooling, true);
  assert.equal(result.uiSurface, true);
  assert.deepEqual(result.customizations, [".github/skills/afk-slice/SKILL.md"]);
});

test("classifyChangedFiles does not run application suites for docs only", () => {
  const result = classifyChangedFiles(["docs/UX-3-report.md", "README.md"]);

  assert.equal(result.server, false);
  assert.equal(result.web, false);
  assert.equal(result.tooling, false);
  assert.equal(result.uiSurface, false);
  assert.deepEqual(result.customizations, []);
});

test("classifyChangedFiles keeps deletions eligible for validation", () => {
  const result = classifyChangedFiles([
    "server/AFKRaiders.Server/DeletedRule.cs",
    "web/src/components/DeletedPanel.vue",
    ".github/hooks/removed-hook.json",
  ]);

  assert.equal(result.server, true);
  assert.equal(result.web, true);
  assert.equal(result.tooling, true);
  assert.equal(result.uiSurface, true);
  assert.deepEqual(result.customizations, [".github/hooks/removed-hook.json"]);
});

test("staged verification rejects dirty inputs for selected suites", () => {
  const selected = classifyChangedFiles(["tools/copilot/verify-change-set.mjs"]);
  const dirtyDocs = classifyChangedFiles(["docs/notes.md"]);
  const dirtyTooling = classifyChangedFiles(["tools/copilot/other.mjs"]);
  const stagedServer = classifyChangedFiles([
    "server/AFKRaiders.Server/Domain/RaidCoordinator.cs",
  ]);
  const unstagedWeb = classifyChangedFiles(["web/src/App.vue"]);

  assert.equal(stagedSnapshotHazard(selected, dirtyDocs), null);
  assert.match(stagedSnapshotHazard(selected, dirtyTooling), /tooling/u);
  assert.match(
    stagedSnapshotHazard(stagedServer, unstagedWeb),
    /uiSurface/u,
  );
});

test("customization validation accepts valid content and rejects broken content", () => {
  validateCustomizationContent(
    ".github/skills/example/SKILL.md",
    "---\nname: example\ndescription: Example skill\n---\nBody\n"
  );
  validateCustomizationContent(
    ".github/hooks/example.json",
    '{"version":1,"hooks":{"preToolUse":[]}}'
  );
  assert.throws(
    () => validateCustomizationContent(".github/skills/example/SKILL.md", "Missing metadata"),
    /frontmatter/u
  );
});

test("UI surface guard follows presentation-sensitive source paths", () => {
  for (const file of [
    "web/src/App.vue",
    "web/src/components/RecordsTab.vue",
    "web/src/components/PinnedTopBar.vue",
    "web/src/ux3.ts",
    "web/src/style.css",
    "web/tests/ui-surface-manifest.json",
    "server/AFKRaiders.Server/Domain/RaidCoordinator.cs",
    "server/AFKRaiders.Server/Domain/PresentationViews.cs",
    "server/AFKRaiders.Server/Domain/RaidSimulation.cs",
  ]) {
    assert.equal(classifyChangedFiles([file]).uiSurface, true, file);
  }
  assert.equal(
    classifyChangedFiles(["web/src/journal.ts"]).uiSurface,
    false,
  );
});
