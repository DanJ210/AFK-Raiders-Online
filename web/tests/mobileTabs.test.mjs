import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import {
  canClearCommsUnread,
  isMobileTab,
  mobileTabs,
  shouldMarkCommsUnread,
  useMobileTabs,
} from '../src/mobileTabs.ts'

test('mobile tabs keep Comms in the center and default to it', () => {
  assert.deepEqual(mobileTabs.map(tab => tab.id), ['hub', 'raider', 'comms', 'signal', 'stash'])
  assert.equal(mobileTabs[2].id, 'comms')
  assert.equal(useMobileTabs().activeTab.value, 'comms')
})

test('mobile tab selection accepts only known destinations', () => {
  const tabs = useMobileTabs()
  assert.equal(tabs.selectTab('signal'), true)
  assert.equal(tabs.activeTab.value, 'signal')
  assert.equal(isMobileTab('stash'), true)
  assert.equal(isMobileTab('inventory'), false)
  assert.equal(tabs.selectTab('inventory'), false)
  assert.equal(tabs.activeTab.value, 'signal')
})

test('App groups Comms, Raider, Signal, Hub and Stash through reusable panels', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  assert.match(app, /<MobileTabPanel tab="hub"/)
  assert.match(app, /<MobileTabPanel tab="raider"/)
  assert.match(app, /<MobileTabPanel tab="comms"/)
  assert.match(app, /<MobileTabPanel tab="signal"/)
  assert.match(app, /<MobileTabPanel tab="stash"/)
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(app, /<MobileTabNav/)
  assert.doesNotMatch(app, /CONTINUOUS HANDLER COMMS FEED/)
})

test('mobile navigation emphasizes Comms and hides inactive panels only on narrow screens', () => {
  const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')
  const nav = readFileSync(new URL('../src/components/MobileTabNav.vue', import.meta.url), 'utf8')
  const panel = readFileSync(new URL('../src/components/MobileTabPanel.vue', import.meta.url), 'utf8')

  assert.match(nav, /'is-comms': tab\.id === 'comms'/)
  assert.match(panel, /'is-mobile-active': activeTab === tab/)
  assert.match(css, /@media \(max-width: 640px\)/)
  assert.match(css, /\.mobile-tab-panel\s*\{\s*display:\s*none/)
  assert.match(css, /\.mobile-tab-panel\.is-mobile-active\s*\{\s*display:\s*block/)
  assert.match(css, /\.mobile-tab-button\.is-comms[\s\S]*min-height:\s*62px/)
})

test('Comms owns filters, unread state and scroll recovery in a reusable component', () => {
  const component = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  assert.match(component, /watch\(\(\) => props\.entries/)
  assert.match(component, /function onScroll/)
  assert.match(component, /function scrollToTop/)
  assert.match(component, /newestJournalEntries\(props\.entries/)
  assert.match(component, /New transmission received/)
})

test('hidden Comms arrivals stay unread until the visible panel reaches newest', () => {
  assert.equal(shouldMarkCommsUnread(false, true), true)
  assert.equal(shouldMarkCommsUnread(true, true), false)
  assert.equal(shouldMarkCommsUnread(true, false), true)
  assert.equal(canClearCommsUnread(false, true), false)
  assert.equal(canClearCommsUnread(true, false), false)
  assert.equal(canClearCommsUnread(true, true), true)

  const component = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  assert.match(component, /shouldMarkCommsUnread\(props\.visible/)
  assert.match(component, /canClearCommsUnread\(props\.visible/)
  assert.match(component, /watch\(\(\) => props\.visible/)
})
