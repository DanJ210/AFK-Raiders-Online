import assert from 'node:assert/strict'
import { randomUUID } from 'node:crypto'

const baseUrl = process.env.AFK_LIVE_TEST_URL?.replace(/\/$/, '')
if (!baseUrl) throw new Error('AFK_LIVE_TEST_URL is required')

const mode = process.env.AFK_LIVE_TEST_MODE ?? process.argv[2]
const supportedModes = [
  'ip-allowlist',
  'ip-allowlist-blocked',
  'easy-auth',
  'easy-auth-rejection'
]
if (!supportedModes.includes(mode)) {
  throw new Error(
    `AFK_LIVE_TEST_MODE must be one of: ${supportedModes.join(', ')}`
  )
}

const isEasyAuthFunctionalMode = mode === 'easy-auth'
const easyAuthCookieOne = isEasyAuthFunctionalMode
  ? process.env.AFK_LIVE_TEST_EASY_AUTH_COOKIE_ONE
    ?? process.env.AFK_LIVE_TEST_EASY_AUTH_COOKIE
  : undefined
const easyAuthCookieTwo = isEasyAuthFunctionalMode
  ? process.env.AFK_LIVE_TEST_EASY_AUTH_COOKIE_TWO
  : undefined
const expectedRulesVersion = 'desperanza-bal-4-arm3-econ3b-ko1-v1'
const requestTimeoutMs = Number(process.env.AFK_LIVE_TEST_TIMEOUT_MS ?? 150000)

async function fetchText(path, options = {}, easyAuthCookie = easyAuthCookieOne) {
  const headers = new Headers(options.headers)
  if (easyAuthCookie) headers.set('Cookie', easyAuthCookie)
  const response = await fetch(new URL(path, baseUrl), {
    ...options,
    headers,
    redirect: 'manual'
  })
  return { response, text: await response.text() }
}

if (mode === 'ip-allowlist-blocked') {
  const { response } = await fetchText('/')
  assert.equal(response.status, 403,
    `Blocked network must be rejected by the IP allowlist; received HTTP ${response.status}`)
  console.log('Private ingress verified: blocked network is rejected with HTTP 403.')
  process.exit(0)
}

if (mode === 'easy-auth-rejection') {
  const { response } = await fetchText('/')
  assert.ok([401, 302, 303, 307].includes(response.status),
    `Anonymous Easy Auth root must be rejected; received HTTP ${response.status}`)
  console.log('Easy Auth ingress verified: anonymous access is rejected.')
  process.exit(0)
}

if (isEasyAuthFunctionalMode && !easyAuthCookieOne) {
  throw new Error('AFK_LIVE_TEST_EASY_AUTH_COOKIE_ONE is required for easy-auth mode')
}

if (isEasyAuthFunctionalMode && !easyAuthCookieTwo) {
  throw new Error('AFK_LIVE_TEST_EASY_AUTH_COOKIE_TWO is required for independent protected sessions')
}

const { response: rootResponse, text: root } = await fetchText('/')
assert.equal(rootResponse.status, 200, 'Functional root did not return 200')
assert.match(root, /<div[^>]+id=["']app["']/, 'Functional root is not the SPA')

const { response: healthResponse, text: healthText } = await fetchText('/health')
assert.equal(healthResponse.status, 200)
const health = JSON.parse(healthText)
assert.equal(health.environment, 'LiveTesting')
assert.equal(health.rulesVersion, expectedRulesVersion)
assert.equal(health.statePersistence, 'InMemory')
assert.equal(health.gameplayEndpointsEnabled, true)

async function requestJson(path, access, init = {}, easyAuthCookie = easyAuthCookieOne) {
  const headers = new Headers(init.headers)
  headers.set('Content-Type', 'application/json')
  if (access) headers.set('Authorization', `Bearer ${access}`)
  const { response, text } = await fetchText(path, { ...init, headers }, easyAuthCookie)
  assert.ok(response.ok, `${init.method ?? 'GET'} ${path} failed with HTTP ${response.status}`)
  return text ? JSON.parse(text) : null
}

const { response: statusResponse, text: statusText } = await fetchText('/api/gameplay/status')
assert.equal(statusResponse.status, 200)
assert.equal(JSON.parse(statusText).rulesVersion, expectedRulesVersion)

async function enroll(slot, easyAuthCookie) {
  const payload = await requestJson('/api/dev/handlers/enroll', null, {
    method: 'POST',
    body: JSON.stringify({ slot, requestId: randomUUID() })
  }, easyAuthCookie)
  return {
    slot,
    accessToken: payload.accessToken,
    playerId: payload.projection.playerId,
    easyAuthCookie
  }
}

const first = await enroll('raider-one', easyAuthCookieOne)
const second = await enroll('raider-two', easyAuthCookieTwo)

async function projection(session) {
  return requestJson('/api/dev/handler', session.accessToken, {}, session.easyAuthCookie)
}

for (const session of [first, second]) {
  const current = await projection(session)
  if (current.canReadyUp) {
    await requestJson('/api/dev/handler/ready-up', session.accessToken, {
      method: 'POST',
      body: JSON.stringify({ commandId: randomUUID() })
    }, session.easyAuthCookie)
  }
}

const signalR = await import(
  '../web/node_modules/@microsoft/signalr/dist/cjs/index.js'
)
const { HubConnectionBuilder, HttpTransportType } = signalR.default ?? signalR
const startedAt = Date.now()
let liveConnectionVerified = false
let pollingSnapshotVerified = false
let autonomousRevisionVerified = false
let startingRevision = 0

while (Date.now() - startedAt < requestTimeoutMs) {
  const firstProjection = await projection(first)
  const secondProjection = await projection(second)
  const raidId = firstProjection.raid?.raidId ?? secondProjection.raid?.raidId

  if (firstProjection.raid) {
    if (!startingRevision) startingRevision = firstProjection.raid.revision
    if (firstProjection.raid.revision > startingRevision) autonomousRevisionVerified = true
  }

  if (firstProjection.serverTime && secondProjection.serverTime) {
    pollingSnapshotVerified = true
  }

  if (raidId && !liveConnectionVerified) {
    const connectionOptions = {
      accessTokenFactory: () => first.accessToken,
      transport: HttpTransportType.WebSockets,
      skipNegotiation: false
    }
    if (first.easyAuthCookie) {
      connectionOptions.headers = { Cookie: first.easyAuthCookie }
    }

    const connection = new HubConnectionBuilder()
      .withUrl(
        `${baseUrl}/hubs/raid?raidId=${encodeURIComponent(raidId)}&access_token=${encodeURIComponent(first.accessToken)}`,
        connectionOptions
      )
      .build()
    await connection.start()
    assert.equal(connection.state, 'Connected')
    await connection.stop()
    liveConnectionVerified = true
  }

  if (liveConnectionVerified && pollingSnapshotVerified && autonomousRevisionVerified) break
  await new Promise((resolve) => setTimeout(resolve, 3000))
}

assert.ok(liveConnectionVerified, 'SignalR did not connect over WebSockets')
assert.ok(pollingSnapshotVerified, 'Snapshot polling fallback did not return owner projections')
assert.ok(autonomousRevisionVerified, 'No autonomous server revision advanced during the smoke window')

console.log(JSON.stringify({
  mode,
  privateIngress: isEasyAuthFunctionalMode ? 'easy-auth' : 'ip-allowlist',
  root: 'spa',
  health: 'LiveTesting/in-memory',
  identities: 2,
  signalRTransport: 'WebSockets',
  pollingFallback: 'verified',
  autonomousCycle: 'revision-advance-verified'
}, null, 2))
