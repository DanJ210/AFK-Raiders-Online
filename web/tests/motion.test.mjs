import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import {
  addedItemsByIdentity,
  extractionRemainingPercent,
  isRaidRailPhase,
  raidRailPosition,
  shouldAnimateCommittedChange,
} from '../src/motion.ts'

const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')

test('motion arms only for a newer committed visible value', () => {
  assert.equal(shouldAnimateCommittedChange(true, 4, 5, '10', '9'), true)
  assert.equal(shouldAnimateCommittedChange(false, 4, 5, '10', '9'), false)
  assert.equal(shouldAnimateCommittedChange(true, 5, 5, '10', '9'), false)
  assert.equal(shouldAnimateCommittedChange(true, 4, 5, '10', '10'), false)
  assert.equal(shouldAnimateCommittedChange(true, 5, 4, '10', '9'), false)
})

test('loot motion compares item identity, including equal-value replacements', () => {
  const previous = [
    { instanceId: 'router-1', value: 180 },
    { instanceId: 'coupler-2', value: 35 },
  ]
  assert.deepEqual(addedItemsByIdentity(previous, [
    ...previous,
    { instanceId: 'router-9', value: 180 },
  ]), [{ instanceId: 'router-9', value: 180 }])
  assert.deepEqual(addedItemsByIdentity(previous, previous), [])
})

test('rail and extraction positions use only committed presentation values', () => {
  assert.equal(raidRailPosition('Deploying'), 0)
  assert.equal(raidRailPosition('Searching · Market'), 50)
  assert.equal(raidRailPosition('Extracting'), 100)
  assert.equal(extractionRemainingPercent(0), 100)
  assert.equal(extractionRemainingPercent(375), 62)
  assert.equal(isRaidRailPhase('Hub'), false)
  assert.equal(isRaidRailPhase('Packing'), true)
})

test('reconnect, visibility and reduced motion are presentation guards', () => {
  assert.match(app, /motionSuspended/)
  assert.match(app, /refreshAsReconciliation/)
  assert.match(app, /prefers-reduced-motion/)
  assert.match(app, /motionReconciliationRequired/)
  assert.match(app, /motionJournalEligible/)
  assert.match(app, /reducedMotionMedia\.addEventListener/)
  assert.doesNotMatch(app, /motionRevision\.value\+\+.*deadlineAt/su)
  assert.match(css, /prefers-reduced-motion: reduce/)
  assert.match(css, /transition: none !important/)
  assert.match(css, /animation: none !important/)
  assert.match(css, /condition-ghost 1s/)
  assert.match(css, /knockout-grey 1050ms/)
})

test('stale motion cues clear across view, raid and loadout transitions', () => {
  const comms = readFileSync(new URL('../src/components/HandlerCommsPanel.vue', import.meta.url), 'utf8')
  const gear = readFileSync(new URL('../src/components/GearTab.vue', import.meta.url), 'utf8')
  const pinned = readFileSync(new URL('../src/components/PinnedTopBar.vue', import.meta.url), 'utf8')
  const loadout = readFileSync(new URL('../src/components/RaidLoadoutCard.vue', import.meta.url), 'utf8')
  const now = readFileSync(new URL('../src/components/NowStrip.vue', import.meta.url), 'utf8')

  assert.match(comms, /watch\(activeView/)
  assert.match(comms, /motionJournalEligible/)
  assert.match(comms, /clearReceiptMotion/)
  assert.match(comms, /is-receipt-expanded/)
  assert.match(gear, /watch\(\(\) => props\.raidActive/)
  assert.match(pinned, /watch\(\(\) => props\.condition\.mode/)
  assert.match(loadout, /shieldHitCue\.value = 0/)
  assert.match(loadout, /weaponWearCue\.value = 0/)
  assert.match(now, /<span class="now-stage-label">\{\{ label \}\}<\/span>/)
})

test('receipt expansion releases the open height and attack cues stay toggle-armed', () => {
  assert.match(css, /\.combat-receipt\[open\] \.combat-receipt-motion \{/)
  assert.match(css, /max-height: none/)
  assert.match(css, /\.combat-receipt\[open\] \.combat-receipt-motion\.is-receipt-expanded/)
  assert.doesNotMatch(css, /receipt-expand 320ms ease-out both/)
})
