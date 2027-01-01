import test from "node:test";
import assert from "node:assert/strict";

import {
  analyzeReleaseCommand,
  branchDiffRange,
  classifyChangedFiles,
  extractHookCommand,
  isolatedTestEnvironment,
  MAX_ARCHIVE_MARKDOWN_BYTES,
  MAX_EVIDENCE_CSV_BYTES,
  MAX_MARKDOWN_BYTES,
  MAX_NON_REFERENCE_IMAGE_BYTES,
  MAX_STAGED_FILE_BYTES,
  MAX_UI_REFERENCE_IMAGE_BYTES,
  parseServerTier,
  releaseVerificationMode,
  repositoryHygieneViolations,
  isBuildOutputPath,
  serverTestArguments,
  serverTestTier,
  stagedSnapshotHazard,
  validateCustomizationContent,
} from "./verify-change-set.mjs";

test("branch verification falls back to the last commit when no main branch is available", () => {
  assert.equal(branchDiffRange("abc123"), "abc123...HEAD");
  assert.equal(branchDiffRange(null), "HEAD^..HEAD");
});

test("repository hygiene recognizes build and test output paths", () => {
  for (const file of [
    "artifacts/combined/server.dll",
    "src/project/bin/Debug/file.dll",
    "tests\\Project\\OBJ\\Debug\\file.dll",
    "TestResults/result.trx",
    "tests/coverage.trx",
    "web/test-results/failure/trace.zip",
    "web/playwright-report/index.html",
    "web/blob-report/report.zip",
    "web/dist/assets/app.js",
    "web/node_modules/package/index.js",
  ]) {
    assert.equal(isBuildOutputPath(file), true, file);
  }

  assert.equal(isBuildOutputPath("docs/screenshots/ui-surface/home.png"), false);
  assert.equal(isBuildOutputPath("src/Domain/BinaryValue.cs"), false);
});

test("repository hygiene allows exactly 5 MiB and rejects larger staged blobs", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      { status: "A", path: "docs/exact-limit.bin", size: MAX_STAGED_FILE_BYTES },
    ]),
    []
  );

  assert.match(
    repositoryHygieneViolations([
      { status: "M", path: "docs/too-large.bin", size: MAX_STAGED_FILE_BYTES + 1 },
    ])[0],
    /5242881 bytes exceeds the 5 MiB limit/u
  );
});

test("repository hygiene allows output deletions but rejects staged additions and modifications", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      { status: "D", path: "artifacts/hub1/Debug/large.dll", size: null },
    ]),
    []
  );

  const violations = repositoryHygieneViolations([
    { status: "A", path: "artifacts/combined/server.dll", size: 12 },
    { status: "M", path: "src\\bin\\Debug\\server.dll", size: 12 },
  ]);
  assert.equal(violations.length, 2);
  assert.ok(violations.every((violation) => /generated build\/test output/u.test(violation)));
});

test("repository hygiene rejects tracked videos and large non-reference images", () => {
  const violations = repositoryHygieneViolations([
    { status: "A", path: "docs/evidence/demo.webm", size: 12 },
    { status: "M", path: "docs/evidence/demo.MP4", size: 12 },
    {
      status: "A",
      path: "docs/evidence/capture.png",
      size: MAX_NON_REFERENCE_IMAGE_BYTES + 1,
    },
    {
      status: "A",
      path: "docs/evidence/diagram.svg",
      size: MAX_NON_REFERENCE_IMAGE_BYTES + 1,
    },
  ]);

  assert.equal(violations.length, 4);
  assert.match(violations[0], /video evidence cannot be committed/u);
  assert.match(violations[1], /video evidence cannot be committed/u);
  assert.match(violations[2], /exceeds the 500 KB limit/u);
  assert.match(violations[3], /exceeds the 500 KB limit/u);
});

test("repository hygiene applies curated UI reference image limits", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      {
        status: "A",
        path: "docs/capture.png",
        size: MAX_NON_REFERENCE_IMAGE_BYTES,
      },
      {
        status: "A",
        path: "docs/ui-reference/home.webp",
        size: MAX_UI_REFERENCE_IMAGE_BYTES - 1,
      },
    ]),
    []
  );

  assert.match(
    repositoryHygieneViolations([
      {
        status: "A",
        path: "docs/ui-reference/home.webp",
        size: MAX_UI_REFERENCE_IMAGE_BYTES,
      },
    ])[0],
    /not under the 300 KB UI reference limit/u
  );
});

test("repository hygiene bounds Markdown with an archive exemption", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      { status: "A", path: "docs/report.md", size: MAX_MARKDOWN_BYTES },
      {
        status: "M",
        path: "docs/archive/history.md",
        size: MAX_ARCHIVE_MARKDOWN_BYTES,
      },
      {
        status: "D",
        path: "docs/retired.md",
        size: null,
      },
    ]),
    []
  );

  const violations = repositoryHygieneViolations([
    { status: "A", path: "docs/report.md", size: MAX_MARKDOWN_BYTES + 1 },
    {
      status: "M",
      path: "docs/archive/history.md",
      size: MAX_ARCHIVE_MARKDOWN_BYTES + 1,
    },
  ]);
  assert.equal(violations.length, 2);
  assert.match(violations[0], /exceeds the 200 KB Markdown limit/u);
  assert.match(violations[1], /exceeds the 1 MB docs\/archive Markdown limit/u);
});

test("repository hygiene bounds tracked evidence CSV files", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      {
        status: "A",
        path: "docs/evidence/sample.csv",
        size: MAX_EVIDENCE_CSV_BYTES,
      },
      {
        status: "A",
        path: "other/sample.csv",
        size: MAX_EVIDENCE_CSV_BYTES + 1,
      },
    ]),
    []
  );

  assert.match(
    repositoryHygieneViolations([
      {
        status: "M",
        path: "docs/evidence/ACTIVITY-KO-0/rows.csv",
        size: MAX_EVIDENCE_CSV_BYTES + 1,
      },
    ])[0],
    /exceeds the 1 MB evidence CSV limit/u
  );
});

test("repository hygiene allows deletion of legacy media evidence", () => {
  assert.deepEqual(
    repositoryHygieneViolations([
      { status: "D", path: "docs/screenshots/demo.webm", size: null },
      { status: "D", path: "docs/screenshots/capture.png", size: null },
    ]),
    []
  );
});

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

test("activity content changes select the linter and its tests", () => {
  for (const file of [
    "server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json",
    "server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json",
    "server/AFKRaiders.Server/Content/ActivityContent.cs",
    "tools/validate-activity-content.mjs",
    "tools/validate-activity-content.test.mjs",
  ]) {
    const result = classifyChangedFiles([file]);
    assert.equal(result.activityContent, true, file);
  }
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

test("server tier selects Full for gameplay, narration, rules and Full-tier test changes", () => {
  for (const file of [
    "server/AFKRaiders.Server/Domain/RaidSimulation.cs",
    "server/AFKRaiders.Server/Domain/RaidCoordinator.cs",
    "server/AFKRaiders.Server/Domain/DiaryEventRouting.cs",
    "server/AFKRaiders.Server/Domain/DiaryPacingState.cs",
    "server/AFKRaiders.Server/Domain/BalanceExperimentRules.cs",
    "server/AFKRaiders.Server/Domain/RaidNarrator.cs",
    "server/AFKRaiders.Server/Content/ActivityContent.cs",
    "server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json",
    "server/AFKRaiders.Server/Content/Activities/ActivityCatalogHelper.cs",
    "server/AFKRaiders.Server/Content/narration-catalog.json",
    "server/AFKRaiders.Server/Content/aside-pool-catalog.json",
    "server/AFKRaiders.Server/AI/TemplateNarrativeGenerator.cs",
    "server/AFKRaiders.Server/AFKRaiders.Server.csproj",
    "tests/AFKRaiders.Server.Tests/G6RiskRewardTests.cs",
    "tests/AFKRaiders.Server.Tests/BalanceMeasurementTests.cs",
    "tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs",
    "tests/AFKRaiders.Server.Tests/TestTier.cs",
    "tests/AFKRaiders.Server.Tests/AFKRaiders.Server.Tests.csproj",
    "Directory.Build.props",
  ]) {
    const categories = classifyChangedFiles([file]);
    assert.equal(categories.fullServerTier, true, file);
    assert.equal(serverTestTier(categories), "full", file);
  }

  const tagged = classifyChangedFiles(
    ["tests/AFKRaiders.Server.Tests/NewMatrixTests.cs"],
    () => "[Trait(TestTier.Category, TestTier.Full)]"
  );
  assert.equal(serverTestTier(tagged), "full");

  for (const file of ["tests/Directory.Build.props", "server/AFKRaiders.Server/Directory.Build.targets"]) {
    assert.equal(classifyChangedFiles([file]).server, true, file);
    assert.equal(serverTestTier(classifyChangedFiles([file])), "full", file);
  }

  const deleted = classifyChangedFiles(["tests/AFKRaiders.Server.Tests/RemovedMatrixTests.cs"], () => null);
  assert.equal(serverTestTier(deleted), "full");
});

test("pure activity catalog JSON selects Fast with content validation", () => {
  for (const file of [
    "server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json",
    "server/AFKRaiders.Server/Content/Activities/raid/new-activity.json",
  ]) {
    const categories = classifyChangedFiles([file]);
    assert.equal(categories.activityContent, true, file);
    assert.equal(categories.fullServerTier, false, file);
    assert.equal(serverTestTier(categories), "fast", file);
  }
});

test("server test environment strips inherited report switches", () => {
  const env = isolatedTestEnvironment({
    PATH: "bin",
    AFK_TEST_WORKERS: "4",
    AFK_S61_SEEDS: "1",
    AFK_LIFE1A_CSV: "life.csv",
    AFK_BALANCE_REPORT_PATH: "x",
    AFK_ECON3B_TUNE: "1",
    AFK_FIX1_DIARY_SAMPLE_PATH: "y",
  });

  assert.deepEqual(env, { PATH: "bin", AFK_TEST_WORKERS: "4" });
});

test("server tier selects Fast for other server changes and nothing for docs", () => {
  for (const file of [
    "server/AFKRaiders.Server/Program.cs",
    "server/AFKRaiders.Server/Hosting/RaidHostedService.cs",
    "server/AFKRaiders.Server/Persistence/SqlRaidStore.cs",
    "server/AFKRaiders.Server/appsettings.json",
    "tests/AFKRaiders.Server.Tests/IdentityTests.cs",
  ]) {
    assert.equal(serverTestTier(classifyChangedFiles([file], () => "[Fact]")), "fast", file);
  }

  assert.equal(serverTestTier(classifyChangedFiles(["docs/notes.md"])), null);
  assert.equal(serverTestTier(classifyChangedFiles(["docs/notes.md"]), "full"), null);
});

test("server tier flags override the automatic choice", () => {
  const fullChange = classifyChangedFiles(["server/AFKRaiders.Server/Domain/RaidSimulation.cs"]);
  const fastChange = classifyChangedFiles(["server/AFKRaiders.Server/Program.cs"]);

  assert.equal(parseServerTier(["node", "verify"]), "auto");
  assert.equal(parseServerTier(["node", "verify", "--full"]), "full");
  assert.equal(parseServerTier(["node", "verify", "--fast"]), "fast");
  assert.equal(parseServerTier(["node", "verify", "--build-only"]), "build");
  assert.throws(() => parseServerTier(["node", "verify", "--fast", "--full"]), /choose one/u);
  assert.throws(() => parseServerTier(["node", "verify", "--ful"]), /unknown argument --ful/u);
  assert.equal(serverTestTier(fullChange, "fast"), "fast");
  assert.equal(serverTestTier(fastChange, "full"), "full");
  assert.equal(serverTestTier(fastChange, "build"), "build");
  assert.throws(() => serverTestTier(fastChange, "quick"), /unknown server test tier/u);
});

test("server tier commands exclude only the Full category from Fast", () => {
  assert.deepEqual(serverTestArguments("fast").slice(-2), ["--filter", "Category!=Full"]);
  assert.equal(serverTestArguments("full").includes("--filter"), false);
  assert.equal(serverTestArguments("build")[0], "build");
});
