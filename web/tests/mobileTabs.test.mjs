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

test('mobile tabs expose the five UX-1 destinations and default to Diary', () => {
  assert.deepEqual(
    mobileTabs.map(tab => tab.id),
    ['handler', 'diary', 'raider', 'gear', 'records'],
  )
  assert.equal(mobileTabs[1].id, 'diary')
  assert.equal(useMobileTabs().activeTab.value, 'diary')
})

test('mobile tab selection accepts only known destinations', () => {
  const tabs = useMobileTabs()
  assert.equal(tabs.selectTab('handler'), true)
  assert.equal(tabs.activeTab.value, 'handler')
  assert.equal(isMobileTab('gear'), true)
  assert.equal(isMobileTab('inventory'), false)
  assert.equal(tabs.selectTab('inventory'), false)
  assert.equal(tabs.activeTab.value, 'handler')
})

test('App groups Handler, Diary, Raider, Gear and Records through reusable panels', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  assert.match(app, /<MobileTabPanel tab="handler"/)
  assert.match(app, /<MobileTabPanel tab="diary"/)
  assert.match(app, /<MobileTabPanel tab="raider"/)
  assert.match(app, /<MobileTabPanel tab="gear"/)
  assert.match(app, /<MobileTabPanel tab="records"/)
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(app, /<MobileTabNav/)
  assert.match(app, /v-if="isRaidActive" tab="records"/)
  assert.match(app, /supportActionFeedback.*role="status"/s)
  assert.match(app, /const backpackCount = computed[\s\S]*isHome[\s\S]*myInventory\.length/)
  assert.doesNotMatch(app, /RECENT HUB COMMS/)
})

test('mobile navigation emphasizes Comms and hides inactive panels only on narrow screens', () => {
  const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')
  const nav = readFileSync(new URL('../src/components/MobileTabNav.vue', import.meta.url), 'utf8')
  const panel = readFileSync(new URL('../src/components/MobileTabPanel.vue', import.meta.url), 'utf8')

  assert.match(nav, /'is-diary': tab\.id === 'diary'/)
  assert.match(panel, /'is-mobile-active': activeTab === tab/)
  assert.match(css, /@media \(max-width: 640px\)/)
  assert.match(css, /\.mobile-tab-panel\s*\{\s*display:\s*none/)
  assert.match(css, /\.mobile-tab-panel\.is-mobile-active\s*\{\s*display:\s*block/)
  assert.match(css, /\.mobile-tab-button\.is-diary[\s\S]*min-height:\s*62px/)
  assert.doesNotMatch(css, /handler-actions \.secondary:not\(\.duty-toggle\)[\s\S]*display:\s*none/)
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
  assert.match(component, /New diary entry/)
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
