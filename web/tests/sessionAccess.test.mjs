import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import ts from 'typescript'
import { clearLiveWarning, stopOwnedConnection } from '../src/liveConnection.ts'
import {
  actionReceiptOutcome,
  latestActionReceiptEntry,
} from '../src/journal.ts'

const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
const script = app.split('<script setup lang="ts">')[1].split('</script>')[0]
const source = ts.createSourceFile('App.ts', script, ts.ScriptTarget.Latest, true, ts.ScriptKind.TS)
const names = [
  'isRecord', 'isUnauthorized', 'csrfToken', 'request', 'reconcilePollingTransport',
  'applySessionState', 'refreshSession', 'refreshProjection', 'restoreHandler',
]
const functions = source.statements.filter(node => ts.isFunctionDeclaration(node)
  && names.includes(node.name?.text)).map(node => node.getText(source)).join('\n')
const compiled = ts.transpileModule(functions, {
  compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext },
}).outputText
const reviewCleanupFunctions = source.statements.filter(node => ts.isFunctionDeclaration(node)
  && ['endSession', 'designatePocket', 'isUnauthorized'].includes(node.name?.text))
  .map(node => node.getText(source)).join('\n')
const reviewCleanupCompiled = ts.transpileModule(reviewCleanupFunctions, {
  compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext },
}).outputText
const receiptFunctions = source.statements.filter(node => ts.isFunctionDeclaration(node)
  && ['syncActionReceipts', 'acceptedActionText'].includes(node.name?.text))
  .map(node => node.getText(source)).join('\n')
const receiptCompiled = ts.transpileModule(receiptFunctions, {
  compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext },
}).outputText

const identity = (mode, enabled, raid = null) => ({
  state: 'authenticated', accountId: 'account:one', gameplayMode: mode,
  gameplayAccessEnabled: enabled,
  projection: enabled ? { slot: 'one', playerId: 'player-one', displayName: 'Operator', raid } : null,
})

function harness(initialHealthMode = 'Off') {
  const session = { value: null }
  const handlerProjection = { value: null }
  const projection = { value: null }
  const journalEntries = { value: [] }
  const error = { value: '' }
  const gameplayMode = { value: initialHealthMode }
  const gameplayAccessEnabled = { value: false }
  const gameplayEndpointsEnabled = { value: initialHealthMode !== 'Off' }
  const gameplayEnabled = { get value() { return gameplayEndpointsEnabled.value && gameplayAccessEnabled.value } }
  const accountId = { value: '' }
  const authState = { value: 'anonymous' }
  const transport = { value: 'Connected live' }
  const aiStatus = { value: null }
  const calls = []
  let state = identity('Off', false)
  let healthMode = initialHealthMode
  let gameplayStatus = 200
  let sessionStatus = 200
  let stops = 0
  let connects = 0
  let runtimeChecks = 0
  let healthChecks = 0
  let healthFails = false
  let sessionResponse = null
  const live = { async stop() { stops++ } }
  const fetch = async path => {
    calls.push(path)
    if (path === '/api/auth/session') return sessionResponse ? sessionResponse() : Response.json(state, { status: sessionStatus })
    if (path.startsWith('/api/dev/')) return Response.json({ error: 'Access denied' }, { status: gameplayStatus })
    throw new Error(`Unexpected request ${path}`)
  }
  const verifyServerVersion = async isCurrent => {
    healthChecks++
    if (healthFails) throw new Error('Health unavailable')
    if (!isCurrent || isCurrent()) {
      gameplayEndpointsEnabled.value = healthMode !== 'Off'
      gameplayMode.value = healthMode
    }
  }
  const acceptProjection = value => {
    handlerProjection.value = value
    projection.value = value.raid
  }
  const clearSession = () => { session.value = null }
  const api = new Function(
    'session', 'handlerProjection', 'projection', 'journalEntries', 'error', 'gameplayMode',
    'gameplayAccessEnabled', 'gameplayEnabled', 'accountId', 'authState', 'transport', 'aiStatus',
    'fetch', 'verifyServerVersion', 'verifyGameplayRuntime', 'fetchItemCatalogs', 'connectLive',
    'acceptProjection', 'clearSession', 'stopOwnedConnection', 'clearLiveWarning',
    `let sessionRefreshSequence = 0, sessionMetadataStale = false, connection = null, liveRaidId = null, readyUpIntent = null,
       gameplayEpoch = 0, liveGeneration = 0, supportActionSequence = 0, pocketActionSequence = 0;
     const actionReceipts = { value: {} },
       readyUpPending = { value: false },
       supportActionPending = { value: false },
       supportPendingAction = { value: null },
       supportActionFeedback = { value: '' },
       supportActionError = { value: false },
       pocketActionPending = { value: false },
       pocketFeedback = { value: '' },
       motionReconciliationRequired = { value: false },
       motionSuspended = { value: true };
     ${compiled}
     return { restoreHandler, refreshSession, refreshProjection, request,
       setLive(value) { connection = value; liveRaidId = 'raid-one' } };`,
  )(
    session, handlerProjection, projection, journalEntries, error, gameplayMode,
    gameplayAccessEnabled, gameplayEnabled, accountId, authState, transport, aiStatus,
    fetch, verifyServerVersion, async () => { runtimeChecks++ }, () => {}, () => { connects++ },
    acceptProjection, clearSession, stopOwnedConnection, clearLiveWarning,
  )
  return {
    ...api, session, handlerProjection, projection, journalEntries, error, gameplayMode,
    gameplayAccessEnabled, gameplayEnabled, accountId, calls, transport, live,
    setState(value) { state = value },
    setHealthMode(value) { healthMode = value },
    setGameplayStatus(value) { gameplayStatus = value },
    setSessionStatus(value) { sessionStatus = value },
    setHealthFails(value) { healthFails = value },
    setSessionResponse(value) { sessionResponse = value },
    get stops() { return stops }, get connects() { return connects },
    get runtimeChecks() { return runtimeChecks }, get healthChecks() { return healthChecks },
  }
}

test('authenticated denied identity is retained without starting gameplay', async () => {
  const h = harness('AllowList')
  h.setState(identity('AllowList', false))
  await h.restoreHandler()
  assert.equal(h.accountId.value, 'account:one')
  assert.equal(h.handlerProjection.value, null)
  assert.ok(h.session.value)
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.runtimeChecks, 0)
  assert.equal(h.connects, 0)
})

test('identity-only polling refreshes health on mode and access changes before starting gameplay', async () => {
  const h = harness()
  await h.restoreHandler()
  h.setHealthMode('AllowList')
  h.setState(identity('AllowList', true, { raidId: 'raid-one' }))
  await h.refreshProjection()
  assert.equal(h.healthChecks, 1)
  assert.equal(h.gameplayEnabled.value, true)
  assert.equal(h.runtimeChecks, 1)
  assert.equal(h.connects, 1)
  assert.equal(h.session.value.playerId, 'player-one')
})

for (const status of [403, 404]) {
  test(`gameplay ${status} revalidates and releases live connection on access loss`, async () => {
    const h = harness('Everyone')
    h.setState(identity('Everyone', true, { raidId: 'raid-one' }))
    await h.restoreHandler()
    h.setLive(h.live)
    h.journalEntries.value = ['private gameplay']
    h.setHealthMode(status === 404 ? 'Off' : 'AllowList')
    h.setState(identity(status === 404 ? 'Off' : 'AllowList', false))
    h.setGameplayStatus(status)
    await h.refreshProjection()
    assert.ok(h.session.value)
    assert.equal(h.accountId.value, 'account:one')
    assert.equal(h.gameplayEnabled.value, false)
    assert.equal(h.projection.value, null)
    assert.deepEqual(h.journalEntries.value, [])
    assert.equal(h.handlerProjection.value, null)
    assert.equal(h.transport.value, 'Disconnected')
    assert.equal(h.stops, 1)
    assert.equal(h.calls.at(-1), '/api/auth/session')
    assert.equal(h.healthChecks, 2)
  })
}

test('a gameplay denial with unchanged access remains an error without signing out', async () => {
  const h = harness('AllowList')
  h.setState(identity('AllowList', true))
  await h.restoreHandler()
  h.setGameplayStatus(403)
  await h.refreshProjection()
  assert.ok(h.session.value)
  assert.equal(h.gameplayEnabled.value, true)
  assert.match(h.error.value, /Access denied/)
})

test('a command denial also revalidates the session', async () => {
  const h = harness('Everyone')
  h.setState(identity('Everyone', true))
  await h.restoreHandler()
  h.setState(identity('AllowList', false))
  h.setHealthMode('AllowList')
  h.setGameplayStatus(403)
  await assert.rejects(h.request('/api/dev/handler/support/action', h.session.value), /Access denied/)
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.calls.at(-1), '/api/auth/session')
})

for (const mode of ['Off', 'AllowList']) {
  test(`health failure during ${mode} access grant is retried before gameplay starts`, async () => {
    const h = harness(mode)
    h.setState(identity(mode, false))
    await h.restoreHandler()
    const grantedMode = mode === 'Off' ? 'Everyone' : mode
    h.setState(identity(grantedMode, true, { raidId: 'raid-one' }))
    h.setHealthMode(grantedMode)
    h.setHealthFails(true)
    await h.refreshProjection()
    assert.equal(h.gameplayEnabled.value, false)
    assert.match(h.error.value, /Health unavailable/)
    h.setHealthFails(false)
    await h.refreshProjection()
    assert.equal(h.gameplayEnabled.value, true)
    assert.equal(h.runtimeChecks, 1)
    assert.equal(h.connects, 1)
  })
}

test('an older session response cannot restore access after a newer denial', async () => {
  const h = harness('Everyone')
  h.setState(identity('Everyone', true))
  await h.restoreHandler()
  let release
  h.setSessionResponse(() => new Promise(resolve => { release = resolve }))
  const old = h.refreshSession(h.session.value)
  h.setSessionResponse(null)
  h.setState(identity('AllowList', false))
  h.setHealthMode('AllowList')
  await h.refreshSession(h.session.value)
  release(Response.json(identity('Everyone', true)))
  await old
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.gameplayMode.value, 'AllowList')
  assert.equal(h.handlerProjection.value, null)
})

test('expired session during gameplay revalidation is cleared', async () => {
  const h = harness('Everyone')
  h.setState(identity('Everyone', true))
  await h.restoreHandler()
  h.setSessionStatus(401)
  h.setGameplayStatus(403)
  await h.refreshProjection()
  assert.equal(h.session.value, null)
})

const realNames = [
  'isRecord', 'isUnauthorized', 'assertCurrentProjection', 'verifyServerVersion', 'verifyGameplayRuntime',
  'csrfToken', 'request', 'reconcilePollingTransport', 'acceptProjection', 'applySessionState', 'refreshSession',
  'refreshProjection', 'restoreHandler', 'connectLive', 'clearSession',
]
const realFunctions = source.statements.filter(node => ts.isFunctionDeclaration(node)
  && realNames.includes(node.name?.text)).map(node => node.getText(source)).join('\n')
const realCompiled = ts.transpileModule(realFunctions, {
  compilerOptions: { target: ts.ScriptTarget.ES2022, module: ts.ModuleKind.ESNext },
}).outputText
const rulesVersion = app.match(/const expectedRulesVersion = '([^']+)'/)[1]
const raid = {
  raidId: 'raid-one', revision: 1, rulesVersion, robot: {}, opportunities: [],
  myHealth: 40, myMaxHealth: 40, players: [], locations: [], events: [], encounters: [],
  myInventory: [], myExtractedLoot: [],
}
const enabledIdentity = () => ({
  ...identity('Everyone', true, raid),
  projection: { ...identity('Everyone', true, raid).projection, serverTime: new Date().toISOString(), comms: [] },
})
const flush = () => new Promise(resolve => setImmediate(resolve))

function realHarness() {
  const session = { value: null }, handlerProjection = { value: null }, projection = { value: null }
  const journalEntries = { value: [] }, error = { value: '' }, accountId = { value: '' }
  const gameplayMode = { value: 'Off' }, gameplayAccessEnabled = { value: false }
  const gameplayEndpointsEnabled = { value: false }, authState = { value: 'anonymous' }
  const gameplayEnabled = { get value() { return gameplayEndpointsEnabled.value && gameplayAccessEnabled.value } }
  const serverEnvironment = { value: 'UNKNOWN' }, serverPersistence = { value: 'Unknown' }
  const liveRaiderCap = { value: 0 }, worldRaidCapacity = { value: 2 }
  const transport = { value: 'Disconnected' }, aiStatus = { value: null }
  const actionReceipts = { value: {} }
  const now = { value: 0 }, calls = [], connections = []
  let state = identity('Off', false), mode = 'Off', handlerStatus = 200
  let csrfResponse = null, handlerResponse = null, startResponse = null, runtimeStatus = 200
  const fetch = async path => {
    calls.push(path)
    if (path === '/health') return Response.json({
      rulesVersion, environment: 'Production', gameplayMode: mode,
      gameplayEndpointsEnabled: mode !== 'Off', statePersistence: 'SqlServer', liveRaiderCap: 200, worldRaidCapacity: 200,
    })
    if (path === '/api/auth/session') return Response.json(state)
    if (path === '/api/auth/csrf') return csrfResponse ? csrfResponse() : Response.json({ token: 'csrf' })
    if (path === '/api/gameplay/status') return runtimeStatus === 200
      ? Response.json({ rulesVersion })
      : Response.json({ error: 'Expired' }, { status: runtimeStatus })
    if (path === '/api/dev/handler') {
      if (handlerResponse) return handlerResponse()
      return handlerStatus === 200 ? Response.json(enabledIdentity().projection)
        : Response.json({ error: 'Access denied' }, { status: handlerStatus })
    }
    throw new Error(`Unexpected request ${path}`)
  }
  class HubConnectionBuilder {
    withUrl() { return this }
    withAutomaticReconnect() { return this }
    build() {
      const live = {
        starts: 0, stops: 0, callbacks: {},
        on(name, callback) { this.callbacks[name] = callback },
        onreconnecting(callback) { this.callbacks.reconnecting = callback },
        onreconnected(callback) { this.callbacks.reconnected = callback },
        onclose(callback) { this.callbacks.close = callback },
        async start() { this.starts++; if (startResponse) await startResponse() },
        async stop() { this.stops++; this.callbacks.close?.() },
      }
      connections.push(live)
      return live
    }
  }
  const api = new Function(
    'session', 'handlerProjection', 'projection', 'journalEntries', 'error', 'accountId',
    'gameplayMode', 'gameplayAccessEnabled', 'gameplayEndpointsEnabled', 'gameplayEnabled',
    'authState', 'serverEnvironment', 'serverPersistence', 'liveRaiderCap', 'worldRaidCapacity', 'transport', 'aiStatus',
    'now', 'fetch', 'HubConnectionBuilder', 'expectedRulesVersion', 'stopOwnedConnection',
    'clearLiveWarning', 'liveClosedMessage', 'actionReceipts', 'supportActionSequence',
    'pocketActionSequence', 'supportActionPending', 'supportPendingAction',
    'supportActionFeedback', 'supportActionError', 'pocketActionPending', 'pocketFeedback',
    'readyUpPending',
    `let sessionRefreshSequence = 0, sessionMetadataStale = false, connection = null,
      liveRaidId = null, liveGeneration = 0, gameplayEpoch = 0, readyUpIntent = null, serverOffset = 0;
     const fetchItemCatalogs = async () => {};
      const syncActionReceipts = () => {};
      const journalSyncState = { value: 'idle' };
     const motionEnabled = { value: true };
     const motionRevision = { value: 0 };
     const motionReady = { value: false };
     const motionSuspended = { value: true };
     const motionJournalEligible = { value: false };
     const motionReconciliationRequired = { value: false };
     const documentVisible = { value: true };
     const knockoutMotionToken = { value: 0 };
     const knockoutMotionRaidId = { value: null };
     const knockoutLostItems = { value: [] };
     const nextTick = async () => {};
     const mergeJournal = (_, entries) => entries;
     ${realCompiled}
     return { restoreHandler, refreshProjection, refreshSession, connectLive, request };`,
  )(
    session, handlerProjection, projection, journalEntries, error, accountId,
    gameplayMode, gameplayAccessEnabled, gameplayEndpointsEnabled, gameplayEnabled,
    authState, serverEnvironment, serverPersistence, liveRaiderCap, worldRaidCapacity, transport, aiStatus,
    now, fetch, HubConnectionBuilder, rulesVersion, stopOwnedConnection, clearLiveWarning,
    'Live connection closed. Snapshot polling continues; your Raider still runs on the server.',
    actionReceipts, 0, 0, { value: false }, { value: null },
    { value: '' }, { value: false }, { value: false }, { value: '' }, { value: false },
  )
  return {
    ...api, session, handlerProjection, projection, journalEntries, error, accountId,
    gameplayMode, gameplayEnabled, gameplayEndpointsEnabled, transport, calls, connections,
    actionReceipts, worldRaidCapacity,
    setState(value) { state = value }, setMode(value) { mode = value },
    setHandlerStatus(value) { handlerStatus = value },
    setCsrfResponse(value) { csrfResponse = value },
    setHandlerResponse(value) { handlerResponse = value },
    setStartResponse(value) { startResponse = value },
    setRuntimeStatus(value) { runtimeStatus = value },
  }
}

test('real session and health handling transitions Off to live gameplay and back on 404', async () => {
  const h = realHarness()
  await h.restoreHandler()
  assert.equal(h.accountId.value, 'account:one')
  assert.equal(h.handlerProjection.value, null)
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.refreshProjection()
  await flush()
  assert.equal(h.gameplayMode.value, 'Everyone')
  assert.equal(h.gameplayEndpointsEnabled.value, true)
  assert.equal(h.worldRaidCapacity.value, 200)
  assert.equal(h.connections.length, 1)
  assert.equal(h.connections[0].starts, 1)
  assert.equal(h.projection.value.raidId, 'raid-one')
  h.setMode('Off')
  h.setState(identity('Off', false))
  h.setHandlerStatus(404)
  await h.refreshProjection()
  assert.equal(h.connections[0].stops, 1)
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.gameplayMode.value, 'Off')
  assert.equal(h.handlerProjection.value, null)
  assert.equal(h.projection.value, null)
  assert.equal(h.accountId.value, 'account:one')
  assert.ok(h.session.value)
})

test('a completed Home raid projection never starts a live raid connection', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  const state = identity('Everyone', true, {
    ...raid,
    raidId: 'completed-raid',
  })
  state.projection.isHome = true
  h.setState(state)

  await h.restoreHandler()

  assert.equal(h.transport.value, 'At home - polling')
  assert.equal(h.projection.value.raidId, 'completed-raid')
  assert.equal(h.connections.length, 0)
})

test('active live transport stops exactly once through both Home projection paths', async () => {
  for (const ingress of ['session', 'handler']) {
    const h = realHarness()
    h.setMode('Everyone')
    h.setState(enabledIdentity())
    await h.restoreHandler()
    await flush()
    assert.equal(h.connections.length, 1, ingress)
    assert.equal(h.connections[0].starts, 1, ingress)

    const homeState = enabledIdentity()
    homeState.projection.isHome = true
    homeState.projection.currentRaidId = 'completed-raid'
    homeState.projection.raid.raidId = 'completed-raid'
    if (ingress === 'session') {
      h.setState(homeState)
      await h.refreshSession(h.session.value)
    } else {
      h.setHandlerResponse(() => Response.json(homeState.projection))
      await h.refreshProjection()
    }

    assert.equal(h.connections[0].stops, 1, ingress)
    assert.equal(h.transport.value, 'At home - polling', ingress)
    if (ingress === 'handler') {
      await h.refreshProjection()
    } else {
      h.setState(homeState)
      await h.refreshSession(h.session.value)
    }
    assert.equal(h.connections[0].stops, 1, `${ingress} repeat`)
  }
})

test('an authenticated Raider at home shows polling instead of an artificial offline state', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState({
    ...identity('Everyone', true),
    projection: {
      ...identity('Everyone', true).projection,
      serverTime: new Date().toISOString(),
      comms: [],
    },
  })
  await h.restoreHandler()
  assert.equal(h.transport.value, 'At home - polling')
  assert.equal(h.connections.length, 0)
})

test('legacy Comms is never replayed by the durable projection fallback', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState({
    ...identity('Everyone', true),
    projection: {
      ...identity('Everyone', true).projection,
      serverTime: new Date().toISOString(),
      comms: [{
        sequence: 1,
        at: new Date().toISOString(),
        kind: 'HandlerSupportAction',
        text: 'Greed 40; reserve shifted 20 percentage points.',
      }],
      fullJournal: null,
    },
  })

  await h.restoreHandler()

  assert.deepEqual(h.journalEntries.value, [])
})

test('authoritative receipts replace false local rejections for pending and applied actions', () => {
  const actionReceipts = { value: {
    Spend: {
      state: 'rejected',
      text: 'The request failed before a response arrived.',
      commandId: 'lost-response',
    },
    ReadyUp: {
      state: 'rejected',
      text: 'The Ready Up response was lost.',
      commandId: 'lost-ready-up-response',
    },
  } }
  const journalEntries = { value: [{
    sequence: 4,
    sourceEventId: 'private:4:HandlerSupportAction:0',
    at: '2026-12-12T21:00:00Z',
    kind: 'HandlerSupportAction',
    channel: 'Support',
    text: 'The Spend request was accepted.',
    correlationId: 'lost-response',
    actionType: 'Spend',
    receiptOutcome: 'pending',
  }, {
    sequence: 5,
    sourceEventId: 'private:5:HandlerReadyUp:0',
    at: '2026-12-12T21:00:01Z',
    kind: 'HandlerReadyUp',
    channel: 'Hub',
    text: 'Ready Up is committed.',
    correlationId: 'lost-ready-up-response',
    actionType: 'ReadyUp',
    receiptOutcome: 'applied',
  }] }
  const sync = new Function(
    'actionReceipts',
    'journalEntries',
    'handlerProjection',
    'rejectedActionText',
    'isDevelopment',
    'latestActionReceiptEntry',
    'actionReceiptOutcome',
    `${receiptCompiled}\nreturn syncActionReceipts;`,
  )(
    actionReceipts,
    journalEntries,
    { value: null },
    message => message,
    { value: false },
    latestActionReceiptEntry,
    actionReceiptOutcome,
  )

  sync()

  assert.equal(actionReceipts.value.Spend.state, 'pending')
  assert.match(actionReceipts.value.Spend.text, /waiting for the next autonomous economy decision/)
  assert.equal(actionReceipts.value.ReadyUp.state, 'applied')
  assert.equal(
    actionReceipts.value.ReadyUp.text,
    'Ready Up applied. The Raider is queued for the next eligible admission.',
  )
  assert.doesNotMatch(
    actionReceipts.value.ReadyUp.text,
    /Save|Spend|economy decision/,
  )
})

test('runtime verification 401 clears the newly accepted private session', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setRuntimeStatus(401)
  h.setState(identity('Everyone', true))
  await h.restoreHandler()
  await flush()
  assert.equal(h.session.value, null)
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.handlerProjection.value, null)
  assert.deepEqual(h.actionReceipts.value, {})
})

test('live startup 401 clears the current session', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  h.setStartResponse(() => {
    throw Object.assign(new Error('401 Unauthorized'), { status: 401 })
  })
  await h.restoreHandler()
  await flush()
  assert.equal(h.session.value, null)
  assert.equal(h.gameplayEnabled.value, false)
})

test('a successful in-flight projection cannot return after revocation and regrant', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.restoreHandler()
  await flush()
  let release
  h.setHandlerResponse(() => new Promise(resolve => { release = resolve }))
  const old = h.request('/api/dev/handler', h.session.value)
  h.setState(identity('AllowList', false))
  h.setMode('AllowList')
  await h.refreshSession(h.session.value)
  h.setHandlerResponse(null)
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.refreshSession(h.session.value)
  release(Response.json(enabledIdentity().projection))
  await assert.rejects(old, /Gameplay access changed/)
  assert.equal(h.gameplayEnabled.value, true)
})

test('a delayed 401 cannot clear a regranted session', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.restoreHandler()
  await flush()
  let release
  h.setHandlerResponse(() => new Promise(resolve => { release = resolve }))
  const old = h.refreshProjection()
  h.setState(identity('AllowList', false))
  h.setMode('AllowList')
  await h.refreshSession(h.session.value)
  h.setHandlerResponse(null)
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.refreshSession(h.session.value)
  release(Response.json({ error: 'Expired' }, { status: 401 }))
  await old
  await flush()
  assert.equal(h.gameplayEnabled.value, true)
  assert.ok(h.session.value)
})

for (const path of ['/api/dev/handler/support/action', '/api/auth/sessions/revoke-all']) {
  test(`stale CSRF cannot dispatch ${path} after a session replacement`, async () => {
    const h = realHarness()
    h.setMode('Everyone')
    h.setState(identity('Everyone', true))
    await h.restoreHandler()
    await flush()
    let release
    h.setCsrfResponse(() => new Promise(resolve => { release = resolve }))
    const pending = h.request(path, h.session.value, {
      method: 'POST',
      body: JSON.stringify({}),
    })
    await flush()
    h.setState(identity('AllowList', false))
    h.setMode('AllowList')
    await h.refreshSession(h.session.value)
    h.setState(identity('Everyone', true))
    h.setMode('Everyone')
    await h.refreshSession(h.session.value)
    release(Response.json({ token: 'stale-csrf' }))
    await assert.rejects(pending, /before the request was sent/)
    assert.equal(h.calls.includes(path), false)
  })
}

test('a stale CSRF response cannot start a second connection after revocation and regrant', async () => {
  const h = realHarness()
  let release
  h.setCsrfResponse(() => new Promise(resolve => { release = resolve }))
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.restoreHandler()
  await flush()
  assert.equal(h.connections.length, 0)
  h.setState(identity('AllowList', false))
  h.setMode('AllowList')
  await h.refreshSession(h.session.value)
  h.setCsrfResponse(null)
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.refreshSession(h.session.value)
  await flush()
  release(Response.json({ token: 'old-csrf' }))
  await flush()
  assert.equal(h.connections.length, 1)
  assert.equal(h.connections[0].starts, 1)
})

test('revocation stops an in-progress live start and its completion cannot restore live state', async () => {
  const h = realHarness()
  let release
  h.setStartResponse(() => new Promise(resolve => { release = resolve }))
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.restoreHandler()
  await flush()
  assert.equal(h.connections[0].starts, 1)
  h.setState(identity('AllowList', false))
  h.setMode('AllowList')
  h.setHandlerStatus(403)
  await h.refreshProjection()
  assert.equal(h.connections[0].stops, 1)
  release()
  await flush()
  assert.equal(h.transport.value, 'Disconnected')
  assert.equal(h.gameplayEnabled.value, false)
  assert.equal(h.projection.value, null)
})

test('gameplay access revocation clears Handler receipts from the released session', async () => {
  const h = realHarness()
  h.setMode('Everyone')
  h.setState(enabledIdentity())
  await h.restoreHandler()
  h.actionReceipts.value.Calm = {
    state: 'applied',
    text: 'Old session receipt',
    remainingSignal: 2,
  }
  h.setState(identity('AllowList', false))
  h.setMode('AllowList')
  await h.refreshSession(h.session.value)
  assert.deepEqual(h.actionReceipts.value, {})
})

test('account actions and Pocket designation clear a locally expired session', async () => {
  const unauthorized = Object.assign(new Error('Request failed (401)'), { status: 401 })
  let cleared = 0
  const cleanup = new Function(
    'session', 'authState', 'request', 'clearSession', 'window', 'error',
    `let gameplayEpoch = 0;\n${reviewCleanupCompiled}\nreturn { endSession, designatePocket };`,
  )(
    { value: { sessionKey: 'expired', slot: 'raider-one' } },
    { value: 'authenticated' },
    async () => { throw unauthorized },
    () => { cleared++ },
    { confirm: () => true },
    { value: '' },
  )
  await cleanup.endSession('signout')
  assert.equal(cleared, 1)

  const session = { value: { sessionKey: 'expired', slot: 'raider-one' } }
  const pocketActionPending = { value: false }
  const pocketFeedback = { value: '' }
  const pocketCleanup = new Function(
    'session', 'pocketActionPending', 'pocketFeedback', 'request', 'refreshProjection',
    'clearSession', 'gameplayAccessEnabled', 'crypto',
    `let pocketActionSequence = 0;\n${reviewCleanupCompiled}\nreturn designatePocket;`,
  )(
    session,
    pocketActionPending,
    pocketFeedback,
    async () => { throw unauthorized },
    async () => {},
    () => {
      cleared++
      session.value = null
      pocketActionPending.value = false
      pocketFeedback.value = ''
    },
    { value: true },
    { randomUUID: () => 'pocket-uuid' },
  )
  await pocketCleanup('item-one')
  assert.equal(cleared, 2)
  assert.equal(session.value, null)
  assert.equal(pocketActionPending.value, false)
  assert.equal(pocketFeedback.value, '')

  const replacementSession = { value: null }
  let rejectAccountAction
  let staleCleared = 0
  const staleAccountAction = new Function(
    'session', 'authState', 'request', 'clearSession', 'window', 'error',
    `let gameplayEpoch = 0;\n${reviewCleanupCompiled}\nreturn endSession;`,
  )(
    replacementSession,
    { value: 'anonymous' },
    () => new Promise((_, reject) => { rejectAccountAction = reject }),
    () => { staleCleared++ },
    { confirm: () => true },
    { value: '' },
  )
  const pendingAccountAction = staleAccountAction('signout')
  replacementSession.value = { sessionKey: 'replacement', slot: 'raider-one' }
  rejectAccountAction(unauthorized)
  await pendingAccountAction
  assert.equal(staleCleared, 0)
  assert.equal(replacementSession.value.sessionKey, 'replacement')
})
