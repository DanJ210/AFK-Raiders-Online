import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import * as Vue from 'vue'
import { compile } from '@vue/compiler-dom'
import { renderToString } from '@vue/server-renderer'

const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
const buttons = [...app.matchAll(/<button v-if="providers\.(?:microsoft|google)"[^>]*>[^<]*<\/button>/g)]
  .map(match => match[0]).join('\n')
const { code } = compile(`<div>${buttons}</div>`, { mode: 'function', prefixIdentifiers: true })
const render = new Function('Vue', code)(Vue)

test('Microsoft-only configuration renders Microsoft but no Google sign-in button', async () => {
  const html = await renderToString(Vue.createSSRApp({
    render,
    setup: () => ({
      providers: { microsoft: true, google: false },
      connecting: false,
      serverReady: true,
      authState: 'anonymous',
      signInProvider: () => {},
    }),
  }))
  assert.match(html, /Continue with Microsoft/)
  assert.doesNotMatch(html, /Continue with Google/)
})

test('Google remains independently optional', async () => {
  const html = await renderToString(Vue.createSSRApp({
    render,
    setup: () => ({
      providers: { microsoft: false, google: true },
      connecting: false,
      serverReady: true,
      authState: 'anonymous',
      signInProvider: () => {},
    }),
  }))
  assert.match(html, /Continue with Google/)
  assert.doesNotMatch(html, /Continue with Microsoft/)
})

test('a completed provider sign-in renders the full-alpha state without account controls', async () => {
  const panel = app.match(/<template v-if="authState === 'capacity-full'">[\s\S]*?<\/template>/)[0]
  const { code } = compile(panel, { mode: 'function', prefixIdentifiers: true })
  const render = new Function('Vue', code)(Vue)
  const html = await renderToString(Vue.createSSRApp({
    render,
    setup: () => ({ authState: 'capacity-full', connecting: false, endSession: () => {} }),
  }))
  assert.match(html, /Alpha is full — try again later\./)
  assert.match(html, /Sign-in succeeded/)
  assert.doesNotMatch(html, /Age confirmation|Continue with Microsoft/)
})

test('runtime header and Production identity-only account controls render without gameplay', async () => {
  const header = app.match(/<span class="environment">.*?<\/span>/)[0]
  const panel = app.match(/<section v-else-if="!gameplayEnabled"[\s\S]*?<\/section>/)[0]
    .replace('v-else-if', 'v-if')
  const navigation = app.match(/<MobileTabNav[\s\S]*?\/>/)[0]
  const { code } = compile(`<div>${header}${panel}${navigation}</div>`, { mode: 'function', prefixIdentifiers: true })
  const render = new Function('Vue', code)(Vue)
  const components = { MobileTabNav: { render: () => Vue.h('nav', 'Gameplay navigation') } }
  for (const displayName of ['Short', 'A representative longer Handler name for the signed-in account']) {
    const html = await renderToString(Vue.createSSRApp({
      render,
      components,
      setup: () => ({
        gameplayEnabled: false, serverEnvironment: 'PRODUCTION',
        gameplayMode: 'Off', accountId: 'account:test-operator',
        session: {}, handlerProjection: { displayName }, error: '', endSession: () => {},
        serverPersistence: 'SQLSERVER',
      }),
    }))
    assert.match(html, /IDENTITY ONLY \/ PRODUCTION/)
    assert.match(html, /Gameplay is disabled/)
    assert.match(html, /My account/)
    assert.match(html, /account:test-operator/)
    assert.ok(html.includes(displayName))
    assert.match(html, /Sign out all sessions/)
    assert.doesNotMatch(html, /DEVELOPMENT|Ready Up|Call Extract|Gameplay navigation/)
  }
  const html = await renderToString(Vue.createSSRApp({
    render,
    components,
    setup: () => ({
      gameplayEnabled: true, serverEnvironment: 'LIVETESTING', session: {},
      gameplayMode: 'Everyone', accountId: 'account:test-operator',
      activeTab: 'comms', commsUnread: false, handlerProjection: {}, stashCount: 0, selectMobileTab: () => {},
      serverPersistence: 'SQLSERVER',
    }),
  }))
  assert.match(html, /AUTONOMOUS DUTY \/ LIVETESTING/)
  assert.match(html, /Gameplay navigation/)
  assert.doesNotMatch(html, /Gameplay is disabled/)
})

test('Production allow-list denials render invite-only messaging and own account ID', async () => {
  const panel = app.match(/<section v-else-if="!gameplayEnabled"[\s\S]*?<\/section>/)[0]
    .replace('v-else-if', 'v-if')
  const { code } = compile(panel, { mode: 'function', prefixIdentifiers: true })
  const render = new Function('Vue', code)(Vue)
  const html = await renderToString(Vue.createSSRApp({
    render,
    setup: () => ({
      gameplayEnabled: false,
      gameplayMode: 'AllowList',
      accountId: 'account:invite-check',
      serverEnvironment: 'PRODUCTION',
      serverPersistence: 'SQLSERVER',
      handlerProjection: { displayName: 'Operator' },
      error: '',
      endSession: () => {},
    }),
  }))
  assert.match(html, /Alpha testing is invite-only right now/)
  assert.match(html, /account:invite-check/)
  assert.doesNotMatch(html, /Ready Up|Call Extract/)
})
