import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import {
  arePlayersCoPresent,
  callsign,
  diaryMark,
  diaryDisplayFor,
  displayLocation,
  formatElapsedSince,
  formatRelativeWait,
  hasForbiddenPlayerText,
  projectCondition,
  projectPresence,
} from '../src/ux3.ts'

const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
const pinned = readFileSync(new URL('../src/components/PinnedTopBar.vue', import.meta.url), 'utf8')
const nowStrip = readFileSync(new URL('../src/components/NowStrip.vue', import.meta.url), 'utf8')
const loadout = readFileSync(new URL('../src/components/RaidLoadoutCard.vue', import.meta.url), 'utf8')
const actions = readFileSync(new URL('../src/components/HandlerActionBoard.vue', import.meta.url), 'utf8')
const diary = readFileSync(new URL('../src/components/HandlerCommsPanel.vue', import.meta.url), 'utf8')
const result = readFileSync(new URL('../src/components/RaidResultCard.vue', import.meta.url), 'utf8')
const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')

test('Pinned stats keep labels and avoid an invented Backpack capacity', () => {
  for (const label of ['Condition', 'Signal', 'Backpack', 'Credits']) {
    assert.match(pinned, new RegExp(`>${label}<`))
  }
  assert.match(pinned, /backpackCount/)
  assert.match(pinned, /cr at risk/)
  assert.doesNotMatch(pinned, /\/ 6|\/6/)
  assert.match(pinned, /nextSignalAt/)
})

test('Now labels relative time and uses rounds for fights without raw technical units', () => {
  assert.equal(formatRelativeWait('2026-01-01T00:00:30Z', Date.parse('2026-01-01T00:00:00Z')), 'under a minute')
  assert.equal(formatRelativeWait('2026-01-01T00:02:01Z', Date.parse('2026-01-01T00:00:00Z')), '3 min')
  assert.equal(formatElapsedSince('2026-01-01T00:00:00Z', Date.parse('2026-01-01T00:03:00Z')), '3 min')
  assert.match(nowStrip, /view\.phase/)
  assert.match(nowStrip, /for \$\{elapsed\}/)
  assert.match(nowStrip, /Robot/)
  assert.match(nowStrip, /Raider Condition/)
  assert.match(nowStrip, /Shield Charge/)
  assert.doesNotMatch(nowStrip, /server time|ticks|ETA|seconds|progress%\}/i)
})

test('Loadout is in-raid-only, collapsible, help-labelled and opens the single Gear source', () => {
  assert.match(app, /<RaidLoadoutCard v-if="handlerProjection\?\.loadout"/)
  assert.match(app, /@open-gear="openGear"/)
  assert.match(loadout, /Shield \{\{/)
  assert.match(loadout, /Charge/)
  assert.match(loadout, /Weapon/)
  assert.match(loadout, /Supplies/)
  assert.match(loadout, /initialCollapsed/)
  assert.match(loadout, /prefers|matchMedia|innerHeight/)
  assert.match(app, /@designate-pocket="designatePocket"/)
  assert.match(app, /\/api\/dev\/handler\/pocket\/designate/)
})

test('Handler cards cover availability and every accepted receipt state', () => {
  assert.match(actions, /action\.available \? 'Available now\.' : action\.reasonText/)
  assert.match(actions, /Field actions open when the Raider deploys/)
  assert.match(actions, /receiptLabels/)
  for (const state of ['accepted', 'pending', 'applied', 'rejected', 'expired']) {
    assert.match(actions, new RegExp(`${state}:`))
  }
  assert.match(actions, /action\.action === 'Board'.*action\.available/s)
  assert.match(actions, /remainingSignal/)
  assert.match(app, /actionReceipts\.value\[action\]/)
  assert.match(app, /acceptedActionText/)
  assert.match(app, /rejectedActionText/)
  assert.match(app, /Spend was applied at the next autonomous economy decision\./)
  assert.doesNotMatch(app, /Spend is queued for the next economy decision\./)
  assert.match(app, /requestSequence !== supportActionSequence/)
  assert.match(app, /function clearSession[\s\S]*actionReceipts\.value = \{\}/)
  assert.match(app, /async function syncPrivateJournal[\s\S]*isUnauthorized\(cause\)[\s\S]*clearSession/)
  assert.match(app, /async function endSession[\s\S]*requestEpoch !== gameplayEpoch/)
})

test('Diary categories have one icon and accent without textual prefixes', () => {
  const categories = ['routine', 'loot', 'rare', 'handler', 'danger', 'extraction', 'knockedout', 'settlement']
  for (const category of categories) {
    assert.ok(diaryMark({ category, emphasis: 'normal' }).icon)
    assert.match(css, new RegExp(`diary-${category}`))
  }
  assert.match(diary, /diary-entry-line/)
  assert.match(diary, /aria-label="diaryMark/)
  assert.match(diary, /Catching up…/)
  assert.match(diary, /Diary could not sync/)
  assert.match(diary, /What do the marks mean/)
  assert.doesNotMatch(diary, /(?:Handler|Found|Danger|Extracted):/)
  assert.equal(diaryDisplayFor({ kind: 'SearchCompleted' }).category, 'loot')
  assert.equal(diaryDisplayFor({ kind: 'ItemAllocated', itemValue: 150 }).category, 'rare')
  assert.equal(diaryDisplayFor({ kind: 'KnockedOutReturn' }).category, 'settlement')
})

test('player copy rejects IDs, hidden modifiers, odds and technical labels', () => {
  for (const forbidden of [
    'HP 40/40',
    'ETA 30s',
    'rules version',
    'revision 3',
    'server time',
    '40% mitigation',
    'Greed 30',
    'Mood -2',
    'resilience 3',
    '12% chance',
    'raid abcdef123456',
    'desperanza_gate',
  ]) {
    assert.equal(hasForbiddenPlayerText(forbidden), true, forbidden)
  }
  assert.equal(hasForbiddenPlayerText('The Raider extracted with the Left Boot.'), false)
  assert.equal(displayLocation('desperanza_gate'), 'Desperanza Gate')
  assert.equal(displayLocation('service-depot'), 'Service Depot')
  assert.equal(callsign('Mira "Refund" Malone'), 'Refund')
  assert.equal(callsign('Desperanza Raider 003'), 'Raider 003')
  assert.equal(callsign('account:private@example.test'), 'Raider')
  assert.equal(callsign('Unsafe "bad\nname" Person'), 'Raider')
  assert.equal(callsign('Long "this is far too long to be a callsign" Name'), 'Raider')
})

test('Home Condition is historical and never falls back to live full health', () => {
  assert.deepEqual(projectCondition({
    isHome: true,
    raid: { myHealth: 0, myMaxHealth: 40 },
    lastReturnSummary: {
      outcome: 'KnockedOut',
      terminalCondition: 0,
      maxCondition: 40,
    },
  }), {
    mode: 'last-raid',
    label: 'Last raid: Knocked out',
    condition: 0,
    maxCondition: 40,
  })
  assert.equal(projectCondition({
    isHome: true,
    raid: { myHealth: 31, myMaxHealth: 40 },
    lastReturnSummary: {
      outcome: 'Extracted',
      terminalCondition: 31,
      maxCondition: 40,
    },
  }).label, 'Last raid: 31/40')
  assert.equal(projectCondition({
    isHome: true,
    raid: { myHealth: 40, myMaxHealth: 40 },
    lastReturnSummary: {
      outcome: 'Extracted',
      terminalCondition: 40,
      maxCondition: 40,
    },
  }).label, 'Last raid: Extracted')
  assert.equal(projectCondition({
    isHome: true,
    raid: { myHealth: 40, myMaxHealth: 40 },
    lastReturnSummary: { outcome: 'KnockedOut' },
  }).mode, 'unavailable')
  assert.equal(projectCondition({
    isHome: true,
    raid: { myHealth: 40, myMaxHealth: 40 },
  }).mode, 'unavailable')
  assert.deepEqual(projectCondition({
    isHome: false,
    raid: { myHealth: 27, myMaxHealth: 40 },
  }), {
    mode: 'live',
    label: null,
    condition: 27,
    maxCondition: 40,
  })
})

test('presence switches from hub residents at Home to committed co-presence in a raid', () => {
  const stationary = {
    playerId: 'stationary',
    location: 'Entry Tunnel',
    activity: 'Ready',
  }
  const traveling = {
    playerId: 'traveling',
    location: 'Entry Tunnel',
    activity: 'Traveling',
  }
  assert.equal(arePlayersCoPresent(stationary, traveling), false)
  assert.equal(arePlayersCoPresent(traveling, stationary), false)
  assert.equal(arePlayersCoPresent(
    stationary,
    { ...traveling, activity: 'Searching' },
  ), true)
  assert.deepEqual(projectPresence({
    isHome: true,
    ownerSlot: 'raider-one',
    hubResidents: [
      { slot: 'raider-one', displayName: 'Mira "Owner" Malone', status: 'Resting' },
      { slot: 'raider-two', displayName: 'Kip "Refund" Vale', status: 'At the Gear Weirdos' },
    ],
    raidPlayers: [
      { ...stationary, displayName: 'Stale "Old Raid" Person' },
    ],
  }), [{
    callsign: 'Refund',
    detail: 'At the Gear Weirdos',
  }])
  assert.deepEqual(projectPresence({
    isHome: false,
    ownerPlayerId: 'stationary',
    raidPlayers: [
      { ...stationary, displayName: 'Mira "Owner" Malone' },
      {
        ...traveling,
        displayName: 'Kip "Refund" Vale',
        activity: 'Searching',
      },
    ],
  }), [{
    callsign: 'Refund',
    detail: null,
  }])
  assert.deepEqual(projectPresence({
    isHome: true,
    ownerSlot: 'raider-one',
    hubResidents: [],
  }), [])
  assert.match(app, /projectPresence\(/)
})

test('public shared displays already use callsigns without exposing full names', () => {
  assert.equal(callsign('Wet Socks'), 'Wet Socks')
  assert.equal(callsign('this name is far too long to be public'), 'Raider')
})

test('raid result omits unavailable optional fields and keeps Records navigation', () => {
  assert.match(result, /result\.creditsDelta !== null/)
  assert.match(result, /result\.wear\.length/)
  assert.match(result, /result\.funnyLine/)
  assert.match(result, /result\.highlights\.slice\(0, 2\)/)
  assert.match(result, /See full raid result/)
  assert.match(diary, /event\.raidResult/)
  assert.match(app, /open-records="openRecords"/)
})

test('UX-3 mobile and desktop basics cover 360px, targets, focus and reduced motion', () => {
  assert.match(css, /@media \(max-width: 370px\)/)
  assert.match(css, /button, summary\s*\{ min-height: 44px;/)
  assert.match(css, /outline:\s*2px solid/)
  assert.match(css, /prefers-reduced-motion/)
  assert.match(css, /\.unread-jump\s*\{ animation: none;/)
  assert.match(css, /@media \(max-width: 640px\)[\s\S]*\.diary-scroll\s*\{\s*max-height:\s*68dvh;[\s\S]*overflow-y:\s*auto;/)
})

function contrast(left, right) {
  const luminance = hex => {
    const channels = hex.match(/[a-f\d]{2}/gi).map(value => Number.parseInt(value, 16) / 255)
      .map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4)
    return channels[0] * 0.2126 + channels[1] * 0.7152 + channels[2] * 0.0722
  }
  const a = luminance(left)
  const b = luminance(right)
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05)
}

test('approved body and muted text contrast meet 4.5:1 on the canvas', () => {
  assert.ok(contrast('#f4f6fb', '#0b1020') >= 4.5)
  assert.ok(contrast('#b7c0d8', '#0b1020') >= 4.5)
})
