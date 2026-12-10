import test from "node:test";
import assert from "node:assert/strict";

import {
  classifyChangedFiles,
  extractHookCommand,
  releaseVerificationMode,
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
  assert.deepEqual(result.customizations, [".github/skills/afk-slice/SKILL.md"]);
});

test("classifyChangedFiles does not run application suites for docs only", () => {
  const result = classifyChangedFiles(["docs/UX-3-report.md", "README.md"]);

  assert.equal(result.server, false);
  assert.equal(result.web, false);
  assert.equal(result.tooling, false);
  assert.deepEqual(result.customizations, []);
});
