import assert from 'node:assert/strict'
import { spawnSync } from 'node:child_process'
import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import test from 'node:test'
import { verifyLiveIdentity } from '../../tools/verify-live-identity.mjs'

const workflow = readFileSync(new URL('../../.github/workflows/deploy-live-test.yml', import.meta.url), 'utf8')
  .replace(/\r\n/g, '\n')
const step = workflow.split('      - name: Enforce Container Apps and live-test gates\n')[1]
  .split('\n      - name: ')[0]
const script = step.split('        run: |\n')[1]
  .split('\n').map(line => line.replace(/^          /, '')).join('\n')
  .replace(/\$\{\{ vars\.[A-Z_]+ \}\}/g, 'configured')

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

test('deployment and reset use temporary per-run Azure SQL firewall rules', () => {
  const reset = readFileSync(new URL('../../.github/workflows/alpha-reset.yml', import.meta.url), 'utf8')
    .replace(/\r\n/g, '\n')
  for (const candidate of [workflow, reset]) {
    assert.match(candidate, /GitHubActions_\$\{GITHUB_RUN_ID\}_\$\{GITHUB_RUN_ATTEMPT\}/)
    assert.match(candidate, /az sql server firewall-rule create/)
    assert.match(candidate, /if: \$\{\{ always\(\) && steps\.sql_firewall\.outcome == 'success' \}\}/)
    assert.match(candidate, /az sql server firewall-rule delete/)
    assert.match(candidate, /grep -q '40615'/)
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

function smokeFetch(health = { environment: 'Production', gameplayEndpointsEnabled: false, statePersistence: 'SqlServer' },
  providers = { microsoft: true, development: false }, status = 200) {
  return async (url, options) => {
    assert.equal(url.origin, 'https://example.test')
    assert.equal(options.redirect, 'error')
    return Response.json(url.pathname === '/health' ? health : providers, { status })
  }
}

test('identity smoke requires reachable HTTPS Microsoft discovery and a protected Production runtime', async () => {
  await verifyLiveIdentity('https://example.test', smokeFetch())
  await assert.rejects(verifyLiveIdentity('http://example.test', smokeFetch()), /HTTPS origin/)
  await assert.rejects(verifyLiveIdentity('https://example.test', smokeFetch(undefined, undefined, 400)), /HTTP 200/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch({ environment: 'LiveTesting', gameplayEndpointsEnabled: true, statePersistence: 'SqlServer' })), /Production/)
  await assert.rejects(verifyLiveIdentity('https://example.test',
    smokeFetch({ environment: 'Production', gameplayEndpointsEnabled: false, statePersistence: 'InMemory' })), /SQL durability/)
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
