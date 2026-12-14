import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import { conditionWord, formatPercent } from '../src/ux3.ts'

const gear = readFileSync(new URL('../src/components/GearTab.vue', import.meta.url), 'utf8')
const loadout = readFileSync(new URL('../src/components/RaidLoadoutCard.vue', import.meta.url), 'utf8')

test('condition words cover full, low, depleted, broken and no-shield states', () => {
  assert.equal(conditionWord(1000), 'Suspiciously sound')
  assert.equal(conditionWord(740), 'Mostly present')
  assert.equal(conditionWord(340), 'Audibly concerned')
  assert.equal(conditionWord(200), 'One bad afternoon away')
  assert.equal(conditionWord(0), 'Broken, still owned')
  assert.match(loadout, /No shield — every hit counts\./)
  assert.match(loadout, /! Shield down/)
  assert.match(loadout, /No supplies/)
  assert.match(loadout, /Broken, still owned/)
})

test('Gear and the in-raid card share the same committed permille projection', () => {
  assert.equal(formatPercent(620), 62)
  assert.match(gear, /loadout\.weaponConditionPermille/)
  assert.match(gear, /loadout\.shieldConditionPermille/)
  assert.match(loadout, /shieldConditionPermille/)
  assert.match(gear, /damageMin.*damageMax/s)
  assert.match(gear, /shieldMitigationWord/)
  const gearTemplate = gear.slice(gear.indexOf('<template>'))
  assert.doesNotMatch(gearTemplate, /damageMultiplier|\{\{\s*shield\.mitigationPercent/)
})

test('the loadout remembers collapse locally and animates committed deltas only', () => {
  assert.match(loadout, /afk-raiders:loadout-collapsed/)
  assert.match(loadout, /localStorage\.setItem/)
  assert.match(loadout, /setTimeout\([\s\S]*3000/)
  assert.match(loadout, /−\$\{amount\}/)
  assert.doesNotMatch(loadout, /setInterval|predict|random/)
})
