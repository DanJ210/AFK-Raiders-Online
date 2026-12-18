import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import test from 'node:test'
import {
  arePlayersCoPresent,
  callsign,
  deadlineCaption,
  diaryMark,
  diaryDisplayFor,
  displayLocation,
  formatElapsedSince,
  formatRelativeWait,
  hasForbiddenPlayerText,
  plainActivity,
  plainOpportunityStatus,
  preparationThought,
  projectAroundMe,
  projectCondition,
  projectPresence,
  shieldMitigationWord,
  weaponDamageWord,
} from '../src/ux3.ts'

const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
const pinned = readFileSync(new URL('../src/components/PinnedTopBar.vue', import.meta.url), 'utf8')
const nowStrip = readFileSync(new URL('../src/components/NowStrip.vue', import.meta.url), 'utf8')
const loadout = readFileSync(new URL('../src/components/RaidLoadoutCard.vue', import.meta.url), 'utf8')
const actions = readFileSync(new URL('../src/components/HandlerActionBoard.vue', import.meta.url), 'utf8')
const diary = readFileSync(new URL('../src/components/HandlerCommsPanel.vue', import.meta.url), 'utf8')
const result = readFileSync(new URL('../src/components/RaidResultCard.vue', import.meta.url), 'utf8')
const records = readFileSync(new URL('../src/components/RecordsTab.vue', import.meta.url), 'utf8')
const stats = readFileSync(new URL('../src/components/RaiderStatsPanel.vue', import.meta.url), 'utf8')
const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')
const gear = readFileSync(new URL('../src/components/GearTab.vue', import.meta.url), 'utf8')

test('Gear qualifies weapon, shield, supply, trader and preparation facts', () => {
  assert.equal(weaponDamageWord(6, 9), 'Hits hard')
  assert.equal(shieldMitigationWord(35), 'Deflects a solid complaint')
  assert.match(gear, /damageCopy\(activeDefinition\)/)
  assert.match(gear, /shieldMitigationWord/)
  assert.match(gear, /Taking into the next raid/)
  assert.match(gear, /stagedLimit/)
  assert.match(gear, /Temptrest · read only/)
  assert.match(gear, /What I was thinking/)
  assert.match(gear, /preparationLines/)
  assert.match(gear, /Charge refills when the Raider is admitted/)
  assert.doesNotMatch(gear, /damageMultiplier|mitigationPermille|instanceId\s*}}\s*$/m)
})

test('Gear preparation voice preserves committed facts with grammar-only changes', () => {
  assert.equal(preparationThought({
    kind: 'PreparationPurchase',
    text: 'Purchased one Field Dressing.',
  }), 'I bought one Field Dressing.')
  assert.equal(preparationThought({
    kind: 'PreparationSale',
    text: 'Sold 3 Home Stash items at the Pawn Desk for 42 coins. Balance: 120.',
  }), 'I sold 3 Home Stash items at the Pawn Desk for 42 coins.')
  assert.equal(preparationThought({
    kind: 'PreparationReady',
    text: 'Preparation is complete.',
  }), 'I finished preparing.')
  assert.equal(preparationThought({
    kind: 'PreparationPurchaseUnavailable',
    text: 'The Temptrest AR was gone. I left; the shelf was notified of my disappointment.',
  }), 'I found the Temptrest AR gone. I left; the shelf was notified of my disappointment.')
  assert.equal(preparationThought({
    kind: 'WeaponLiquidated',
    text: 'Temptrest AR (8/10 Condition) was liquidated from owned overflow at '
      + '25% of catalog value 340 for 85 coins. Owned stock: 4; balance: 500.',
  }), 'I liquidated excess Temptrest AR for 85 cr.')
  assert.equal(preparationThought({
    kind: 'PreparationPurchaseSubstitute',
    text: 'I asked for Field Dressing; I bought Bravado Battery. The receipt calls that a plan.',
  }), 'I asked for Field Dressing; I bought Bravado Battery. The receipt calls that a plan.')
  assert.equal(preparationThought({
    kind: 'FuturePreparationDecision',
    text: 'The committed desk receipt remains available.',
  }), 'The committed desk receipt remains available.')
  assert.doesNotMatch(preparationThought({
    kind: 'PreparationSale',
    text: 'Sold 1 Home Stash item at the Pawn Desk for 7 coins. Balance: 19.',
  }), /Balance/)
})

test('Gear Appraise stays owner-visible, read-only in the economy and request-safe', () => {
  assert.match(app, /\/api\/dev\/handler\/item\/appraise/)
  assert.match(app, /appraisalPending\.value/)
  assert.match(app, /requestSequence !== appraisalSequence/)
  assert.match(app, /appraisalContextKey/)
  assert.match(app, /originKey !== appraisalContextKey\(handlerProjection\.value\)/)
  assert.match(app, /appraisalOriginKey !== appraisalContextKey\(value\)/)
  assert.match(app, /body: JSON\.stringify\(\{ catalogId \}\)/)
  assert.match(gear, /emit\('appraiseItem', item\.catalogId\)/)
  assert.match(gear, /emit\('appraiseItem', group\.catalogId\)/)
  assert.match(gear, /The Raider buys on its own\. No purchase control is available here\./)
  assert.doesNotMatch(gear, /@click=.*(?:buy|sell|equip|repair|stage)/i)
  assert.doesNotMatch(gear, /appraisalResult\.(?:source|generatedAt|strategicClassification|catalogId)/)
})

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

test('Records and the matching Diary settlement expose committed depth without raw fields', () => {
  assert.match(app, /:latest-settlement="handlerProjection\?\.lastReturnSummary/)
  assert.match(diary, /settlementFor\(event\)/)
  assert.match(result, /settlement\.causeOfDefeat/)
  assert.match(result, /settlement\.lostHaulValue/)
  assert.match(result, /settlement\.pocketSalvagedItem/)
  assert.match(result, /payoff\.unitsRetainedInStash/)
  assert.match(result, /payoff\.unitsAutoSold/)
  assert.match(result, /payoff\.overflowCoinsEarned/)
  assert.match(result, /payoff\.stashValueAfter/)
  assert.match(result, /payoff\.coinsBalanceAfter/)
  assert.match(result, /manifest/)
  assert.match(result, /appraisal\.strategicClassification/)
  assert.doesNotMatch(result, /\{\{\s*(?:.*(?:instanceId|catalogId|source|generatedAt|settlementId))/m)
  assert.match(records, /<RaiderStatsPanel/)
  assert.match(stats, /Robots defeated/)
  assert.match(stats, /<summary>More<\/summary>/)
  assert.doesNotMatch(stats, /server session|They reset|stats\.scope|sinceLabel/)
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

test('extraction co-presence uses the server participant set, not the world roster', () => {
  const players = [
    {
      playerId: 'owner',
      displayName: 'Mira "Refund" Malone',
      location: 'Extraction Platform',
      activity: 'CallingExtraction',
    },
    {
      playerId: 'joined',
      displayName: 'Dev "Wet Socks" Kowalski',
      location: 'Extraction Platform',
      activity: 'WaitingForVehicle',
    },
    {
      playerId: 'same-location',
      displayName: 'Kip "Window Missed" Vale',
      location: 'Extraction Platform',
      activity: 'Surveying',
    },
    {
      playerId: 'other-location',
      displayName: 'Pim "Market" Hart',
      location: 'Market',
      activity: 'Searching',
    },
  ]
  const activeExtractionParticipantIds = ['owner', 'joined']

  assert.equal(arePlayersCoPresent(
    players[0],
    players[1],
    activeExtractionParticipantIds,
  ), true)
  assert.equal(arePlayersCoPresent(
    players[0],
    players[2],
    activeExtractionParticipantIds,
  ), false)
  assert.equal(arePlayersCoPresent(
    players[0],
    players[3],
    activeExtractionParticipantIds,
  ), false)
  assert.equal(arePlayersCoPresent(players[0], players[2]), false)

  assert.deepEqual(projectPresence({
    isHome: false,
    ownerPlayerId: 'owner',
    raidPlayers: players,
    activeExtractionParticipantIds,
  }), [{
    callsign: 'Wet Socks',
    detail: null,
  }])

  const around = projectAroundMe({
    ownerPlayerId: 'owner',
    players,
    activeExtractionParticipantIds,
    locations: [
      { name: 'Extraction Platform' },
      { name: 'Market' },
    ],
  })
  assert.deepEqual(around.compact.withMe, ['Wet Socks'])
  assert.equal(around.compact.together, 'With me: Wet Socks')
  assert.deepEqual(
    around.raiders.map(raider => raider.callsign).sort(),
    ['Market', 'Refund', 'Wet Socks', 'Window Missed'],
  )
  assert.match(app, /activeExtractionParticipantIds:/)
})

test('Around me lists the whole raid by callsign, owner first, without ids or raw states', () => {
  const players = [
    { playerId: 'nearby:1', displayName: 'Dev "Wet Socks" Kowalski', location: 'Service Depot', activity: 'Searching' },
    { playerId: 'me', displayName: 'Mira "Refund" Malone', location: 'Service Depot', activity: 'Searching' },
    { playerId: 'nearby:2', displayName: 'Mara "Passing Through" Bell', location: 'Service Depot', activity: 'Traveling' },
    { playerId: 'nearby:3', displayName: 'Ola "Gone" Ruiz', location: 'Market', activity: 'Extracted' },
    { playerId: 'nearby:4', displayName: 'Pim "Pod" Hart', location: 'Entry Tunnel', activity: 'Preparing' },
    { playerId: 'nearby:5', displayName: 'Kit "Market Crowd" Moss', location: 'Market', activity: 'FightingRobot' },
  ]
  const view = projectAroundMe({
    ownerPlayerId: 'me',
    players,
    locations: [{ name: 'Entry Tunnel' }, { name: 'Service Depot' }, { name: 'Market' }],
    opportunities: [
      { title: 'Picked Over Locker', location: 'Market', status: 'Resolved', participantIds: ['nearby:3'] },
      { title: 'Abandoned Parts Cage', location: 'Service Depot', status: 'Searching', participantIds: ['me', 'nearby:1', 'nearby:1'] },
      { title: 'Quiet Crate', location: 'Market', status: 'Unsearched', participantIds: [] },
    ],
    robot: {
      name: 'Anxietick', location: 'Market', status: 'Active', health: 20, maxHealth: 40,
      participantIds: ['nearby:5', 'unknown-id'], attackName: 'Leg Bureaucracy Barrage',
    },
    hazardWarnings: [{ location: 'Service Depot', resolvesAt: '2026-12-11T18:30:00Z' }],
    deadlineStage: { stage: 2, label: 'Warheads warming', barPercent: 70 },
  })

  assert.deepEqual(view.raiders.map(raider => raider.callsign),
    ['Refund', 'Wet Socks', 'Passing Through', 'Gone', 'Pod', 'Market Crowd'])
  assert.equal(view.raiders[0].isMe, true)
  assert.deepEqual(view.raiders.map(raider => raider.where),
    ['Service Depot', 'Service Depot', 'On the way', 'Out of the raid', 'In the pod', 'Market'])
  assert.equal(view.raiders[2].doing, null)
  assert.equal(view.raiders[5].doing, 'Fighting a robot')
  assert.deepEqual(view.places, [
    { location: 'Entry Tunnel', callsigns: [] },
    { location: 'Service Depot', callsigns: ['Wet Socks', 'Refund'] },
    { location: 'Market', callsigns: ['Market Crowd'] },
  ])
  assert.deepEqual(view.onTheWay, ['Passing Through'])

  assert.deepEqual(view.opportunities.map(opportunity => [opportunity.title, opportunity.status]), [
    ['Abandoned Parts Cage', 'Being searched'],
    ['Quiet Crate', 'Untouched'],
    ['Picked Over Locker', 'Picked clean'],
  ])
  assert.deepEqual(view.opportunities[0].participants, ['Refund', 'Wet Socks'])
  assert.equal(view.opportunities[1].participantsText, 'Nobody is on it')
  assert.equal(view.opportunities[2].participantsText, 'Took part: Gone')

  assert.equal(view.robot.state, 'Fighting')
  assert.equal(view.robot.attackName, 'Leg Bureaucracy Barrage')
  assert.equal(view.robot.conditionPercent, 50)
  assert.deepEqual(view.robot.participants, ['Market Crowd'])
  assert.deepEqual(view.hazards, ['Service Depot looks hazardous soon.'])
  assert.deepEqual(view.deadline, {
    stage: 2, label: 'Warheads warming', barPercent: 70, caption: deadlineCaption(2),
  })

  assert.deepEqual(view.compact.withMe, ['Wet Socks'])
  assert.equal(view.compact.together, 'With me: Wet Socks')
  assert.equal(view.compact.othersDeployed, 4)
  assert.equal(view.compact.hazard, 'My spot looks hazardous soon.')

  const text = JSON.stringify(view)
  assert.doesNotMatch(text, /nearby:\d|unknown-id|\bme\b"|resolvesAt|rawDamage|18:30/)
  assert.equal(hasForbiddenPlayerText(text.replaceAll('"', ' ')), false)
})

test('Around me never shows a Raider in transit at their origin or a stale robot', () => {
  const players = [
    { playerId: 'me', displayName: 'Mira "Refund" Malone', location: 'Entry Tunnel', activity: 'Traveling' },
    { playerId: 'other', displayName: 'Kip "Alone" Vale', location: 'Entry Tunnel', activity: 'Searching' },
  ]
  const view = projectAroundMe({
    ownerPlayerId: 'me',
    players,
    locations: [{ name: 'Entry Tunnel' }, { name: 'Market' }],
    robot: { name: 'Anxietick', location: 'Market', status: 'Dormant', health: 40, maxHealth: 40, participantIds: [] },
  })
  assert.deepEqual(view.places, [
    { location: 'Entry Tunnel', callsigns: ['Alone'] },
    { location: 'Market', callsigns: [] },
  ])
  assert.deepEqual(view.onTheWay, ['Refund'])
  assert.equal(view.compact.together, 'On the way')
  assert.equal(view.robot, null)
  assert.equal(view.hazards.length, 0)
  assert.equal(view.compact.hazard, null)
  assert.equal(view.deadline, null)

  for (const [status, state] of [['Defeated', 'Defeated'], ['Escaped', 'Escaped']]) {
    const finished = projectAroundMe({
      ownerPlayerId: 'me',
      players,
      locations: [],
      robot: {
        name: 'Anxietick', location: 'Market', status, health: 0, maxHealth: 40,
        participantIds: ['other'], attackName: 'Leg Bureaucracy Barrage',
      },
    })
    assert.equal(finished.robot.state, state)
    assert.equal(finished.robot.attackName, null)
    assert.deepEqual(finished.robot.participants, [])
  }

  const alone = projectAroundMe({
    ownerPlayerId: 'other',
    players: [players[1]],
    locations: [{ name: 'Entry Tunnel' }],
  })
  assert.equal(alone.compact.together, 'Alone here')
  assert.equal(alone.compact.othersDeployed, 0)
})

test('deadline stage copy is words only and uses the approved nuke name', () => {
  const stages = [
    [0, 'Sky clear'], [1, 'Siren testing'], [2, 'Warheads warming'], [3, 'Inbound'],
  ]
  for (const [stage, label] of stages) {
    const view = projectAroundMe({
      players: [],
      deadlineStage: { stage, label, barPercent: stage * 25 },
    })
    const copy = `${view.deadline.label} ${view.deadline.caption}`
    assert.equal(hasForbiddenPlayerText(copy), false, copy)
    assert.doesNotMatch(copy, /\d|DESIGNER PICK|\bnuke\b|\bARC\b|\blift\b|\bseconds?\b|\bminutes?\b/i, copy)
    assert.match(view.deadline.caption, /^The Courtesy Flash: A\.R\.C\./)
  }
  assert.equal(deadlineCaption(-4), deadlineCaption(0))
  assert.equal(deadlineCaption(99), deadlineCaption(3))
  assert.equal(projectAroundMe({
    players: [], deadlineStage: { stage: 1, label: 'Siren testing', barPercent: 133 },
  }).deadline.barPercent, 100)

  for (const activity of [
    'Preparing', 'Ready', 'Traveling', 'Surveying', 'Checking', 'Rummaging', 'Searching',
    'Scavenging', 'Salvaging', 'Recovering', 'Dismantling', 'FightingRobot', 'Packing',
    'WaitingForVehicle', 'WaitingToDepart', 'CallingExtraction', 'WaitingForExitDecision',
    'Extracting', 'Extracted', 'Downed', 'KnockedOut', 'SomethingNew',
  ]) {
    const words = plainActivity(activity)
    assert.equal(hasForbiddenPlayerText(words), false, words)
    assert.doesNotMatch(words, /[A-Z][a-z]+[A-Z]/, `${activity} leaks a raw state: ${words}`)
  }
  for (const status of ['Unsearched', 'Searching', 'Resolved']) {
    assert.doesNotMatch(plainOpportunityStatus(status), /Unsearched|Resolved/)
  }
})

test('Around me surfaces are wired to a live raid and never to Home or a countdown', () => {
  assert.match(app, /raid\.status === 'Completed'/)
  assert.match(app, /handlerProjection\.value\?\.isHome \?\? true/)
  assert.match(app, /:around="aroundMe"/)
  assert.match(nowStrip, /data-ui-surface="now-around-me"/)
  const card = readFileSync(new URL('../src/components/SharedWorldCard.vue', import.meta.url), 'utf8')
  assert.match(card, /data-ui-surface="raider-around-me"/)
  assert.match(card, /<span>Condition<\/span>/)
  assert.doesNotMatch(card, /resolvesAt|rawDamage|deadlineAt|formatRelativeWait|clientNow|\bHP\b/)
})

test('public shared displays already use callsigns without exposing full names', () => {
  assert.equal(callsign('Wet Socks'), 'Wet Socks')
  assert.equal(callsign('this name is far too long to be public'), 'Raider')
})

test('raid result omits unavailable optional fields and keeps Records navigation', () => {
  assert.match(result, /result\.creditsDelta !== null/)
  assert.match(result, /result\.wear\.length/)
  assert.match(result, /result\.funnyLine/)
  assert.match(result, /result\.highlights\.slice\(0, compact \? 2 : result\.highlights\.length\)/)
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
