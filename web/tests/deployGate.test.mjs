import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import test from 'node:test'
import { verifyLiveIdentity } from '../../tools/verify-live-identity.mjs'

const ciWorkflow = readFileSync(new URL('../../.github/workflows/ci.yml', import.meta.url), 'utf8')
  .replace(/\r\n/g, '\n')
const workflow = readFileSync(new URL('../../.github/workflows/deploy-live-test.yml', import.meta.url), 'utf8')
  .replace(/\r\n/g, '\n')
const resetWorkflow = readFileSync(new URL('../../.github/workflows/alpha-reset.yml', import.meta.url), 'utf8')
  .replace(/\r\n/g, '\n')
const loadWorkflow = readFileSync(new URL('../../.github/workflows/live-s1-load-test.yml', import.meta.url), 'utf8')
  .replace(/\r\n/g, '\n')
const step = workflow.split('      - name: Enforce Container Apps and live-test gates\n')[1]
  .split('\n      - name: ')[0]
const script = step.split('        run: |\n')[1]
  .split('\n').map(line => line.replace(/^          /, '')).join('\n')
  .replace(/\$\{\{ vars\.[A-Z_]+ \}\}/g, 'configured')

function extractRunScript(candidate, stepName) {
  const stepText = candidate.split(`      - name: ${stepName}\n`)[1]
  const runLines = []
  for (const line of stepText.split('        run: |\n')[1].split('\n')) {
    if (line && !line.startsWith('          ')) {
      break
    }
    runLines.push(line.replace(/^          /, ''))
  }
  return runLines.join('\n')
    .replace(/\$\{\{ vars\.[A-Z_]+ \}\}/g, 'configured')
    .replace(/\$\{\{ github\.event\.inputs\.keep_accounts \}\}/g, 'false')
}

function runGate(overrides = {}) {
  const dir = mkdtempSync(join(tmpdir(), 'deploy-gate-'))
  try {
    writeFileSync(join(dir, 'az'), `#!/bin/bash
case "$*" in
  *"containerapp env show"*) printf '%s\\n' "$MOCK_ENVIRONMENT" ;;
  *"minReplicas"*) printf '%s\\n' "$MOCK_MIN" ;;
  *"maxReplicas"*) printf '%s\\n' "$MOCK_MAX" ;;
  *"ingress.external"*) printf '%s\\n' "$MOCK_EXTERNAL" ;;
  *"targetPort"*) printf '%s\\n' "$MOCK_PORT" ;;
  *) exit 2 ;;
esac
`, { mode: 0o755 })
    return spawnSync('bash', ['-e', '-o', 'pipefail', '-c', script], {
      encoding: 'utf8',
      env: {
        ...process.env,
        PATH: `${dir}:${process.env.PATH}`,
        AZURE_RESOURCE_GROUP: 'configured',
        GITHUB_STEP_SUMMARY: join(dir, 'summary'),
        MOCK_ENVIRONMENT: 'environment',
        MOCK_MIN: '1',
        MOCK_MAX: '1',
        MOCK_EXTERNAL: 'true',
        MOCK_PORT: '8080',
        ...overrides,
      },
    })
  } finally {
    rmSync(dir, { recursive: true, force: true })
  }
}

function runRetryStep(candidate, stepName, operationName, scenario) {
  const dir = mkdtempSync(join(tmpdir(), 'sql-retry-'))
  try {
    const attemptFile = join(dir, 'attempts')
    const operation = `#!/bin/bash
count=0
if test -f "$MOCK_ATTEMPT_FILE"; then
  count="$(cat "$MOCK_ATTEMPT_FILE")"
fi
count=$((count + 1))
printf '%s' "$count" > "$MOCK_ATTEMPT_FILE"
case "$MOCK_SCENARIO" in
  firewall-then-success)
    if test "$count" -eq 1; then
      echo '40615 firewall rule propagation' >&2
      exit 23
    fi
    ;;
  non-firewall)
    echo 'permission denied' >&2
    exit 23
    ;;
  exhausted)
    echo '40615 firewall rule propagation' >&2
    exit 23
    ;;
  *) exit 91 ;;
esac
`
    if (operationName === 'afk-migrate') {
      mkdirSync(join(dir, 'deployment'))
      writeFileSync(join(dir, 'deployment', operationName), operation, { mode: 0o755 })
    } else {
      writeFileSync(join(dir, operationName), operation, { mode: 0o755 })
    }
    writeFileSync(join(dir, 'az'), `#!/bin/bash
case "$*" in
  *"containerapp revision list"*) printf '%s\\n' revision-1 ;;
  *"containerapp replica list"*) printf '%s\\n' 0 ;;
  *) exit 0 ;;
esac
`, { mode: 0o755 })
    writeFileSync(join(dir, 'sleep'), '#!/bin/bash\nexit 0\n', { mode: 0o755 })
    const result = spawnSync('bash', ['-e', '-o', 'pipefail', '-c', extractRunScript(candidate, stepName)], {
      cwd: dir,
      encoding: 'utf8',
      env: {
        ...process.env,
        PATH: `${dir}:${process.env.PATH}`,
        AZURE_RESOURCE_GROUP: 'configured',
        AZURE_CONTAINER_APP_NAME: 'configured',
        AFK_SQL_MIGRATION_CONNECTION: 'configured',
        GITHUB_STEP_SUMMARY: join(dir, 'summary'),
        MOCK_ATTEMPT_FILE: attemptFile,
        MOCK_SCENARIO: scenario,
      },
    })
    return {
      attempts: Number(readFileSync(attemptFile, 'utf8')),
      result,
    }
  } finally {
    rmSync(dir, { recursive: true, force: true })
  }
}

function runFailedFirewallCreation(candidate) {
  const dir = mkdtempSync(join(tmpdir(), 'sql-cleanup-'))
  try {
    const callsFile = join(dir, 'calls')
    const committedFile = join(dir, 'committed')
    const outputFile = join(dir, 'output')
    writeFileSync(join(dir, 'az'), `#!/bin/bash
case "$*" in
  *"server firewall-rule create"*)
    printf 'create %s\\n' "$*" >> "$MOCK_CALLS_FILE"
    touch "$MOCK_COMMITTED_FILE"
    exit 23
    ;;
  *"server firewall-rule delete"*)
    printf 'delete %s\\n' "$*" >> "$MOCK_CALLS_FILE"
    rm -f "$MOCK_COMMITTED_FILE"
    ;;
  *) exit 92 ;;
esac
`, { mode: 0o755 })
    writeFileSync(join(dir, 'curl'), `#!/bin/bash
printf '%s\\n' 192.0.2.10
`, { mode: 0o755 })
    const baseEnv = {
      ...process.env,
      PATH: `${dir}:${process.env.PATH}`,
      AZURE_RESOURCE_GROUP: 'configured',
      GITHUB_OUTPUT: outputFile,
      GITHUB_RUN_ID: '123',
      GITHUB_RUN_ATTEMPT: '2',
      MOCK_CALLS_FILE: callsFile,
      MOCK_COMMITTED_FILE: committedFile,
    }
    const createResult = spawnSync('bash',
      ['-e', '-o', 'pipefail', '-c', extractRunScript(candidate, 'Add temporary Azure SQL firewall rule')],
      { encoding: 'utf8', env: baseEnv })
    const committedAfterFailure = existsSync(committedFile)
    const cleanupResult = spawnSync('bash',
      ['-e', '-o', 'pipefail', '-c', extractRunScript(candidate, 'Remove temporary Azure SQL firewall rule')],
      { encoding: 'utf8', env: { ...baseEnv, SQL_FIREWALL_RULE_NAME: '' } })
    return {
      calls: readFileSync(callsFile, 'utf8'),
      cleanupResult,
      committedAfterFailure,
      committedAfterCleanup: existsSync(committedFile),
      createResult,
      output: readFileSync(outputFile, 'utf8'),
    }
  } finally {
    rmSync(dir, { recursive: true, force: true })
  }
}

test('deployment runs automatically after a successful same-repository main CI push', () => {
  assert.match(workflow, /workflows:\n\s+- CI/)
  assert.match(workflow, /types:\n\s+- completed/)
  assert.match(workflow, /branches:\n\s+- main/)
  assert.match(workflow, /github\.event\.workflow_run\.conclusion == 'success'/)
  assert.match(workflow, /github\.event\.workflow_run\.event == 'push'/)
  assert.match(workflow, /github\.event\.workflow_run\.head_repository\.full_name == github\.repository/)
  assert.match(workflow, /github\.event\.workflow_run\.head_branch == 'main'/)
  assert.doesNotMatch(workflow, /LIVE_TEST_DEPLOYMENT_APPROVED/)
})

test('CI avoids full validation for draft and documentation-only changes', () => {
  assert.match(ciWorkflow, /pull_request:\n\s+types:\n\s+- opened\n\s+- synchronize\n\s+- reopened\n\s+- ready_for_review/)
  assert.equal([...ciWorkflow.matchAll(/paths-ignore:/g)].length, 2)
  assert.equal([...ciWorkflow.matchAll(/\s+- 'docs\/\*\*'/g)].length, 2)
  assert.equal([...ciWorkflow.matchAll(/\s+- '\*\*\/\*\.md'/g)].length, 2)
  assert.match(ciWorkflow, /if: \$\{\{ github\.event_name != 'pull_request' \|\| github\.event\.pull_request\.draft == false \}\}/)
  assert.match(ciWorkflow, /timeout-minutes: 20/)
  assert.match(ciWorkflow, /retention-days: 7/)
  assert.doesNotMatch(ciWorkflow, /^  sql-server-integration:/m)
  const sqlStepIndex = ciWorkflow.indexOf('Test SQL Server contracts and restart boundaries')
  const webStepIndex = ciWorkflow.indexOf('Run web tests')
  assert.ok(sqlStepIndex >= 0)
  assert.ok(webStepIndex >= 0)
  assert.ok(sqlStepIndex < webStepIndex)
})

test('live S1 workload treats confirmation as data and requires gameplay to be off', () => {
  assert.match(loadWorkflow, /CONFIRMATION_INPUT: \$\{\{ inputs\.confirmation \}\}/)
  assert.match(loadWorkflow, /test "\$CONFIRMATION_INPUT" = "RUN_SYNTHETIC_S1_LOAD"/)
  assert.doesNotMatch(loadWorkflow, /test "\$\{\{ inputs\.confirmation \}\}"/)
  assert.match(loadWorkflow, /jq -r \.gameplayMode health\.json.*= "Off"/s)
  assert.match(loadWorkflow, /S6-4b isolation is not implemented/)
})

test('deployment and reset use temporary per-run Azure SQL firewall rules', () => {
  for (const candidate of [workflow, resetWorkflow]) {
    assert.match(candidate, /GitHubActions_\$\{GITHUB_RUN_ID\}_\$\{GITHUB_RUN_ATTEMPT\}/)
    assert.match(candidate, /az sql server firewall-rule create/)
    assert.match(candidate, /if: \$\{\{ always\(\) && steps\.sql_firewall\.outcome != 'skipped' \}\}/)
    assert.match(candidate, /SQL_FIREWALL_RULE_NAME:-GitHubActions_\$\{GITHUB_RUN_ID\}_\$\{GITHUB_RUN_ATTEMPT\}/)
    assert.match(candidate, /az sql server firewall-rule delete/)
    assert.match(candidate, /grep -q '40615'/)
    assert.ok(candidate.indexOf("printf 'rule_name=") < candidate.indexOf('az sql server firewall-rule create'))
  }
})

for (const [name, candidate, stepName, operationName] of [
  ['deployment', workflow, 'Apply protected EF Core migration before image update', 'afk-migrate'],
  ['reset', resetWorkflow, 'Quiesce app, reset game state and restore one replica', 'dotnet'],
]) {
  test(`${name} retries a propagated firewall failure and then succeeds`, { skip: process.platform === 'win32' }, () => {
    const { attempts, result } = runRetryStep(candidate, stepName, operationName, 'firewall-then-success')
    assert.equal(result.status, 0, result.stderr)
    assert.equal(attempts, 2)
  })

  test(`${name} returns immediately after a non-firewall failure`, { skip: process.platform === 'win32' }, () => {
    const { attempts, result } = runRetryStep(candidate, stepName, operationName, 'non-firewall')
    assert.equal(result.status, 23)
    assert.equal(attempts, 1)
  })

  test(`${name} returns failure after firewall retry exhaustion`, { skip: process.platform === 'win32' }, () => {
    const { attempts, result } = runRetryStep(candidate, stepName, operationName, 'exhausted')
    assert.equal(result.status, 23)
    assert.equal(attempts, 11)
  })
}

test('failed firewall creation still reconstructs and deletes the committed rule',
  { skip: process.platform === 'win32' }, () => {
    for (const candidate of [workflow, resetWorkflow]) {
      const outcome = runFailedFirewallCreation(candidate)
      assert.equal(outcome.createResult.status, 23)
      assert.equal(outcome.committedAfterFailure, true)
      assert.equal(outcome.output, 'rule_name=GitHubActions_123_2\n')
      assert.equal(outcome.cleanupResult.status, 0, outcome.cleanupResult.stderr)
      assert.equal(outcome.committedAfterCleanup, false)
      assert.match(outcome.calls, /create .*--name GitHubActions_123_2/)
      assert.match(outcome.calls, /delete .*--name GitHubActions_123_2/)
    }
  })

test('deployment preserves secrets and unrelated settings while selecting Production', () => {
  const update = workflow.split('      - name: Deploy exact tested image\n')[1]
    .split('\n      - name: ')[0]
  assert.match(update, /az containerapp update/)
  const flags = [...update.matchAll(/--([a-z-]+)/g)].map(match => match[1])
  assert.deepEqual(flags, ['resource-group', 'name', 'image', 'set-env-vars', 'output'])
  assert.match(update, /ASPNETCORE_ENVIRONMENT=Production/)
  assert.match(update, /DOTNET_ENVIRONMENT=Production/)
  assert.match(update, /Identity__DevelopmentSignInEnabled=false/)
  assert.match(update, /Persistence__SqlEngine=SqlServer/)
  assert.match(update, /ConnectionStrings__AfkRaidersSql=/)
  assert.match(update, /--output none/)
  assert.doesNotMatch(workflow, /az containerapp (?:secret|create|delete)|--(?:yaml|replace-env-vars|remove-env-vars)/)
  assert.match(workflow, /node deployment\/verify-live-identity\.mjs "https:\/\/\$fqdn"/)
  assert.match(workflow, /needs: migrate/)
  assert.match(workflow, /live-test-database/)
  assert.match(workflow, /afk-migrate --connection/)
  assert.match(workflow, /group: afk-raiders-live-database/)
  assert.match(workflow, /chmod \+x deployment\/afk-migrate/)
  const ci = readFileSync(new URL('../../.github/workflows/ci.yml', import.meta.url), 'utf8')
  assert.match(ci, /cp tools\/verify-live-identity\.mjs artifacts\/combined\/verify-live-identity\.mjs/)
  assert.doesNotMatch(ci, /secrets\.SQL_TEST_SA_PASSWORD/)
})

test('alpha reset shares deployment serialization and deactivates the active revision', () => {
  const reset = readFileSync(new URL('../../.github/workflows/alpha-reset.yml', import.meta.url), 'utf8')
  assert.match(reset, /group: afk-raiders-live-database/)
  assert.match(reset, /cancel-in-progress: false/)
  assert.match(reset, /az containerapp revision deactivate/)
  assert.match(reset, /az containerapp replica list/)
  assert.match(reset, /az containerapp revision activate/)
  assert.doesNotMatch(reset, /--max-replicas 0/)
})

function smokeFetch(health = {
    environment: 'Production',
    gameplayEndpointsEnabled: false,
    gameplayMode: 'Off',
    statePersistence: 'SqlServer'
  },
  providers = { microsoft: true, development: false }, status = 200) {
  return async (url, options) => {
    assert.equal(url.origin, 'https://example.test')
    assert.equal(options.redirect, 'error')
    return Response.json(url.pathname === '/health' ? health : providers, { status })
  }
}

test('identity smoke requires reachable HTTPS Microsoft discovery and a protected Production runtime', async () => {
  await verifyLiveIdentity('https://example.test', smokeFetch())
  await verifyLiveIdentity('https://example.test', smokeFetch({
    environment: 'Production',
    gameplayEndpointsEnabled: true,
    gameplayMode: 'AllowList',
    statePersistence: 'SqlServer'
  }))
  await verifyLiveIdentity('https://example.test', smokeFetch({
    environment: 'Production',
    gameplayEndpointsEnabled: true,
    gameplayMode: 'Everyone',
    statePersistence: 'SqlServer'
  }))
  await assert.rejects(verifyLiveIdentity('http://example.test', smokeFetch()), /HTTPS origin/)
  await assert.rejects(verifyLiveIdentity('https://example.test', smokeFetch(undefined, undefined, 400)), /HTTP 200/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch({ environment: 'LiveTesting', gameplayEndpointsEnabled: true, gameplayMode: 'Everyone', statePersistence: 'SqlServer' })), /Production/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch({ environment: 'Production', gameplayEndpointsEnabled: false, gameplayMode: 'Off', statePersistence: 'InMemory' })), /SQL durability/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch({ environment: 'Production', gameplayEndpointsEnabled: false, gameplayMode: 'AllowList', statePersistence: 'SqlServer' })), /gameplay gate/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch(undefined, { microsoft: false, development: false })), /Microsoft/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch(undefined, { microsoft: true, development: true })), /fake sign-in/)
  await assert.rejects(verifyLiveIdentity('https://example.test', async () =>
    new Response('must-not-appear-in-an-error', { status: 200 })), /valid JSON/)
})

test('deployment gate accepts the expected live-test topology', { skip: process.platform === 'win32' }, () => {
  const result = runGate()
  assert.equal(result.status, 0, result.stderr)
})

test('deployment gate identifies each failed check without printing its value', { skip: process.platform === 'win32' }, () => {
  for (const [variable, message] of [
    ['MOCK_ENVIRONMENT', 'Container Apps environment not found'],
    ['MOCK_MIN', 'Minimum replicas must be 1'],
    ['MOCK_MAX', 'Maximum replicas must be 1'],
    ['MOCK_EXTERNAL', 'External ingress must be enabled'],
    ['MOCK_PORT', 'Ingress target port must be 8080'],
  ]) {
    const invalid = variable === 'MOCK_ENVIRONMENT' ? '' : 'unexpected-value'
    const result = runGate({ [variable]: invalid })
    assert.equal(result.status, 1, variable)
    assert.ok(result.stdout.includes(`::error::${message}`), variable)
    assert.ok(!result.stdout.includes('unexpected-value'), variable)
  }
})
