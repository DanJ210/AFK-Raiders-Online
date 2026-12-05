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
      signInProvider: () => {},
    }),
  }))
  assert.match(html, /Continue with Google/)
  assert.doesNotMatch(html, /Continue with Microsoft/)
})
