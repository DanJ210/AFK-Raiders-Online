import fs from "node:fs";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { fileURLToPath, pathToFileURL } from "node:url";

const scriptPath = fileURLToPath(import.meta.url);
export const repositoryRoot = path.resolve(path.dirname(scriptPath), "..", "..");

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
    windowsHide: true,
    maxBuffer: 20 * 1024 * 1024,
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

export function releaseVerificationMode(command) {
  if (typeof command !== "string") {
    return null;
  }

  const normalized = command.replace(/\r?\n/gu, " ");
  if (/(?:^|[\s;&|])git(?:\s+-\S+(?:\s+\S+)*)*\s+commit(?:\s|$)/iu.test(normalized)) {
    return "staged";
  }

  if (/\bgh\s+pr\s+create\b/iu.test(normalized)) {
    return "branch";
  }

  return null;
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

export function collectChangedFiles(mode) {
  if (mode === "staged") {
    return mergeUnique(git(["diff", "--cached", "--name-only", "--diff-filter=ACMR"]));
  }

  if (mode === "branch") {
    const base = branchBase();
    if (!base) {
      return mergeUnique([
        ...collectChangedFiles("all"),
        ...git(["diff", "--name-only", "--diff-filter=ACMR", "HEAD^", "HEAD"]),
      ]);
    }

    return mergeUnique([
      ...git(["diff", "--name-only", "--diff-filter=ACMR", `${base}...HEAD`]),
      ...collectChangedFiles("all"),
    ]);
  }

  return mergeUnique([
    ...git(["diff", "--name-only", "--diff-filter=ACMR"]),
    ...git(["diff", "--cached", "--name-only", "--diff-filter=ACMR"]),
    ...git(["ls-files", "--others", "--exclude-standard"]),
  ]);
}

export function classifyChangedFiles(files) {
  const normalized = mergeUnique(files);
  return {
    files: normalized,
    server: normalized.some((file) =>
      /^(server|tests)\//u.test(file) ||
      /^(?:[^/]+\.slnx|Directory\.(?:Build|Packages)\.props)$/u.test(file) ||
      /\.csproj$/u.test(file)
    ),
    web: normalized.some((file) => /^web\//u.test(file)),
    tooling: normalized.some((file) =>
      /^\.github\/(?:skills|agents|hooks)\//u.test(file) ||
      /^tools\/copilot\//u.test(file)
    ),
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

function validateFrontmatter(file) {
  const content = fs.readFileSync(path.join(repositoryRoot, file), "utf8");
  const match = /^---\r?\n([\s\S]*?)\r?\n---(?:\r?\n|$)/u.exec(content);
  if (!match) {
    throw new Error(`${file}: missing YAML frontmatter`);
  }

  if (!/^name:\s*\S+/mu.test(match[1])) {
    throw new Error(`${file}: frontmatter requires name`);
  }

  if (!/^description:\s*\S+/mu.test(match[1])) {
    throw new Error(`${file}: frontmatter requires description`);
  }
}

function validateCustomizations(files) {
  for (const file of files) {
    if (file.endsWith(".md")) {
      validateFrontmatter(file);
      continue;
    }

    const parsed = JSON.parse(fs.readFileSync(path.join(repositoryRoot, file), "utf8"));
    if (parsed.version !== 1 || !parsed.hooks || typeof parsed.hooks !== "object") {
      throw new Error(`${file}: hook configuration requires version 1 and a hooks object`);
    }
  }
}

function diffChecks(mode) {
  if (mode === "staged") {
    return [check("staged diff whitespace", "git", ["diff", "--cached", "--check"])];
  }

  if (mode === "branch") {
    const base = branchBase();
    return base
      ? [check("branch diff whitespace", "git", ["diff", `${base}...HEAD`, "--check"])]
      : [check("unstaged diff whitespace", "git", ["diff", "--check"])];
  }

  return [
    check("unstaged diff whitespace", "git", ["diff", "--check"]),
    check("staged diff whitespace", "git", ["diff", "--cached", "--check"]),
  ];
}

export function verifyChangeSet(mode = "all", options = {}) {
  const fast = options.fast === true;
  const files = collectChangedFiles(mode);
  const categories = classifyChangedFiles(files);
  const checks = diffChecks(mode);

  if (!categories.files.length) {
    return { files: [], categories, checks };
  }

  try {
    validateCustomizations(categories.customizations);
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

  if (categories.server) {
    const project = path.join(
      "tests",
      "AFKRaiders.Server.Tests",
      "AFKRaiders.Server.Tests.csproj"
    );
    checks.push(
      fast
        ? check("server build", "dotnet", ["build", project, "--nologo"])
        : check("server tests", "dotnet", ["test", project])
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

function runManual(fast) {
  const result = verifyChangeSet("all", { fast });
  console.log(
    result.files.length
      ? `Changed files: ${result.files.length}`
      : "No changed files; running whitespace checks only."
  );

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

  const mode = releaseVerificationMode(extractHookCommand(hookInput));
  if (!mode) {
    process.stdout.write("{}\n");
    return;
  }

  try {
    const result = verifyChangeSet(mode, { fast: true });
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
  process.argv.includes("--hook") ? runHook() : runManual(process.argv.includes("--fast"));
}
