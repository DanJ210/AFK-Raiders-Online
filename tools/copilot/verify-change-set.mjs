import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { createHash } from "node:crypto";
import { spawnSync } from "node:child_process";
import { fileURLToPath, pathToFileURL } from "node:url";

const scriptPath = fileURLToPath(import.meta.url);
export const repositoryRoot = path.resolve(path.dirname(scriptPath), "..", "..");
export const MAX_STAGED_FILE_BYTES = 5 * 1024 * 1024;
export const MAX_NON_REFERENCE_IMAGE_BYTES = 500_000;
export const MAX_UI_REFERENCE_IMAGE_BYTES = 300_000;
export const MAX_MARKDOWN_BYTES = 200_000;
export const MAX_ARCHIVE_MARKDOWN_BYTES = 1_000_000;
export const MAX_EVIDENCE_CSV_BYTES = 1_000_000;

function outputLines(value) {
  return String(value ?? "")
    .split(/\r?\n/u)
    .map((line) => line.trimEnd())
    .filter(Boolean);
}

function run(command, args, options = {}) {
  const result = spawnSync(command, args, {
    cwd: options.cwd ?? repositoryRoot,
    encoding: "utf8",
    shell: options.shell ?? false,
    env: options.env ?? process.env,
    windowsHide: true,
    maxBuffer: 64 * 1024 * 1024,
  });

  if (result.error) {
    throw result.error;
  }

  return {
    code: result.status ?? 1,
    stdout: result.stdout ?? "",
    stderr: result.stderr ?? "",
  };
}

function git(args, options = {}) {
  const result = run("git", args, options);
  if (result.code !== 0) {
    const detail = outputLines(result.stderr).join(" ") || `git ${args.join(" ")} failed`;
    throw new Error(detail);
  }

  return outputLines(result.stdout);
}

function tryGit(args, options = {}) {
  const result = run("git", args, options);
  return result.code === 0 ? outputLines(result.stdout) : null;
}

function gitRaw(args, options = {}) {
  const result = run("git", args, options);
  if (result.code !== 0) {
    const detail = outputLines(result.stderr).join(" ") || `git ${args.join(" ")} failed`;
    throw new Error(detail);
  }

  return result.stdout ?? "";
}

export function extractHookCommand(input) {
  if (!input || typeof input !== "object") {
    return "";
  }

  const toolArgs = input.toolArgs;
  if (!toolArgs || typeof toolArgs !== "object") {
    return "";
  }

  return typeof toolArgs.command === "string" ? toolArgs.command : "";
}

function tokenizeShellCommand(command) {
  const words = [];
  let word = "";
  let quote = null;
  let escaped = false;
  let compound = false;

  function finishWord() {
    if (word.length) {
      words.push(word);
      word = "";
    }
  }

  for (let index = 0; index < command.length; index += 1) {
    const character = command[index];

    if (escaped) {
      word += character;
      escaped = false;
      continue;
    }

    if (quote) {
      if (character === quote) {
        quote = null;
      } else if (character === "\\" && quote === "\"") {
        escaped = true;
      } else if (
        quote === "\"" &&
        (character === "`" || (character === "$" && command[index + 1] === "("))
      ) {
        compound = true;
        word += character;
      } else {
        word += character;
      }
      continue;
    }

    if (character === "'" || character === "\"") {
      quote = character;
    } else if (character === "\\") {
      escaped = true;
    } else if (
      character === "`" ||
      (character === "$" && command[index + 1] === "(") ||
      (character === "<" && command[index + 1] === "(") ||
      (character === ">" && command[index + 1] === "(")
    ) {
      compound = true;
      word += character;
    } else if (character === "\n" || character === "\r") {
      compound = true;
      finishWord();
    } else if (/\s/u.test(character)) {
      finishWord();
    } else if (/[;&|]/u.test(character)) {
      compound = true;
      finishWord();
    } else {
      word += character;
    }
  }

  if (escaped) {
    word += "\\";
  }
  finishWord();
  return { words, compound };
}

function commandName(value) {
  return String(value ?? "").split(/[\\/]/u).pop()?.toLowerCase();
}

function unsupportedCommitArgument(argument) {
  const lower = argument.toLowerCase();
  if (lower === "--") {
    return "pathspecs";
  }

  if (
    lower === "--all" ||
    lower.startsWith("--all=") ||
    lower === "--include" ||
    lower.startsWith("--include=") ||
    lower === "--only" ||
    lower.startsWith("--only=") ||
    lower === "--interactive" ||
    lower === "--patch" ||
    lower === "--pathspec-from-file" ||
    lower.startsWith("--pathspec-from-file=") ||
    /^-(?=[^-]*a)[^-]+$/u.test(argument) ||
    /^-[a-z]*[iop][a-z]*$/iu.test(argument)
  ) {
    return "worktree or path-inclusive options";
  }

  return null;
}

export function analyzeReleaseCommand(command) {
  if (typeof command !== "string") {
    return { mode: null, reason: null };
  }

  const { words, compound } = tokenizeShellCommand(command);
  const gitIndex = words.findIndex((word) => commandName(word) === "git" || commandName(word) === "git.exe");
  const commitIndex = gitIndex < 0
    ? -1
    : words.findIndex((word, index) => index > gitIndex && word.toLowerCase() === "commit");
  const ghIndex = words.findIndex((word) => commandName(word) === "gh" || commandName(word) === "gh.exe");
  const isPullRequestCreate =
    ghIndex >= 0 &&
    words[ghIndex + 1]?.toLowerCase() === "pr" &&
    words[ghIndex + 2]?.toLowerCase() === "create";

  if (commitIndex < 0 && !isPullRequestCreate) {
    return { mode: null, reason: null };
  }

  if (compound) {
    return {
      mode: commitIndex >= 0 ? "staged" : "branch",
      reason: "the hook cannot safely verify a compound shell command; run release steps separately",
    };
  }

  if (commitIndex >= 0) {
    const optionsWithValues = new Set([
      "-m",
      "--message",
      "-F",
      "--file",
      "-C",
      "--reuse-message",
      "-c",
      "--reedit-message",
      "--author",
      "--date",
      "-t",
      "--template",
      "--cleanup",
      "--fixup",
      "--squash",
      "--trailer",
    ]);
    const argumentsAfterCommit = words.slice(commitIndex + 1);

    for (let index = 0; index < argumentsAfterCommit.length; index += 1) {
      const argument = argumentsAfterCommit[index];
      const unsupported = unsupportedCommitArgument(argument);
      if (unsupported) {
        return {
          mode: "staged",
          reason: `git commit uses ${unsupported}; stage the exact files in a separate tool call first`,
        };
      }

      if (optionsWithValues.has(argument)) {
        index += 1;
        continue;
      }

      if (!argument.startsWith("-")) {
        return {
          mode: "staged",
          reason: "git commit has a path argument; stage the exact files in a separate tool call first",
        };
      }
    }

    return { mode: "staged", reason: null };
  }

  return { mode: "branch", reason: null };
}

export function releaseVerificationMode(command) {
  const analysis = analyzeReleaseCommand(command);
  return analysis.reason ? null : analysis.mode;
}

function mergeUnique(paths) {
  return [...new Set(paths.filter(Boolean).map((value) => value.replaceAll("\\", "/")))].sort();
}

function branchBase() {
  const originMain = tryGit(["rev-parse", "--verify", "origin/main"]);
  const main = originMain ?? tryGit(["rev-parse", "--verify", "main"]);
  if (!main?.length) {
    return null;
  }

  const mergeBase = tryGit(["merge-base", "HEAD", main[0]]);
  return mergeBase?.[0] ?? null;
}

export function branchDiffRange(base) {
  return base ? `${base}...HEAD` : "HEAD^..HEAD";
}

export function collectChangedFiles(mode) {
  if (mode === "staged") {
    return mergeUnique(
      git(["diff", "--cached", "--name-only", "--no-renames", "--diff-filter=ACMRD"])
    );
  }

  if (mode === "branch") {
    const base = branchBase();
    if (!base) {
      return mergeUnique([
        ...collectChangedFiles("all"),
        ...git([
          "diff",
          "--name-only",
          "--no-renames",
          "--diff-filter=ACMRD",
          branchDiffRange(base),
        ]),
      ]);
    }

    return mergeUnique([
      ...git([
        "diff",
        "--name-only",
        "--no-renames",
        "--diff-filter=ACMRD",
        branchDiffRange(base),
      ]),
      ...collectChangedFiles("all"),
    ]);
  }

  return mergeUnique([
    ...git(["diff", "--name-only", "--no-renames", "--diff-filter=ACMRD"]),
    ...git(["diff", "--cached", "--name-only", "--no-renames", "--diff-filter=ACMRD"]),
    ...git(["ls-files", "--others", "--exclude-standard"]),
  ]);
}

function collectUnstagedFiles() {
  return mergeUnique([
    ...git(["diff", "--name-only", "--no-renames", "--diff-filter=ACMRD"]),
    ...git(["ls-files", "--others", "--exclude-standard"]),
  ]);
}

function parseNameStatus(output) {
  const fields = String(output ?? "").split("\0");
  const entries = [];
  for (let index = 0; index + 1 < fields.length; index += 2) {
    if (!fields[index] || !fields[index + 1]) {
      continue;
    }

    entries.push({ status: fields[index], path: fields[index + 1] });
  }
  return entries;
}

function readEntrySize(file, revision) {
  if (!revision) {
    return Number(git(["cat-file", "-s", `:${file}`])[0]);
  }

  return Number(git(["cat-file", "-s", `${revision}:${file}`])[0]);
}

function sizedEntries(output, revision) {
  return parseNameStatus(output).map((entry) => ({
    ...entry,
    size: entry.status === "D" ? null : readEntrySize(entry.path, revision),
  }));
}

function stagedRepositoryHygieneEntries() {
  return sizedEntries(
    gitRaw([
      "diff",
      "--cached",
      "--name-status",
      "-z",
      "--no-renames",
      "--diff-filter=ACMRD",
    ])
  );
}

function branchRepositoryHygieneEntries() {
  const base = branchBase();
  return sizedEntries(
    gitRaw([
      "diff",
      "--name-status",
      "-z",
      "--no-renames",
      "--diff-filter=ACMRD",
      branchDiffRange(base),
    ]),
    "HEAD"
  );
}

const generatedPathSegments = new Set([
  "artifacts",
  "bin",
  "obj",
  "testresults",
  "test-results",
  "playwright-report",
  "blob-report",
  "node_modules",
  "dist",
]);

export function isBuildOutputPath(file) {
  const normalized = String(file ?? "").replaceAll("\\", "/").replace(/^\.\/+/u, "");
  const segments = normalized.toLowerCase().split("/");
  return normalized.toLowerCase().endsWith(".trx") ||
    segments.some((segment) => generatedPathSegments.has(segment));
}

const videoExtensions = new Set([".webm", ".mp4"]);
const imageExtensions = new Set([
  ".avif",
  ".bmp",
  ".gif",
  ".ico",
  ".jpeg",
  ".jpg",
  ".png",
  ".svg",
  ".tif",
  ".tiff",
  ".webp",
]);

function fileExtension(file) {
  const normalized = String(file ?? "").replaceAll("\\", "/").toLowerCase();
  const dot = normalized.lastIndexOf(".");
  return dot >= 0 ? normalized.slice(dot) : "";
}

export function repositoryHygieneViolations(entries, maximumBytes = MAX_STAGED_FILE_BYTES) {
  const violations = [];
  for (const entry of entries) {
    if (entry.status === "D") {
      continue;
    }

    const normalized = String(entry.path ?? "").replaceAll("\\", "/");
    const extension = fileExtension(normalized);
    if (isBuildOutputPath(normalized)) {
      violations.push(`${normalized}: generated build/test output cannot be committed`);
    }
    if (videoExtensions.has(extension)) {
      violations.push(`${normalized}: video evidence cannot be committed; attach it to a PR`);
    }
    if (
      imageExtensions.has(extension) &&
      Number.isFinite(entry.size) &&
      !normalized.toLowerCase().startsWith("docs/ui-reference/") &&
      entry.size > MAX_NON_REFERENCE_IMAGE_BYTES
    ) {
      violations.push(
        `${normalized}: ${entry.size} bytes exceeds the 500 KB limit outside docs/ui-reference`,
      );
    }
    if (
      imageExtensions.has(extension) &&
      Number.isFinite(entry.size) &&
      normalized.toLowerCase().startsWith("docs/ui-reference/") &&
      entry.size >= MAX_UI_REFERENCE_IMAGE_BYTES
    ) {
      violations.push(
        `${normalized}: ${entry.size} bytes is not under the 300 KB UI reference limit`,
      );
    }
    if (
      extension === ".md" &&
      Number.isFinite(entry.size) &&
      normalized.toLowerCase().startsWith("docs/archive/")
    ) {
      if (entry.size > MAX_ARCHIVE_MARKDOWN_BYTES) {
        violations.push(
          `${normalized}: ${entry.size} bytes exceeds the 1 MB docs/archive Markdown limit`,
        );
      }
    } else if (
      extension === ".md" &&
      Number.isFinite(entry.size) &&
      entry.size > MAX_MARKDOWN_BYTES
    ) {
      violations.push(
        `${normalized}: ${entry.size} bytes exceeds the 200 KB Markdown limit`,
      );
    }
    if (
      extension === ".csv" &&
      Number.isFinite(entry.size) &&
      normalized.toLowerCase().startsWith("docs/evidence/") &&
      entry.size > MAX_EVIDENCE_CSV_BYTES
    ) {
      violations.push(
        `${normalized}: ${entry.size} bytes exceeds the 1 MB evidence CSV limit`,
      );
    }
    if (Number.isFinite(entry.size) && entry.size > maximumBytes) {
      violations.push(`${normalized}: ${entry.size} bytes exceeds the 5 MiB limit`);
    }
  }
  return violations;
}

function repositoryHygieneCheck(mode) {
  const entries = [...stagedRepositoryHygieneEntries()];
  if (mode === "branch") {
    entries.push(...branchRepositoryHygieneEntries());
  }

  const violations = repositoryHygieneViolations(entries);
  return {
    label: "repository hygiene (generated paths, media and file-size limits)",
    code: violations.length ? 1 : 0,
    detail: violations.join("\n"),
  };
}

// Server test tiers (docs/COPILOT_WORKFLOW.md). Full adds the long measurement, parity and frozen-hash
// matrices tagged [Trait("Category", "Full")] plus the S6-1 parity hash; Fast excludes them.
export const S61_PARITY_SHA256 =
  "EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D";
const fullTierTrait = "TestTier.Full";
const fullTierPathPatterns = [
  // Gameplay, rules/balance, narration and Diary routing/pacing. Pure
  // Content/Activities catalog JSON stays Fast; schema/loader work below is still Full.
  /^server\/AFKRaiders\.Server\/(?:Domain|AI)\//u,
  /^server\/AFKRaiders\.Server\/Content\/(?!Activities\/)/u,
  /^server\/AFKRaiders\.Server\/Content\/Activities\/activity-definition\.schema\.json$/u,
  /^server\/AFKRaiders\.Server\/Content\/Activities\/(?!.*\.json$).+$/u,
  /^server\/AFKRaiders\.Server\/AFKRaiders\.Server\.csproj$/u,
  // Full-tier matrices, their shared helpers and the test project.
  /^tests\/AFKRaiders\.Server\.Tests\/(?:G6RiskRewardTests|HighReadinessGateTests|DiaryVarietyTests|BalanceMeasurementTests|NarrationCompatibilityTests|FingerprintCulture|TestTier)\.cs$/u,
  /^tests\/AFKRaiders\.Server\.Tests\/[^/]+\.csproj$/u,
  /^(?:[^/]+\.slnx|global\.json)$/u,
  /(?:^|\/)Directory\.(?:Build|Packages)\.(?:props|targets)$/u,
];

// content: the changed test file's text, null when it was deleted, or undefined when not read.
// A deleted test file may have carried Full-tier tests, so it selects Full conservatively.
export function requiresFullServerTier(file, content = undefined) {
  if (fullTierPathPatterns.some((pattern) => pattern.test(file))) {
    return true;
  }

  if (!/^tests\/.*\.cs$/u.test(file)) {
    return false;
  }

  return content === null || (typeof content === "string" && content.includes(fullTierTrait));
}

// tier: "auto" (default), "fast", "full" or "build" (compile only).
export function serverTestTier(categories, tier = "auto") {
  if (!categories.server) {
    return null;
  }

  if (tier === "auto") {
    return categories.fullServerTier ? "full" : "fast";
  }

  if (!["fast", "full", "build"].includes(tier)) {
    throw new Error(`unknown server test tier: ${tier}`);
  }

  return tier;
}

export function classifyChangedFiles(files, readContent = () => undefined) {
  const normalized = mergeUnique(files);
  const activityContent = normalized.some((file) =>
    /^server\/AFKRaiders\.Server\/Content\/Activities\//u.test(file) ||
    file === "server/AFKRaiders.Server/Content/ActivityContent.cs" ||
    file === "tools/validate-activity-content.mjs" ||
    file === "tools/validate-activity-content.test.mjs"
  );
  const presentationDtoFiles = new Set([
    "server/AFKRaiders.Server/Domain/Equipment.cs",
    "server/AFKRaiders.Server/Domain/HomeStash.cs",
    "server/AFKRaiders.Server/Domain/PresentationViews.cs",
    "server/AFKRaiders.Server/Domain/RaidConditions.cs",
    "server/AFKRaiders.Server/Domain/RaidCoordinator.cs",
    "server/AFKRaiders.Server/Domain/RaidSimulation.cs",
    "server/AFKRaiders.Server/Domain/RaiderStatistics.cs",
    "server/AFKRaiders.Server/Domain/Shields.cs",
  ]);
  const uiSurface = normalized.some((file) =>
    file === "web/src/App.vue" ||
    file === "web/src/ux3.ts" ||
    file === "web/src/style.css" ||
    /^web\/src\/components\/.*\.vue$/u.test(file) ||
    /^web\/tests\/ui-surface/u.test(file) ||
    /^web\/tests\/fixtures\/ui-surface/u.test(file) ||
    /^web\/playwright\.config\.ts$/u.test(file) ||
    presentationDtoFiles.has(file) ||
    /^server\/AFKRaiders\.Server\/.*(?:Projection|Presentation|View|Dto|DTO)\.cs$/u.test(file)
  );
  return {
    files: normalized,
    activityContent,
    server: normalized.some((file) =>
      /^(server|tests)\//u.test(file) ||
      /^(?:[^/]+\.slnx|global\.json)$/u.test(file) ||
      /(?:^|\/)Directory\.(?:Build|Packages)\.(?:props|targets)$/u.test(file) ||
      /\.csproj$/u.test(file)
    ),
    fullServerTier: normalized.some((file) =>
      requiresFullServerTier(file, /^tests\/.*\.cs$/u.test(file) ? readContent(file) : null)
    ),
    web: normalized.some((file) => /^web\//u.test(file)),
    tooling: normalized.some((file) =>
      /^\.github\/(?:skills|agents|hooks)\//u.test(file) ||
      /^tools\/copilot\//u.test(file) ||
      file === "tools/validate-activity-content.mjs" ||
      file === "tools/validate-activity-content.test.mjs"
    ),
    uiSurface,
    customizations: normalized.filter((file) =>
      /^\.github\/(?:skills|agents)\/.*\.md$/u.test(file) ||
      /^\.github\/hooks\/.*\.json$/u.test(file)
    ),
  };
}

function lastDetail(result) {
  const lines = [...outputLines(result.stdout), ...outputLines(result.stderr)];
  return lines.slice(-12).join("\n") || "Command failed without diagnostic output.";
}

function check(label, command, args, options = {}) {
  try {
    const result = run(command, args, options);
    return {
      label,
      code: result.code,
      detail: result.code === 0 ? "" : lastDetail(result),
    };
  } catch (error) {
    return {
      label,
      code: 1,
      detail: error instanceof Error ? error.message : String(error),
    };
  }
}

export function validateCustomizationContent(file, content) {
  const match = /^---\r?\n([\s\S]*?)\r?\n---(?:\r?\n|$)/u.exec(content);
  if (file.endsWith(".md")) {
    if (!match) {
      throw new Error(`${file}: missing YAML frontmatter`);
    }

    if (!/^name:\s*\S+/mu.test(match[1])) {
      throw new Error(`${file}: frontmatter requires name`);
    }

    if (!/^description:\s*\S+/mu.test(match[1])) {
      throw new Error(`${file}: frontmatter requires description`);
    }
    return;
  }

  const parsed = JSON.parse(content);
  if (parsed.version !== 1 || !parsed.hooks || typeof parsed.hooks !== "object") {
    throw new Error(`${file}: hook configuration requires version 1 and a hooks object`);
  }
}

function readChangedContent(file, mode) {
  if (mode === "staged") {
    const result = run("git", ["show", `:${file}`]);
    return result.code === 0 ? result.stdout : null;
  }

  try {
    return fs.readFileSync(path.join(repositoryRoot, file), "utf8");
  } catch (error) {
    if (error && typeof error === "object" && "code" in error && error.code === "ENOENT") {
      return null;
    }
    throw error;
  }
}

function validateCustomizations(files, mode) {
  for (const file of files) {
    const content = readChangedContent(file, mode);
    if (content !== null) {
      validateCustomizationContent(file, content);
    }
  }
}

export function stagedSnapshotHazard(categories, unstagedCategories) {
  const affected = [];
  for (const suite of ["server", "web", "tooling", "uiSurface"]) {
    if (categories[suite] && unstagedCategories[suite]) {
      affected.push(suite);
    }
  }

  if (!affected.length) {
    return null;
  }

  return (
    `staged verification would read a different worktree for ${affected.join(", ")} ` +
    "changes; stage all changes for that suite in a separate tool call or restore them before release"
  );
}

function diffChecks(mode) {
  if (mode === "staged") {
    return [check("staged diff whitespace", "git", ["diff", "--cached", "--check"])];
  }

  if (mode === "branch") {
    const base = branchBase();
    return [
      check("branch diff whitespace", "git", [
        "diff",
        branchDiffRange(base),
        "--check",
      ]),
    ];
  }

  return [
    check("unstaged diff whitespace", "git", ["diff", "--check"]),
    check("staged diff whitespace", "git", ["diff", "--cached", "--check"]),
  ];
}

export function verifyChangeSet(mode = "all", options = {}) {
  const requestedTier = options.tier ?? "auto";
  const files = collectChangedFiles(mode);
  const categories = classifyChangedFiles(files, (file) => readChangedContent(file, mode));
  const checks = [repositoryHygieneCheck(mode), ...diffChecks(mode)];

  if (!categories.files.length) {
    return { files: [], categories, checks: checks.slice(1) };
  }

  if (checks[0].code !== 0) {
    return { files, categories, checks: checks.slice(0, 1) };
  }

  if (mode === "staged") {
    const hazard = stagedSnapshotHazard(categories, classifyChangedFiles(collectUnstagedFiles()));
    if (hazard) {
      checks.push({ label: "staged snapshot isolation", code: 1, detail: hazard });
      return { files, categories, checks };
    }
  }

  try {
    validateCustomizations(categories.customizations, mode);
    if (categories.customizations.length) {
      checks.push({ label: "Copilot customization syntax", code: 0, detail: "" });
    }
  } catch (error) {
    checks.push({
      label: "Copilot customization syntax",
      code: 1,
      detail: error instanceof Error ? error.message : String(error),
    });
  }

  if (categories.tooling) {
    checks.push(
      check("Copilot verifier tests", "node", [
        "--test",
        path.join("tools", "copilot", "verify-change-set.test.mjs"),
      ])
    );
  }

  if (categories.activityContent) {
    checks.push(
      check("activity content lint", "node", [
        path.join("tools", "validate-activity-content.mjs"),
      ]),
      check("activity content lint tests", "node", [
        "--test",
        path.join("tools", "validate-activity-content.test.mjs"),
      ])
    );
  }

  const serverTier = serverTestTier(categories, requestedTier);
  if (serverTier) {
    checks.push(...serverChecks(serverTier));
  }

  if (categories.uiSurface) {
    checks.push(
      check(
        "UI surface guard",
        "npm",
        ["run", "test:ui-surface"],
        {
          cwd: path.join(repositoryRoot, "web"),
          shell: process.platform === "win32",
        }
      )
    );
  }

  if (categories.web) {
    checks.push(
      check(
        "web production build",
        "npm",
        ["run", "build"],
        {
          cwd: path.join(repositoryRoot, "web"),
          shell: process.platform === "win32",
        }
      )
    );
  }

  return { files, categories, checks };
}

function resultFailure(result) {
  return result.checks.find((item) => item.code !== 0);
}

const serverTestProject = path.join("tests", "AFKRaiders.Server.Tests", "AFKRaiders.Server.Tests.csproj");
// Opt-in report and measurement switches read by the server tests. The verifier strips all of them so
// an inherited shell setting cannot change which matrices run or what they write.
const testReportVariablePrefixes = [
  "AFK_S61_",
  "AFK_LIFE1A_",
  "AFK_BALANCE_",
  "AFK_ECON3",
  "AFK_FIX1_",
];

export function isolatedTestEnvironment(source = process.env) {
  return Object.fromEntries(
    Object.entries(source).filter(
      ([name]) => !testReportVariablePrefixes.some((prefix) => name.toUpperCase().startsWith(prefix))
    )
  );
}

function hashFile(file) {
  return createHash("sha256").update(fs.readFileSync(file)).digest("hex").toUpperCase();
}

export function serverTestArguments(tier) {
  if (tier === "build") {
    return ["build", serverTestProject, "--nologo"];
  }

  // Release enables JIT optimization; no server or test code depends on the build configuration.
  return tier === "full"
    ? ["test", serverTestProject, "--nologo", "-c", "Release"]
    : ["test", serverTestProject, "--nologo", "-c", "Release", "--filter", "Category!=Full"];
}

function serverChecks(tier) {
  if (tier === "build") {
    return [check("server build", "dotnet", serverTestArguments(tier))];
  }

  if (tier === "fast") {
    return [
      check("server tests (Fast tier)", "dotnet", serverTestArguments(tier), { env: isolatedTestEnvironment() }),
    ];
  }

  // Full runs every test once, with the default S6-1 parity matrix enabled in the same run.
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), "afk-s61-"));
  const parityPath = path.join(directory, "s61-parity.md");
  const env = isolatedTestEnvironment();
  env.AFK_S61_PARITY_PATH = parityPath;

  try {
    const tests = check("server tests (Full tier)", "dotnet", serverTestArguments(tier), { env });
    if (tests.code !== 0) {
      return [tests];
    }

    if (process.platform !== "win32") {
      return [
        tests,
        {
          label: "S6-1 parity hash",
          code: 1,
          detail: "The frozen parity hash covers Windows line endings; run the Full tier on Windows.",
        },
      ];
    }

    const actual = fs.existsSync(parityPath) ? hashFile(parityPath) : "missing report";
    return [
      tests,
      {
        label: "S6-1 parity hash",
        code: actual === S61_PARITY_SHA256 ? 0 : 1,
        detail:
          actual === S61_PARITY_SHA256
            ? ""
            : `Expected ${S61_PARITY_SHA256}, got ${actual}. Parity drift needs an explained designer review.`,
      },
    ];
  } finally {
    fs.rmSync(directory, { recursive: true, force: true });
  }
}

export function parseServerTier(argv) {
  const known = new Set(["--full", "--fast", "--build-only"]);
  const unknown = argv.slice(2).filter((argument) => !known.has(argument));
  if (unknown.length) {
    throw new Error(`unknown argument ${unknown.join(", ")}; use --full, --fast or --build-only`);
  }

  const flags = [
    ["--full", "full"],
    ["--fast", "fast"],
    ["--build-only", "build"],
  ].filter(([flag]) => argv.includes(flag));
  if (flags.length > 1) {
    throw new Error(`choose one of ${flags.map(([flag]) => flag).join(", ")}`);
  }

  return flags.length ? flags[0][1] : "auto";
}

function runManual(tier) {
  const result = verifyChangeSet("all", { tier });
  console.log(
    result.files.length
      ? `Changed files: ${result.files.length}`
      : "No changed files; running whitespace checks only."
  );
  const serverTier = serverTestTier(result.categories, tier);
  if (serverTier) {
    console.log(`Server test tier: ${serverTier}${tier === "auto" ? " (selected from changed files)" : ""}`);
  }

  for (const item of result.checks) {
    if (item.code === 0) {
      console.log(`PASS ${item.label}`);
      continue;
    }

    console.error(`FAIL ${item.label}\n${item.detail}`);
  }

  process.exitCode = resultFailure(result) ? 1 : 0;
}

function runHook() {
  let hookInput;
  try {
    hookInput = JSON.parse(fs.readFileSync(0, "utf8"));
  } catch (error) {
    console.error(
      `COPILOT VERIFY: could not parse hook input: ${
        error instanceof Error ? error.message : String(error)
      }`
    );
    process.stdout.write("{}\n");
    return;
  }

  const analysis = analyzeReleaseCommand(extractHookCommand(hookInput));
  if (analysis.reason) {
    process.stdout.write(
      `${JSON.stringify({
        permissionDecision: "deny",
        permissionDecisionReason:
          `Release command is not supported by the repository hook because ${analysis.reason}.`,
      })}\n`
    );
    return;
  }

  if (!analysis.mode) {
    process.stdout.write("{}\n");
    return;
  }

  try {
    const result = verifyChangeSet(analysis.mode, { tier: "fast" });
    const failure = resultFailure(result);
    if (!failure) {
      process.stdout.write("{}\n");
      return;
    }

    process.stdout.write(
      `${JSON.stringify({
        permissionDecision: "deny",
        permissionDecisionReason:
          `Release verification failed at "${failure.label}". ` +
          `Run node tools\\copilot\\verify-change-set.mjs --fast and fix the failure before retrying.\n${failure.detail}`,
      })}\n`
    );
  } catch (error) {
    process.stdout.write(
      `${JSON.stringify({
        permissionDecision: "deny",
        permissionDecisionReason:
          `Release verification could not complete: ${
            error instanceof Error ? error.message : String(error)
          }`,
      })}\n`
    );
  }
}

const mainModule = process.argv[1] && pathToFileURL(path.resolve(process.argv[1])).href === import.meta.url;
if (mainModule) {
  if (process.argv.includes("--hook")) {
    runHook();
  } else {
    let tier;
    try {
      tier = parseServerTier(process.argv);
    } catch (error) {
      console.error(`COPILOT VERIFY: ${error instanceof Error ? error.message : String(error)}`);
      process.exit(2);
    }
    runManual(tier);
  }
}
