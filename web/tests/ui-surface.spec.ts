import { expect, test, type Locator, type Page, type Route } from '@playwright/test'
import { existsSync, mkdirSync, readFileSync, readdirSync, writeFileSync } from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

type FixtureProjection = Record<string, unknown> & {
  fullJournal: Record<string, unknown>[]
  lastReturnSummary: Record<string, unknown> | null
  raid: Record<string, unknown> | null
  hubResidents: Record<string, unknown>[]
  now: Record<string, unknown>
}

type ManifestEntry = {
  id: string
  tab: string
  state: string[]
  sectionTestId: string
  sourceField: string
  mobile: boolean
  desktop: boolean
  auditSurface: string
  classification: string
  ux2OmissionRule: string | null
}

type Manifest = {
  version: number
  entries: ManifestEntry[]
  lostSurfaces: string[]
}

const testsDirectory = path.dirname(fileURLToPath(import.meta.url))
const repositoryRoot = path.resolve(testsDirectory, '..', '..')
const fixture = JSON.parse(readFileSync(
  path.join(testsDirectory, 'fixtures', 'ui-surface-fixture.json'), 'utf8',
)) as {
  schemaVersion: number
  seed: number
  rulesVersion: string
  states: Record<string, FixtureProjection>
}
const manifest = JSON.parse(readFileSync(
  path.join(testsDirectory, 'ui-surface-manifest.json'), 'utf8',
)) as Manifest
// Capture evidence in ignored Playwright output for manual PR attachment.
const evidenceDirectory = path.join(repositoryRoot, 'web', 'test-results', 'ui-evidence')
const screenshotDirectory = path.join(evidenceDirectory, 'ui-fix-1')
const aroundScreenshotDirectory = path.join(evidenceDirectory, 'ui-fix-2')
const gearScreenshotDirectory = path.join(evidenceDirectory, 'ui-fix-3')
const settlementScreenshotDirectory = path.join(evidenceDirectory, 'ui-fix-4')
const uiFix5ScreenshotDirectory = path.join(evidenceDirectory, 'ui-fix-5')
const uxMotionScreenshotDirectory = path.join(evidenceDirectory, 'ux-motion')
const activityScreenshotDirectory = path.join(evidenceDirectory, 'activity-1b')
const koScreenshotDirectory = path.join(evidenceDirectory, 'activity-ko-1')
const lifeScreenshotDirectory = path.join(evidenceDirectory, 'life-1a')
const uiReferenceEvidenceDirectory = path.join(evidenceDirectory, 'ui-reference')
mkdirSync(screenshotDirectory, { recursive: true })
mkdirSync(aroundScreenshotDirectory, { recursive: true })
mkdirSync(gearScreenshotDirectory, { recursive: true })
mkdirSync(settlementScreenshotDirectory, { recursive: true })
mkdirSync(uiFix5ScreenshotDirectory, { recursive: true })
mkdirSync(uxMotionScreenshotDirectory, { recursive: true })
mkdirSync(activityScreenshotDirectory, { recursive: true })
mkdirSync(koScreenshotDirectory, { recursive: true })
mkdirSync(lifeScreenshotDirectory, { recursive: true })
mkdirSync(uiReferenceEvidenceDirectory, { recursive: true })

const tabLabels = {
  handler: 'Handler',
  diary: 'Diary',
  raider: 'Raider',
  gear: 'Gear',
  records: 'Records',
} as const

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type Loose = Record<string, any>

const deadlineStages = [
  { stage: 0, label: 'Sky clear', barPercent: 10 },
  { stage: 1, label: 'Siren testing', barPercent: 60 },
  { stage: 2, label: 'Warheads warming', barPercent: 75 },
  { stage: 3, label: 'Inbound', barPercent: 90 },
]

const raidVariants = [
  'raid-solo',
  'raid-shared',
  'raid-robot',
  'raid-stage-1',
  'raid-stage-2',
  'raid-stage-3',
] as const

function applyRaidVariant(projection: FixtureProjection, state: string) {
  const raid = projection.raid as Loose
  const [owner, friend] = raid.players as Loose[]
  const receipt = projection.fullJournal
    .find(entry => entry.kind === 'RobotDefeated') as Loose | undefined
  const world = ['Entry Tunnel', 'Market', 'Salvage Yard', 'Service Depot', 'Extraction Platform']
  raid.locations = world.map(name => ({ name, neighbors: [] }))
  const dormantRobot = {
    ...raid.robot, status: 'Dormant', health: 45, roundsResolved: 0, participantIds: [],
  }

  raid.lifeEnabled = true
  projection.now.raidCurrentAction = {
    map: 'The surface route',
    zone: 'Market Annex',
    location: owner.location,
    action: state === 'raid-robot' ? 'Fighting Roomba Prime' : 'Searching the local opening',
    participants: state === 'raid-solo' ? '1 Raider present' : '2 Raiders present',
    courtesyFlashStage: 'Siren testing',
  }

  if (state === 'raid-solo') {
    raid.players = [owner]
    raid.opportunities = [{ ...raid.opportunities[0], participantIds: [owner.playerId] }]
    raid.robot = dormantRobot
    if (receipt?.combatReceipt)
      receipt.combatReceipt.otherParticipants = []
    projection.now.sentence = 'I am checking the parts cage on my own.'
  } else if (state === 'raid-shared') {
    raid.players = [owner, friend]
    raid.robot = dormantRobot
    if (receipt?.combatReceipt)
      receipt.combatReceipt.otherParticipants = [
        { displayName: 'Wet Socks', contribution: 'took most of the hits' },
      ]
  } else if (state === 'raid-robot') {
    const crowd = {
      ...friend,
      playerId: 'fixture-long-callsign',
      displayName: 'Ola "Existential Coupon Hoard" Ruiz',
      activity: 'FightingRobot',
    }
    raid.players = [
      { ...owner, activity: 'FightingRobot' },
      { ...friend, activity: 'FightingRobot' },
      crowd,
    ]
    raid.opportunities = [{
      ...raid.opportunities[0],
      title: 'Unreasonably Abandoned Parts Cage Annex',
      participantIds: [],
    }]
    raid.robot = {
      ...raid.robot,
      status: 'Active',
      health: 24,
      roundsResolved: 1,
      participantIds: [owner.playerId, friend.playerId, crowd.playerId],
      attackName: 'Leg Bureaucracy Barrage',
    }
    raid.hazardWarnings = [
      { location: 'Market', resolvesAt: '2026-12-11T18:30:00Z', rawDamage: 9 },
    ]
    projection.now.sentence = 'I am trading blows with Anxietick while Wet Socks keeps it busy.'
    projection.now.encounter = {
      robotName: 'Anxietick',
      robotConditionPermille: 533,
      raiderConditionPermille: 675,
      shieldChargePermille: 440,
    }
    if (receipt?.combatReceipt)
      receipt.combatReceipt.otherParticipants = [
        { displayName: 'Wet Socks', contribution: 'took most of the hits' },
        { displayName: 'Existential Coupon Hoard', contribution: 'helped' },
      ]
  } else {
    const stage = deadlineStages[Number(state.slice('raid-stage-'.length))]
    raid.deadlineStage = stage
    raid.players = [owner, friend]
    raid.robot = dormantRobot
    if (stage.stage >= 2) {
      raid.hazardWarnings = [
        { location: 'Service Depot', resolvesAt: '2026-12-11T18:30:00Z', rawDamage: 7 },
      ]
    }
  }
}

function projectionFor(state: string): FixtureProjection {
  const base = state.startsWith('raid')
    ? fixture.states.raid
    : fixture.states.home
  const projection = structuredClone(base)

  if (state.startsWith('raid-')) {
    applyRaidVariant(projection, state)
  } else if (state === 'raid') {
    projection.lastReturnSummary = structuredClone(fixture.states.home.lastReturnSummary)
    const raid = projection.raid as Loose
    const owner = (raid.players as Loose[])[0]
    raid.lifeEnabled = true
    projection.now.raidCurrentAction = {
      map: 'The surface route',
      zone: 'Market Annex',
      location: owner.location,
      action: 'Searching the local opening',
      participants: '2 Raiders present',
      courtesyFlashStage: 'Siren testing',
    }
  } else if (state === 'home-ko') {
    const summary = projection.lastReturnSummary!
    const pocketItem = (summary.items as Loose[])[0]
    Object.assign(summary, {
      outcome: 'KnockedOut',
      securedLootCount: 1,
      totalValue: 60,
      items: [pocketItem],
      debriefSummary: 'Leg Bureaucracy Barrage Knocked the Raider out. The Hidden Pocket saved one item.',
      causeOfDefeat: 'Leg Bureaucracy Barrage',
      lostHaulValue: 185,
      pocketSalvagedItem: pocketItem,
      payoff: {
        settlementId: 'fixture-settlement-ko',
        grossSecuredCount: 1,
        grossSecuredValue: 60,
        securedItems: [pocketItem],
        unitsRetainedInStash: 1,
        unitsAutoSold: 0,
        autoSoldItems: [],
        overflowCoinsEarned: 0,
        netStashValueChange: 60,
        stashUnitsAfter: 82,
        stashValueAfter: 8490,
        coinsBalanceAfter: 530,
      },
      aarDebrief: {
        bullets: [
          'The robot attack ended the raid.',
          'The Hidden Pocket retained one committed item.',
        ],
        source: 'fixture-authored',
        generatedAt: '2026-12-11T18:21:00Z',
      },
      topItemAppraisal: null,
      terminalCondition: 0,
      maxCondition: 40,
      highlights: [
        'TERMINAL DEFEAT: Leg Bureaucracy Barrage',
        'Secret Hidden Pocket salvaged: Oddly Intact Router (Val: 60)',
      ],
    })
    Object.assign(summary.raidResult as Record<string, unknown>, {
      outcome: 'KnockedOut',
      creditsDelta: 0,
      securedCount: 1,
      highlights: [
        'Leg Bureaucracy Barrage',
        'Secret Hidden Pocket salvaged: Oddly Intact Router',
      ],
    })
    projection.coins = 530
    projection.stashCount = 82
    projection.stashValue = 8490
    projection.raid!.myHealth = 0
    projection.fullJournal[0]!.kind = 'KnockedOutReturn'
    projection.fullJournal[0]!.raidResult = summary.raidResult
  } else if (state === 'home-legacy-ko') {
    Object.assign(projection.lastReturnSummary!, {
      outcome: 'KnockedOut',
    })
    delete projection.lastReturnSummary!.terminalCondition
    delete projection.lastReturnSummary!.maxCondition
  } else if (state === 'home-full-condition') {
    Object.assign(projection.lastReturnSummary!, {
      terminalCondition: 40,
      maxCondition: 40,
    })
    projection.raid!.myHealth = 40
  } else if (state.startsWith('home-medical-wing')) {
    const disabled = state === 'home-medical-wing-disabled'
    projection.dutyEnabled = false
    projection.isHome = true
    projection.canReadyUp = false
    projection.signalCurrent = disabled ? 2 : 3
    projection.signalMax = 9
    projection.now = {
      phase: 'Medical Wing',
      sentence: 'I am too weak to leave the Medical Wing.',
      progressPermille: disabled ? 650 : 350,
      progressKind: 'time',
      endsAt: '2026-12-11T19:24:00Z',
      startedAt: '2026-12-11T18:24:00Z',
      encounter: null,
      activity: {
        header: 'Medical Wing',
        stageCaption: disabled
          ? 'Waiting for Discharge or timeout'
          : 'Waiting under quiet observation',
        contextLabel: 'Desperanza Medical Wing',
        progressPermille: disabled ? 650 : 350,
        stageIndex: disabled ? 3 : 2,
        stageCount: 3,
        startedAt: '2026-12-11T18:24:00Z',
        endsAt: '2026-12-11T19:24:00Z',
      },
    }
    projection.actionAvailability = [
      {
        action: 'ReadyUp',
        available: false,
        reasonCode: 'medical_wing',
        reasonText: 'Unavailable while the Raider is in the Medical Wing.',
        cost: 2,
      },
      {
        action: 'Discharge',
        available: !disabled,
        reasonCode: disabled ? 'insufficient_signal' : 'available',
        reasonText: disabled
          ? 'Not enough Signal - next point in 60 minutes.'
          : 'Available now.',
        cost: 3,
      },
    ]
  } else if (state === 'home-empty') {
    projection.hubResidents = projection.hubResidents.filter(
      resident => resident.slot === projection.slot,
    )
    projection.now.sentence = 'I am finishing the Coupon Barons errand before the next gate.'
  } else if (state === 'diary-empty') {
    projection.fullJournal = []
  } else if (state === 'records-empty') {
    projection.lastReturnSummary = null
    projection.fullJournal = []
  } else if (state.startsWith('home-activity-')) {
    const variant = state.slice('home-activity-'.length)
    const progressPermille = variant === 'short' ? 0
      : variant === 'mid' ? 500 : 950
    const stageIndex = variant === 'short' ? 1
      : variant === 'mid' ? 2 : 4
    const stageCaption = variant === 'short'
      ? 'Taking a number from the wrong wall'
      : variant === 'mid'
        ? 'Reading a coupon’s useful fine print'
        : 'Watching the scanner reconsider the Backpack'
    const long = variant === 'long'
    const threadId = 'fixture-activity-run'
    projection.currentThread = {
      threadId,
      kind: 'Hub:activity',
      title: long ? 'Patching up at the Hub Medbay' : 'Haggling at Coupon Barons',
      location: long ? 'Hub Medbay' : 'Coupon Barons',
      status: 'Active',
      startedAt: '2026-12-11T18:21:00Z',
      endsAt: '2026-12-11T18:31:00Z',
      totalSeconds: 600,
      summary: long
        ? 'I compare the kit with my Backpack. The Backpack remains devoted to carrying the wrong shape.'
        : 'I read a coupon that saves Credits by requiring three different explanations.',
      logs: [],
    }
    projection.now = {
      phase: 'Hub',
      sentence: long
        ? 'I wait while the Medbay discharge stamp considers the chair, the folder and my patience separately.'
        : 'I read a coupon that saves Credits by requiring three different explanations.',
      progressPermille,
      progressKind: 'time',
      endsAt: '2026-12-11T18:31:00Z',
      startedAt: '2026-12-11T18:21:00Z',
      encounter: null,
      activity: {
        header: long ? 'Patching up at the Hub Medbay' : 'Haggling at Coupon Barons',
        stageCaption,
        contextLabel: long ? 'Hub Medbay' : 'Coupon Barons',
        progressPermille,
        stageIndex,
        stageCount: 4,
        startedAt: '2026-12-11T18:21:00Z',
        endsAt: '2026-12-11T18:31:00Z',
      },
    }
    projection.fullJournal = [
      {
        sequence: 4,
        sourceEventId: `fixture:${threadId}:started`,
        raidId: null,
        at: '2026-12-11T18:21:00Z',
        kind: 'ActivityStarted',
        channel: 'Hub',
        text: projection.now.sentence,
        threadId,
        display: { category: 'routine', emphasis: 'normal' },
      },
      ...projection.fullJournal,
    ]
  }

  if (projection.raid?.lifeEnabled) {
    for (const entry of (projection.activityEvents ?? []) as Loose[])
      if (entry.raidId) entry.lifeStream = true
  }
  return projection
}

async function fulfillJson(route: Route, body: unknown, status = 200) {
  await route.fulfill({
    status,
    contentType: 'application/json',
    body: JSON.stringify(body),
  })
}

async function mockFixture(
  page: Page,
  state: string,
  options: { healthyLiveTransport?: boolean } = {},
) {
  let projection = [
    'entry',
    'gate',
    'error',
  ].includes(state) ? null : projectionFor(state)
  let delayedAppraisalStarted = false
  let releaseDelayedAppraisal = () => {}
  let finishDelayedAppraisalResponse = () => {}
  let delayedAppraisalGate: Promise<void> | null = null
  let delayedAppraisalResponse: Promise<void> | null = null

  if (state === 'home-appraise-delayed') {
    delayedAppraisalGate = new Promise<void>(resolve => {
      releaseDelayedAppraisal = resolve
    })
    delayedAppraisalResponse = new Promise<void>(resolve => {
      finishDelayedAppraisalResponse = resolve
    })
  }

  if (options.healthyLiveTransport) {
    await page.routeWebSocket('**/hubs/raid**', socket => {
      socket.onMessage(message => {
        if (String(message).includes('"protocol":"json"'))
          socket.send(`{}\u001e`)
      })
    })
  }

  await page.route('**/*', async route => {
    const request = route.request()
    const url = new URL(request.url())

    if (url.pathname === '/health') {
      if (state === 'error') {
        await fulfillJson(route, { error: 'fixture outage' }, 503)
      } else {
        await fulfillJson(route, {
          rulesVersion: fixture.rulesVersion,
          environment: 'Development',
          statePersistence: 'Fixture',
          liveRaiderCap: 200,
          gameplayEndpointsEnabled: true,
          gameplayMode: 'Everyone',
        })
      }
      return
    }
    if (url.pathname === '/api/auth/providers') {
      await fulfillJson(route, {
        microsoft: true,
        google: true,
        development: true,
      })
      return
    }
    if (url.pathname === '/api/auth/session') {
      if (state === 'entry' || state === 'error') {
        await fulfillJson(route, { state: 'anonymous' })
      } else if (state === 'gate') {
        await fulfillJson(route, { state: 'age-required' })
      } else {
        await fulfillJson(route, {
          state: 'authenticated',
          accountId: 'fixture-account',
          gameplayMode: 'Everyone',
          gameplayAccessEnabled: true,
          projection,
        })
      }
      return
    }
    if (url.pathname === '/api/auth/csrf') {
      await fulfillJson(route, { token: 'fixture-csrf' })
      return
    }
    if (url.pathname === '/api/dev/status') {
      await fulfillJson(route, {
        rulesVersion: fixture.rulesVersion,
        ai: { generator: 'fixture', available: false, mode: 'Fixture' },
      })
      return
    }
    if (url.pathname === '/api/gameplay/status') {
      await fulfillJson(route, {
        rulesVersion: fixture.rulesVersion,
        ai: { generator: 'fixture', available: false, mode: 'Fixture' },
      })
      return
    }
    if (url.pathname === '/api/dev/handler/comms') {
      if (state === 'sync-error') {
        await fulfillJson(route, { error: 'fixture diary sync failure' }, 500)
      } else {
        const lastSequence = Number(
          (projection?.journalCursor as { lastSequence?: number } | undefined)?.lastSequence ?? 0,
        )
        await fulfillJson(route, {
          entries: projection?.fullJournal.filter(entry =>
            Number(entry.sequence) > Number(url.searchParams.get('sinceSequence') ?? 0)) ?? [],
          totalCount: projection?.fullJournal.length ?? 0,
          nextSequence: lastSequence,
          hasMore: false,
          cursor: projection?.journalCursor ?? null,
          ...(url.searchParams.has('sinceSequence') ? {} : {
            snapshotReset: 'initial_snapshot',
            snapshot: projection,
          }),
        })
      }
      return
    }
    if (url.pathname === '/api/dev/handler/support/action') {
      const payload = JSON.parse(request.postData() ?? '{}') as {
        commandId?: string
        actionType?: string
      }
      await fulfillJson(route, {
        commandId: payload.commandId ?? 'fixture-command',
        actionType: payload.actionType ?? 'Spend',
        success: true,
        message: 'Fixture action applied.',
        remainingSignal: 5,
        outcome: 'applied',
      })
      return
    }
    if (url.pathname === '/api/dev/handler/item/appraise') {
      if (state === 'home-appraise-delayed') {
        delayedAppraisalStarted = true
        await delayedAppraisalGate
      }
      const payload = JSON.parse(request.postData() ?? '{}') as { catalogId?: string }
      const item = [
        {
          catalogId: 'oddly-intact-router',
          itemName: 'Oddly Intact Router',
          appraisal: 'Useful networking scrap. The green light suggests confidence.',
          strategicClassification: 'Keep for the next complicated exchange',
          source: 'fixture-authored',
          generatedAt: '2026-12-11T18:24:00Z',
        },
        {
          catalogId: 'half-full-battery',
          itemName: 'Half-Full Battery',
          appraisal: 'A respectable reserve with a very opinionated empty half.',
          strategicClassification: 'Reliable reserve',
          source: 'fixture-authored',
          generatedAt: '2026-12-11T18:24:00Z',
        },
      ].find(candidate => candidate.catalogId === payload.catalogId)
      await fulfillJson(route, item ?? {
        catalogId: payload.catalogId ?? 'unknown',
        itemName: 'Field Dressing',
        appraisal: 'A practical item. The Stash has no competing theory.',
        strategicClassification: 'Practical',
        source: 'fixture-authored',
        generatedAt: '2026-12-11T18:24:00Z',
      })
      finishDelayedAppraisalResponse()
      return
    }
    if (url.pathname === '/api/dev/handler') {
      await fulfillJson(route, state === 'home-appraise-delayed' && delayedAppraisalStarted
        ? projectionFor('raid')
        : projection)
      return
    }
    if (url.pathname.startsWith('/hubs/raid')) {
      if (options.healthyLiveTransport && url.pathname.endsWith('/negotiate')) {
        await fulfillJson(route, {
          negotiateVersion: 1,
          connectionId: 'fixture-connection',
          connectionToken: 'fixture-connection-token',
          availableTransports: [{
            transport: 'WebSockets',
            transferFormats: ['Text'],
          }],
        })
        return
      }
      await route.fulfill({
        status: 503,
        contentType: 'text/plain',
        body: 'Live transport intentionally unavailable in the fixture.',
      })
      return
    }

    await route.continue()
  })

  return {
    updateProjection(
      nextState: string,
      mutate?: (next: FixtureProjection) => void,
    ) {
      projection = projectionFor(nextState)
      mutate?.(projection)
    },
    releaseDelayedAppraisal,
    waitForDelayedAppraisalResponse: () => delayedAppraisalResponse ?? Promise.resolve(),
  }
}

async function openFixture(page: Page, state: string) {
  const fixtureControls = await mockFixture(page, state)
  await page.goto(`/?ui-state=${encodeURIComponent(state)}`)
  if (['entry', 'gate', 'error'].includes(state)) {
    await expect(page.locator('[data-ui-surface="auth-signin"]')).toBeVisible()
    return fixtureControls
  }
  await expect(page.locator('[data-ui-surface="shell-raider-name"]')).toBeVisible()
  await page.getByRole('button', { name: 'About Now progress' }).click()
  await expect(page.locator('[data-ui-surface="now-help"]')).toBeVisible()
  return fixtureControls
}

async function selectTab(page: Page, tab: keyof typeof tabLabels) {
  await page.getByRole('navigation', { name: 'Handler console sections' })
    .getByRole('button', { name: new RegExp(tabLabels[tab]) }).click()
  await expect(page.locator('.mobile-tab-panel.is-mobile-active'))
    .toHaveAttribute('data-mobile-tab', tab)
  await expect(page.locator('.mobile-tab-panel.is-mobile-active')).toBeVisible()
}

async function assertNoOverflow(page: Page) {
  const dimensions = await page.evaluate(() => ({
    clientWidth: document.documentElement.clientWidth,
    scrollWidth: document.documentElement.scrollWidth,
    activePanels: document.querySelectorAll('.mobile-tab-panel.is-mobile-active').length,
  }))
  expect(dimensions.scrollWidth).toBeLessThanOrEqual(dimensions.clientWidth + 1)
  expect(dimensions.activePanels).toBe(1)
}

async function assertSurface(locator: Locator) {
  expect(await locator.count(), 'manifest section is mounted').toBeGreaterThan(0)
  const visible = locator.first()
  await expect(visible).toBeVisible()
  const box = await visible.boundingBox()
  expect(box, 'manifest section has a positive rendered height').not.toBeNull()
  expect(box!.height).toBeGreaterThan(0)
  expect((await visible.innerText()).trim().length).toBeGreaterThan(0)
}

async function assertAccountControls(page: Page) {
  const account = page.locator('.account-menu')
  await expect(account).toHaveCount(1)
  const summary = account.locator('summary')
  await summary.click()
  await expect(account).toHaveAttribute('open', '')
  for (const label of [
    'Pause future admissions',
    'Sign out',
    'Sign out all sessions',
    'Delete account',
  ]) {
    await expect(account.getByRole('button', { name: label, exact: true }))
      .toBeVisible()
  }
  await summary.click()
  await expect(account).not.toHaveAttribute('open', '')
  for (const label of [
    'Pause future admissions',
    'Sign out',
    'Sign out all sessions',
    'Delete account',
  ]) {
    await expect(account.getByRole('button', { name: label, exact: true }))
      .not.toBeVisible()
  }
}

async function assertGearValues(page: Page, state: 'home' | 'raid') {
  await selectTab(page, 'gear')
  const equipped = page.locator('[data-ui-surface="gear-equipped"]')
  await expect(equipped).toBeVisible()
  await expect(equipped).toContainText('Vernerider')
  await expect(equipped).toContainText(state === 'raid' ? '80%' : '8 / 10')
  await expect(equipped).toContainText('Second Opinion Shield')
  await expect(equipped).toContainText(state === 'raid' ? '44%' : '61%')
  const supplies = page.locator('[data-ui-surface="gear-supplies"]')
  await expect(supplies).toContainText('Field Dressing')
  await expect(supplies).toContainText(state === 'raid' ? '2 / 4 limit' : '2 / 4 limit')

  if (state === 'raid') {
    const backpack = page.locator('[data-ui-surface="gear-backpack"]')
    await expect(backpack).toBeVisible()
    await expect(backpack).toContainText('2 items')
    await expect(backpack).toContainText('Oddly Intact Router')
    await expect(backpack).toContainText('Surplus Coupler')
  } else {
    const stash = page.locator('[data-ui-surface="gear-stash"]')
    await expect(stash).toBeVisible()
    await expect(stash).toContainText('4 / 120 items')
    await expect(stash).toContainText('Oddly Intact Router')
  }

}

function isGlobalSurface(entry: ManifestEntry) {
  return ['shell', 'account', 'shared'].includes(entry.tab)
    || /^(?:pinned|now|shell|raid-loadout)-/u.test(entry.sectionTestId)
}

async function assertManifestTab(
  page: Page,
  state: 'home' | 'raid',
  tab: keyof typeof tabLabels,
  width: number,
) {
  const applicable = manifest.entries.filter(entry =>
    entry.state.includes(state)
    && (width <= 640 ? entry.mobile : entry.desktop)
    && (entry.tab === tab || isGlobalSurface(entry)))

  if (tab === 'handler') {
    const action = page.locator('.handler-action-card')
      .filter({ hasText: 'Spend' })
      .locator('.action-submit')
    await action.click()
    await expect(page.locator('[data-ui-surface="handler-action-receipt"]')).toBeVisible()
  } else if (tab === 'diary'
      && !(await page.locator('[data-ui-surface="diary-category-legend"]').isVisible())) {
    await page.getByRole('button', { name: 'What do the marks mean?' }).click()
  }

  for (const entry of applicable) {
    const root = isGlobalSurface(entry)
      ? page
      : page.locator('.mobile-tab-panel.is-mobile-active')
    await assertSurface(
      root.locator(`[data-ui-surface="${entry.sectionTestId}"]`).first(),
    )
  }
}

function collectVueFiles(directory: string): string[] {
  return readdirSync(directory, { withFileTypes: true }).flatMap(entry => {
    const fullPath = path.join(directory, entry.name)
    return entry.isDirectory() ? collectVueFiles(fullPath) : [fullPath]
  }).filter(file => file.endsWith('.vue'))
}

test('LIFE-1A current action is readable at mobile and desktop widths', async ({ page }) => {
  for (const width of [390, 1280]) {
    await page.setViewportSize({ width, height: width === 390 ? 844 : 900 })
    await openFixture(page, 'raid-shared')
    const current = page.locator('[data-ui-surface="raid-current-action"]')
    await expect(current).toContainText(
      'RAID · The surface route › Market Annex › Service Depot › Searching the local opening › 2 Raiders present',
    )
    await expect(current).toContainText('The Courtesy Flash · Siren testing')
    await expect(current.getByRole('list', { name: 'Raider life loop' }))
      .toBeVisible()
    await assertNoOverflow(page)
    await current.screenshot({
      path: path.join(lifeScreenshotDirectory, `current-action-${width}.png`),
    })
  }
})

test('LIFE-1A life loop follows the accepted extraction phase', async ({ page }) => {
  const controls = await openFixture(page, 'raid-shared')
  controls.updateProjection('raid-shared', projection => {
    projection.now.phase = 'Extracting'
    projection.now.raidCurrentAction!.action = 'Waiting for the extraction vehicle'
  })
  await page.reload()

  const stepper = page.getByRole('list', { name: 'Raider life loop' })
  await expect(stepper.locator('[aria-current="step"]')).toHaveText('Extracting')
  await expect(stepper.getByText('Raid', { exact: true }))
    .toHaveClass(/complete/)
})

test('LIFE-1A retains raid entries in Activities and Events', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  const controls = await openFixture(page, 'raid-solo')
  await selectTab(page, 'diary')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  await expect(page.locator('[data-ui-surface="activities-events"]'))
    .toContainText('Searching')
  await assertNoOverflow(page)

  controls.updateProjection('home', projection => {
    projection.activityEvents = [{
      sequence: 900,
      sourceEventId: 'raid:completed:search:900',
      raidId: 'fixture-completed-raid',
      at: '2026-12-11T18:22:00Z',
      kind: 'Search',
      channel: 'Activity',
      text: 'Searching the committed Market opportunity.',
      location: 'Market',
      lifeStream: true,
      display: { category: 'raid', emphasis: 'normal' },
    }, ...(projection.activityEvents ?? [])]
  })
  await page.reload()
  await selectTab(page, 'diary')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  await expect(page.locator('[data-ui-surface="activities-events"]'))
    .toContainText('Searching')
})

test('LIFE-1A keeps unmaterialized hazard facts player-visible', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  const controls = await openFixture(page, 'raid-solo')
  const hazard = {
    sequence: 901,
    sourceEventId: 'raid:life:hazard:901',
    raidId: 'fixture-raid',
    at: '2026-12-11T18:22:00Z',
    kind: 'HazardWarning',
    channel: 'Diary',
    text: 'Apology Weather forecasts trouble.\nRaider: I prefer hypothetical forecasts.',
    factsText: 'Apology Weather forecasts trouble.',
    location: 'Market',
    lifeStream: true,
    display: { category: 'danger', emphasis: 'normal' },
    eventPresentation: {
      eventClass: 'Activity',
      scope: 'Owner',
      diarySummaryAllowed: true,
    },
  }

  controls.updateProjection('raid-solo', projection => {
    projection.activityEvents = [hazard, ...projection.activityEvents]
  })
  await page.reload()
  await selectTab(page, 'diary')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  await expect(page.locator('[data-ui-surface="activities-events"]'))
    .toContainText('Apology Weather forecasts trouble.')

  controls.updateProjection('raid-solo', projection => {
    projection.activityEvents = [hazard, ...projection.activityEvents]
    projection.fullJournal = [hazard, ...projection.fullJournal]
  })
  await page.reload()
  await selectTab(page, 'diary')
  await expect(page.locator('[data-ui-surface="diary-feed"]'))
    .toContainText('I am warned about trouble at Market.')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  await expect(page.locator('[data-ui-surface="activities-events"]'))
    .toContainText('Apology Weather forecasts trouble.')
})

test('LIFE-1A retains LIFE outcomes and robot facts in Activities and Events', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 })
  const controls = await openFixture(page, 'raid-solo')
  controls.updateProjection('raid-solo', projection => {
    const identity = {
      sequence: 902,
      sourceEventId: 'private:902:SearchCompleted:1',
      raidId: null,
      at: '2026-12-11T18:22:00Z',
      kind: 'SearchCompleted',
      channel: 'Diary',
      text: 'At Market, I found Bent Scrap Metal.',
      location: 'Market',
      lifeStream: true,
      choiceOrOutcomeToken: 'search_here',
      display: { category: 'loot', emphasis: 'normal' },
      eventPresentation: {
        eventClass: 'Outcome',
        scope: 'Owner',
        diarySummaryAllowed: true,
      },
    }
    projection.fullJournal = [identity, ...projection.fullJournal]
    projection.activityEvents = [{
      ...identity,
      sequence: 903,
      sourceEventId: 'raid:fixture:903',
      raidId: 'fixture-raid',
    }, {
      ...identity,
      sequence: 904,
      sourceEventId: 'raid:fixture:904',
      kind: 'RobotRound',
      choiceOrOutcomeToken: null,
      display: { category: 'danger', emphasis: 'normal' },
      text: 'The machine deals 8 raw damage.',
      eventPresentation: {
        eventClass: 'Activity',
        scope: 'Owner',
        diarySummaryAllowed: true,
      },
    }, ...projection.activityEvents]
  })
  await page.reload()
  await selectTab(page, 'diary')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  const events = page.locator('[data-ui-surface="activities-events"]')
  await expect(events).toContainText('At Market, I found Bent Scrap Metal.')
  await expect(events).toContainText('The machine deals 8 raw damage.')
})

test('manifest is reviewed, versioned and complete without LOST surfaces', () => {
  expect(manifest.version).toBe(7)
  expect(fixture.schemaVersion).toBe(1)
  expect(fixture.seed).toBe(101)
  expect(manifest.entries).toHaveLength(97)
  expect(manifest.lostSurfaces).toEqual([])
  expect(new Set(manifest.entries.map(entry => entry.id)).size).toBe(manifest.entries.length)
  expect(manifest.entries.map(entry => entry.id)).toEqual([
    ...Array.from({ length: 62 }, (_, index) => `A3-${String(index + 1).padStart(2, '0')}`),
    'D-1',
    'D-2',
    ...Array.from({ length: 8 }, (_, index) => `F2-${String(index + 1).padStart(2, '0')}`),
    ...Array.from({ length: 6 }, (_, index) => `F3-${String(index + 1).padStart(2, '0')}`),
    ...Array.from({ length: 8 }, (_, index) => `F4-${String(index + 1).padStart(2, '0')}`),
    ...Array.from({ length: 6 }, (_, index) => `F5-${String(index + 1).padStart(2, '0')}`),
    ...Array.from({ length: 3 }, (_, index) => `ACTIVITY-1b-${String(index + 1).padStart(2, '0')}`),
    ...Array.from({ length: 2 }, (_, index) => `LIFE-1A-${String(index + 1).padStart(2, '0')}`),
  ])
  for (const entry of manifest.entries) {
    expect(entry.sectionTestId).toBeTruthy()
    expect(entry.sourceField).toBeTruthy()
    expect(entry.mobile).toBe(true)
    expect(entry.desktop).toBe(true)
    expect(entry.state.length).toBeGreaterThan(0)
    expect(entry.auditSurface).not.toMatch(/\bL-(?:[1-9]|1[01])\b/u)
  }

  const manifestedSections = new Set(manifest.entries.map(entry => entry.sectionTestId))
  const renderedSections = new Set<string>()
  for (const file of collectVueFiles(path.join(repositoryRoot, 'web', 'src'))) {
    const source = readFileSync(file, 'utf8')
    for (const match of source.matchAll(/data-ui-surface="([a-z0-9-]+)"/gu)) {
      renderedSections.add(match[1])
    }
  }
  expect([...renderedSections].sort()).toEqual([...manifestedSections].sort())
})

test('populated Home covers D-1, D-2, every tab and mobile B-1', async ({
  page,
}, testInfo) => {
  test.slow()
  const width = page.viewportSize()!.width
  await openFixture(page, 'home')
  await assertAccountControls(page)

  const condition = page.locator('[data-ui-surface="pinned-condition"]')
  await expect(condition).toHaveAttribute('data-condition-mode', 'last-raid')
  await expect(condition).toContainText('Last raid: 31/40')
  await expect(condition).not.toContainText('40/40')
  await expect(condition.locator('.microbar')).toHaveCount(0)
  await expect(condition).toHaveCSS('animation-name', 'none')

  for (const tab of Object.keys(tabLabels) as (keyof typeof tabLabels)[]) {
    await selectTab(page, tab)
    await assertNoOverflow(page)
    await assertManifestTab(page, 'home', tab, width)
    if (tab === 'gear') await assertGearValues(page, 'home')
    if (width === 390 && ['diary', 'raider', 'gear', 'records'].includes(tab)) {
      await page.screenshot({
        path: path.join(
          uiReferenceEvidenceDirectory,
          `${tab === 'raider' ? 'home' : tab}-390.png`,
        ),
        fullPage: true,
      })
    }

    if (tab === 'records' && width === 390) {
      const panel = page.locator('.mobile-tab-panel.is-mobile-active')
      await expect(panel).toContainText('Extracted')
      await expect(panel).toContainText('17')
      await expect(panel).toContainText('595 cr')
    }
    if (tab === 'raider') {
      const presence = page.locator('[data-ui-surface="raider-presence"]')
      await expect(presence).toContainText('In the hub')
      await expect(presence).toContainText('Wet Socks')
      await expect(presence).toContainText('Resting by the Last Call Canteen')
      await expect(presence).not.toContainText('Ghost From Last Raid')
      await expect(page.locator('[data-ui-surface="now-current"]')).toContainText('Wet Socks')
      if (width === 390) {
        await page.screenshot({
          path: path.join(screenshotDirectory, 'home-hub-roster-populated-390.png'),
          fullPage: true,
        })
      }
    }
  }

  await selectTab(page, 'diary')
  const highlights = page.locator(
    '.mobile-tab-panel.is-mobile-active .raid-result-card .raid-result-highlights > li',
  )
  await expect(highlights).toHaveCount(2)
  if (width === 390) {
    const layout = await highlights.evaluateAll(elements => elements.map(element => {
      const style = getComputedStyle(element)
      return {
        display: style.display,
        gridTemplateColumns: style.gridTemplateColumns,
        width: element.getBoundingClientRect().width,
      }
    }))
    for (const item of layout) {
      expect(item.display).toBe('list-item')
      expect(item.gridTemplateColumns).toBe('none')
      expect(item.width).toBeGreaterThan(200)
    }
    await page.screenshot({
      path: path.join(screenshotDirectory, 'home-after-extraction-390.png'),
      fullPage: true,
    })
    const settlement = page.locator(
      '.mobile-tab-panel.is-mobile-active .raid-result-card[data-result-context="diary"]',
    )
    await settlement.scrollIntoViewIfNeeded()
    await settlement.screenshot({
      path: path.join(screenshotDirectory, 'diary-settlement-390.png'),
    })
  }
})

test('Medical Wing shows enabled and disabled Discharge states', async ({
  page,
}, testInfo) => {
  test.slow()
  const width = page.viewportSize()!.width

  await openFixture(page, 'home-medical-wing-enabled')
  await selectTab(page, 'handler')
  await expect(page.locator('[data-ui-surface="now-current"]')).toContainText(
    'Medical Wing')
  const enabledButton = page.getByRole('button', { name: 'Discharge' }).last()
  await expect(enabledButton).toBeEnabled()
  await expect(page.locator('[data-ui-surface="handler-action-card"]')
    .filter({ hasText: 'Discharge' })).toBeVisible()
  const enabledPath = path.join(
    koScreenshotDirectory,
    `medical-wing-discharge-enabled-${width}.png`,
  )
  await page.screenshot({ path: enabledPath, fullPage: true })
  await testInfo.attach(`medical-wing-discharge-enabled-${width}`, {
    path: enabledPath,
    contentType: 'image/png',
  })

  await openFixture(page, 'home-medical-wing-disabled')
  await selectTab(page, 'handler')
  await expect(page.locator('[data-ui-surface="now-current"]')).toContainText(
    'Medical Wing')
  const disabledButton = page.getByRole('button', { name: 'Unavailable' }).last()
  await expect(disabledButton).toBeDisabled()
  await expect(page.getByText(/Not enough Signal/)).toBeVisible()
  const disabledPath = path.join(
    koScreenshotDirectory,
    `medical-wing-discharge-disabled-${width}.png`,
  )
  await page.screenshot({ path: disabledPath, fullPage: true })
  await testInfo.attach(`medical-wing-discharge-disabled-${width}`, {
    path: disabledPath,
    contentType: 'image/png',
  })
})

test('staged Hub activity owns Now and changes only on server revision', async ({
  page,
}, testInfo) => {
  test.slow()
  const width = page.viewportSize()!.width
  const controls = await openFixture(page, 'home-activity-short')
  const activity = page.locator('[data-ui-surface="now-activity"]')
  const progress = page.locator(
    '[data-ui-surface="now-progress"] [role="progressbar"]',
  )

  await expect(activity).toContainText('Haggling at Coupon Barons')
  await expect(activity).toContainText('Taking a number from the wrong wall')
  await expect(progress).toHaveAttribute('aria-valuenow', '0')
  await expect(activity).not.toContainText('fixture-activity')
  await page.waitForTimeout(1100)
  await expect(progress).toHaveAttribute('aria-valuenow', '0')

  await selectTab(page, 'diary')
  const diaryRows = page.locator(
    '.mobile-tab-panel.is-mobile-active [data-ui-surface="diary-entry"]',
  )
  const initialDiaryRows = await diaryRows.count()
  expect(initialDiaryRows).toBeLessThanOrEqual(3)

  controls.updateProjection('home-activity-mid')
  await page.waitForTimeout(3300)
  await expect(progress).toHaveAttribute('aria-valuenow', '50')
  await expect(activity).toContainText('Reading a coupon’s useful fine print')
  await expect(diaryRows).toHaveCount(initialDiaryRows)
  await expect(activity).toContainText('Stage 2 of 4')

  controls.updateProjection('home-activity-long')
  await page.waitForTimeout(3300)
  await expect(progress).toHaveAttribute('aria-valuenow', '95')
  await expect(activity).toContainText('Patching up at the Hub Medbay')
  await expect(activity).toContainText('Watching the scanner reconsider the Backpack')
  await expect(activity).toContainText('Stage 4 of 4')
  await expect(activity).not.toContainText('fixture-activity')
  await assertNoOverflow(page)

  await page.emulateMedia({ reducedMotion: 'reduce' })
  controls.updateProjection('home-activity-long')
  await page.waitForTimeout(3300)
  await expect(progress).toHaveAttribute('aria-valuenow', '95')
  await expect(activity).toContainText('Watching the scanner reconsider the Backpack')

  await page.getByRole('button', { name: 'About Now progress' }).click()
  await expect(page.locator('[data-ui-surface="now-help"]')).toBeHidden()
  await page.getByRole('button', { name: 'About Now progress' }).click()
  await expect(page.locator('[data-ui-surface="now-help"]')).toBeVisible()

  await page.screenshot({
    path: path.join(
      activityScreenshotDirectory,
      `hub-activity-${width}.png`,
    ),
    fullPage: true,
  })
  await testInfo.attach(`hub-activity-${width}`, {
    path: path.join(activityScreenshotDirectory, `hub-activity-${width}.png`),
    contentType: 'image/png',
  })
})

test('populated raid preserves live Condition and actual co-present callsigns', async ({
  page,
}) => {
  test.slow()
  const width = page.viewportSize()!.width
  await openFixture(page, 'raid')
  await assertAccountControls(page)

  const condition = page.locator('[data-ui-surface="pinned-condition"]')
  await expect(condition).toHaveAttribute('data-condition-mode', 'live')
  await expect(condition).toContainText('27/40')
  await expect(condition.locator('.microbar')).toHaveCount(1)

  for (const tab of Object.keys(tabLabels) as (keyof typeof tabLabels)[]) {
    await selectTab(page, tab)
    await assertNoOverflow(page)
    await assertManifestTab(page, 'raid', tab, width)
    if (tab === 'gear') await assertGearValues(page, 'raid')
    if (tab === 'raider' && width === 390) {
      await page.screenshot({
        path: path.join(uiReferenceEvidenceDirectory, 'raid-390.png'),
        fullPage: true,
      })
    }
  }

  await selectTab(page, 'raider')
  const presence = page.locator('[data-ui-surface="raider-presence"]')
  await expect(presence).toContainText('Wet Socks')
  await expect(presence).not.toContainText('Passing Through')
  await expect(presence).not.toContainText('Resting by')
  await expect(presence.locator('.presence-list span')).toHaveCount(0)
  const around = page.locator('[data-ui-surface="raider-around-me"]')
  await expect(around).toContainText('Passing Through')
  await expect(around).toContainText('On the way')
  const places = around.locator('[data-ui-surface="around-places"]')
  await expect(places.locator('.around-list li').filter({ hasText: 'Passing Through' }))
    .toHaveCount(0)
  await expect(places.locator('.around-note')).toContainText('Passing Through')
  await expect(around.locator('[data-ui-surface="around-robot"]')).toContainText('Defeated')
  await expect(around.locator('[data-ui-surface="around-deadline"]')).toContainText('Sky clear')
  assertWordsOnly(await aroundText(page))

  await selectTab(page, 'diary')
  await page.getByRole('button', { name: 'Activities & Events' }).click()
  const events = page.locator('.activities-events-panel')
  await expect(events).toContainText('Nervous Lunge')
  await expect(events).toContainText('Shared robot Condition')
  await expect(events).not.toContainText('No committed activity is available yet')
})

function assertWordsOnly(text: string) {
  expect(text).not.toMatch(
    /\bHP\b|DESIGNER PICK|\bnuke\b|fixture-|nearby:|\bseconds?\b|\bminutes?\b|\d:\d\d|\bdamage\b|\bodds\b/iu,
  )
}

async function aroundText(page: Page) {
  const parts = await Promise.all([
    page.locator('[data-ui-surface="raider-around-me"]').innerText(),
    page.locator('[data-ui-surface="now-around-me"]').innerText(),
  ])
  return parts.join('\n')
}

test('Around me shows solo, shared, robot and deadline-stage raids in words only', async ({
  page,
}) => {
  test.slow()
  const width = page.viewportSize()!.width

  for (const state of raidVariants) {
    await page.unrouteAll()
    await openFixture(page, state)
    await selectTab(page, 'raider')
    await assertNoOverflow(page)
    await assertManifestTab(page, 'raid', 'raider', width)

    const card = page.locator('[data-ui-surface="raider-around-me"]')
    const compact = page.locator('[data-ui-surface="now-around-me"]')
    const roster = page.locator('[data-ui-surface="around-roster"]')
    const places = page.locator('[data-ui-surface="around-places"]')
    const finds = page.locator('[data-ui-surface="around-opportunities"]')
    const robot = page.locator('[data-ui-surface="around-robot"]')
    const hazards = page.locator('[data-ui-surface="around-hazards"]')
    const deadline = page.locator('[data-ui-surface="around-deadline"]')
    assertWordsOnly(await aroundText(page))
    await expect(card).not.toContainText('Ghost From Last Raid')

    if (state === 'raid-solo') {
      await expect(roster.locator('li')).toHaveCount(1)
      await expect(roster).toContainText('Refund')
      await expect(roster).toContainText('(my Raider)')
      await expect(places).toContainText('Service Depot')
      await expect(places).toContainText('Empty')
      await expect(finds).toContainText('Abandoned Parts Cage')
      await expect(finds).toContainText('Being searched')
      await expect(robot).toContainText('No robot in sight.')
      await expect(compact).toContainText('Alone here')
      await expect(compact).toContainText('No other Raiders deployed')
    } else if (state === 'raid-shared') {
      await expect(roster.locator('li')).toHaveCount(2)
      await expect(roster.locator('li').first()).toContainText('Refund')
      await expect(roster).toContainText('Wet Socks')
      await expect(places).toContainText('Refund, Wet Socks')
      await expect(finds).toContainText('Searching together: Refund, Wet Socks')
      await expect(compact).toContainText('With me: Wet Socks')
      await expect(compact).toContainText('1 other Raider deployed')
    } else if (state === 'raid-robot') {
      await expect(robot).toContainText('Anxietick')
      await expect(robot).toContainText('Fighting at Service Depot')
      await expect(robot).toContainText('Latest attack: Leg Bureaucracy Barrage')
      await expect(robot).toContainText('Existential Coupon Hoard')
      const bar = robot.getByRole('progressbar', { name: 'Anxietick Condition' })
      await expect(bar).toHaveAttribute('aria-valuenow', '53')
      await expect(robot).toContainText('Condition')
      await expect(hazards).toContainText('Market looks hazardous soon.')
      await expect(hazards).not.toContainText('9')
      await expect(compact).toContainText('Market looks hazardous soon.')
      await expect(page.locator('[data-ui-surface="now-current"]'))
        .toContainText('Anxietick')
    } else {
      const index = Number(state.slice('raid-stage-'.length))
      const stage = deadlineStages[index]
      await expect(deadline).toHaveAttribute('data-stage', String(index))
      await expect(deadline).toContainText(stage.label)
      await expect(compact).toContainText(stage.label)
      await expect(deadline.getByRole('progressbar'))
        .toHaveAttribute('aria-valuenow', String(stage.barPercent))
      await expect(compact.getByRole('progressbar'))
        .toHaveAttribute('aria-valuenow', String(stage.barPercent))
      if (index >= 2) {
        await expect(hazards).toContainText('Service Depot looks hazardous soon.')
        await expect(compact).toContainText('My spot looks hazardous soon.')
      } else {
        await expect(hazards).toContainText('No hazard warnings.')
      }
    }

    await page.screenshot({
      path: path.join(aroundScreenshotDirectory, `${state}-raider-${width}.png`),
      fullPage: true,
    })
    await page.locator('[data-ui-surface="now-current"]').screenshot({
      path: path.join(aroundScreenshotDirectory, `${state}-now-${width}.png`),
    })
  }
})

test('Around me leaves Home alone and keeps Hub presence as the only roster', async ({
  page,
}) => {
  const width = page.viewportSize()!.width
  await openFixture(page, 'home')
  await selectTab(page, 'raider')
  await expect(page.locator('[data-ui-surface="raider-around-me"]')).toHaveCount(0)
  await expect(page.locator('[data-ui-surface="now-around-me"]')).toHaveCount(0)
  await expect(page.locator('[data-ui-surface="raider-presence"]')).toContainText('In the hub')
  await expect(page.locator('body')).not.toContainText('Ghost From Last Raid')
  await expect(page.locator('body')).not.toContainText('Sky clear')
  await page.screenshot({
    path: path.join(aroundScreenshotDirectory, `home-after-raid-raider-${width}.png`),
    fullPage: true,
  })
})

test('Home variants keep KO, full Condition and quiet Hub truthful', async ({
  page,
}) => {
  const width = page.viewportSize()!.width

  await openFixture(page, 'home-ko')
  const knockout = page.locator('[data-ui-surface="pinned-condition"]')
  await expect(knockout).toContainText('Last raid: Knocked out')
  await expect(knockout).not.toContainText('40/40')
  if (width === 390) {
    await page.screenshot({
      path: path.join(screenshotDirectory, 'home-after-ko-390.png'),
      fullPage: true,
    })
  }

  await page.unrouteAll()
  await openFixture(page, 'home-legacy-ko')
  await expect(page.locator('[data-ui-surface="pinned-condition"]')).toHaveCount(0)

  await page.unrouteAll()
  await openFixture(page, 'home-full-condition')
  const full = page.locator('[data-ui-surface="pinned-condition"]')
  await expect(full).toContainText('Last raid: Extracted')
  await expect(full).not.toContainText('40/40')

  await page.unrouteAll()
  await openFixture(page, 'home-empty')
  await selectTab(page, 'raider')
  await expect(page.locator('[data-ui-surface="raider-presence"]'))
    .toContainText('The hub is quiet. Suspiciously quiet.')
  await expect(page.locator('[data-ui-surface="raider-presence"]'))
    .not.toContainText('Wet Socks')
  if (width === 390) {
    await page.screenshot({
      path: path.join(screenshotDirectory, 'home-hub-roster-empty-390.png'),
      fullPage: true,
    })
  }
})

test('Gear restores home, raid, trader and Appraise detail without economy controls', async ({
  page,
}) => {
  const width = page.viewportSize()!.width

  await openFixture(page, 'home')
  await selectTab(page, 'gear')
  await assertNoOverflow(page)

  const gear = page.locator('.mobile-tab-panel.is-mobile-active .gear-screen')
  await expect(gear.locator('[data-ui-surface="gear-weapon-detail"]')).toContainText('Common')
  await expect(gear.locator('[data-ui-surface="gear-weapon-detail"]')).toContainText('Hits hard')
  await expect(gear.locator('[data-ui-surface="gear-weapon-detail"]')).toContainText('8 / 10')
  await expect(gear.locator('[data-ui-surface="gear-shield-detail"]')).toContainText('Medium shield')
  await expect(gear.locator('[data-ui-surface="gear-shield-detail"]')).toContainText('Deflects a solid complaint')
  await expect(gear.locator('[data-ui-surface="gear-shield-detail"]')).toContainText('Charge refills')
  await expect(gear.locator('[data-ui-surface="gear-supplies"]')).toContainText('2 / 4 limit')
  await expect(gear.locator('[data-ui-surface="gear-preparation"]')).toContainText(
    'I bought one Field Dressing.',
  )
  const preparation = gear.locator('[data-ui-surface="gear-preparation"]')
  await expect(preparation).toContainText('I liquidated excess Vernerider P7 for 75 cr.')
  await expect(preparation).toContainText('I found the Temptrest AR gone.')
  await expect(preparation).toContainText('I finished preparing.')
  await expect(preparation).not.toContainText('catalog value')
  await expect(preparation).not.toContainText('Owned stock')
  await expect(gear.locator('[data-ui-surface="gear-trader"]')).toContainText('Cycle 7')
  await expect(gear.locator('[data-ui-surface="gear-trader"]')).toContainText('Out of stock')
  await expect(gear.getByRole('button', { name: /buy|sell|equip|repair|stage/i })).toHaveCount(0)

  await gear.screenshot({
    path: path.join(gearScreenshotDirectory, `gear-home-${width}.png`),
  })
  const trader = gear.locator('[data-ui-surface="gear-trader"]')
  await trader.screenshot({
    path: path.join(gearScreenshotDirectory, `trader-${width}.png`),
  })

  await gear.locator('[data-ui-surface="gear-stash"]').getByRole('button', { name: 'Appraise' }).first().click()
  const appraisal = gear.locator('[data-ui-surface="gear-appraise-result"]')
  await expect(appraisal).toContainText('Oddly Intact Router')
  await expect(appraisal).toContainText('Useful networking scrap')
  for (const forbidden of [
    'fixture-authored', 'generatedAt', 'strategicClassification', 'catalogId', 'fixture-item',
  ]) {
    await expect(appraisal).not.toContainText(forbidden)
  }
  await appraisal.screenshot({
    path: path.join(gearScreenshotDirectory, `appraise-result-${width}.png`),
  })

  await page.unrouteAll()
  await openFixture(page, 'raid')
  await selectTab(page, 'gear')
  await assertNoOverflow(page)
  const raidGear = page.locator('.mobile-tab-panel.is-mobile-active .gear-screen')
  await expect(raidGear.locator('[data-ui-surface="gear-shield-detail"]')).toContainText('Charge 44%')
  await expect(raidGear.locator('[data-ui-surface="gear-shield-detail"]')).toContainText('61%')
  await expect(raidGear.locator('[data-ui-surface="gear-trader"]')).toHaveCount(0)
  await raidGear.locator('[data-ui-surface="gear-backpack"]')
    .getByRole('button', { name: 'Appraise' }).first().click()
  await expect(raidGear.locator('[data-ui-surface="gear-appraise-result"]')).toBeVisible()
  await raidGear.screenshot({
    path: path.join(gearScreenshotDirectory, `gear-raid-${width}.png`),
  })
})

test('Appraise ignores a stale result after the Gear view changes worlds', async ({
  page,
}) => {
  test.slow()
  const fixtureControls = await openFixture(page, 'home-appraise-delayed')
  await selectTab(page, 'gear')
  const homeGear = page.locator('.mobile-tab-panel.is-mobile-active .gear-screen')
  await homeGear.locator('[data-ui-surface="gear-stash"]')
    .getByRole('button', { name: 'Appraise' }).first().click()

  await expect(page.locator('[data-ui-surface="gear-backpack"]'))
    .toBeVisible({ timeout: 5_000 })
  fixtureControls.releaseDelayedAppraisal()
  await fixtureControls.waitForDelayedAppraisalResponse()
  await expect(page.locator('[data-ui-surface="gear-backpack"]')
    .getByRole('button', { name: 'Appraise' }).first()).toBeEnabled({ timeout: 5_000 })

  await expect(page.locator('[data-ui-surface="gear-appraise-result"]')).toHaveCount(0)
  await assertNoOverflow(page)
})

test('Records and latest Diary settlement restore extraction and KO depth', async ({
  page,
}) => {
  const width = page.viewportSize()!.width

  for (const state of ['home', 'home-ko'] as const) {
    await page.unrouteAll()
    await openFixture(page, state)
    await selectTab(page, 'records')
    await assertNoOverflow(page)

    const result = page.locator(
      '.mobile-tab-panel.is-mobile-active .raid-result-card[data-result-context="records"]',
    )
    await expect(result).toContainText(state === 'home-ko' ? 'Knocked out' : 'Extracted')
    await expect(result).toContainText('Secured value')
    await expect(result).toContainText('Stash afterwards')
    await expect(result).toContainText('Credits afterwards')
    await expect(result).toContainText('Secured items')
    await expect(result).toContainText('Oddly Intact Router')

    if (state === 'home-ko') {
      await expect(result).toContainText('Leg Bureaucracy Barrage')
      await expect(result).toContainText('Lost Backpack value')
      await expect(result).toContainText('185 cr')
      await expect(result).toContainText('Hidden Pocket saved')
    } else {
      await expect(result).toContainText('Top-item appraisal')
      await expect(result).toContainText('Half-Full Battery')
      await expect(result).toContainText('Auto-sold')
      await expect(result).toContainText('+35 cr')
      await expect(result.locator('[data-ui-surface="settlement-payoff"] .settlement-facts > span', {
        hasText: 'Credits afterwards',
      })).toContainText('740 cr')
      await expect(result.locator('.credits-delta')).toHaveText('+35 cr')
    }

    const hiddenInternals = await result.innerText()
    for (const forbidden of [
      'fixture-settlement', 'fixture-item', 'fixture-authored', 'fixture-completed-raid',
      'generatedAt', 'catalogId', 'raidId',
    ]) {
      expect(hiddenInternals).not.toContain(forbidden)
    }

    await expect(page.locator('[data-ui-surface="records-career-tiers"]')).toContainText('Low')
    await expect(page.locator('[data-ui-surface="records-career-tiers"]')).toContainText('Robots defeated')
    const more = page.locator('[data-ui-surface="records-career-more"]')
    await expect(more).not.toHaveAttribute('open', '')
    await more.locator('summary').click()
    await expect(more.locator('.stats-table')).toBeVisible()

    await result.scrollIntoViewIfNeeded()
    await result.screenshot({
      path: path.join(
        settlementScreenshotDirectory,
        `${state === 'home-ko' ? 'ko' : 'extraction'}-settlement-${width}.png`,
      ),
    })

    await selectTab(page, 'diary')
    const inline = page.locator(
      '.mobile-tab-panel.is-mobile-active .raid-result-card[data-result-context="diary"]',
    )
    await expect(inline).toContainText('Settlement details')
    await inline.locator('.settlement-details > summary').click()
    await expect(inline).toContainText('Credits afterwards')
    await assertNoOverflow(page)
  }
})

test('Diary filters persist per device and expose every exclusive bucket', async ({
  page,
}) => {
  const width = page.viewportSize()!.width
  await openFixture(page, 'raid-shared')
  await selectTab(page, 'diary')
  const expectedCounts = {
    all: 7,
    raids: 1,
    fights: 2,
    loot: 2,
    hub: 1,
    handler: 1,
  } as const

  for (const filter of ['all', 'raids', 'fights', 'loot', 'hub', 'handler'] as const) {
    const button = page.locator(`[data-ui-surface="diary-filter-${filter}"]`)
    await button.click()
    await expect(button).toHaveAttribute('aria-pressed', 'true')
    await expect(page.locator('.diary-entry')).toHaveCount(expectedCounts[filter])
    await page.locator('[data-ui-surface="diary-feed"]').screenshot({
      path: path.join(uiFix5ScreenshotDirectory, `filter-${filter}-${width}.png`),
    })
    await assertNoOverflow(page)
  }

  await page.reload()
  await expect(page.locator('[data-ui-surface="shell-raider-name"]')).toBeVisible()
  await selectTab(page, 'diary')
  await expect(page.locator('[data-ui-surface="diary-filter-handler"]'))
    .toHaveAttribute('aria-pressed', 'true')
  await expect(page.locator('.diary-entry')).toHaveCount(1)
})

test('Fight receipts stay inline, factual and owner-safe', async ({
  page,
}) => {
  const width = page.viewportSize()!.width
  for (const state of ['raid-solo', 'raid-shared'] as const) {
    await page.unrouteAll()
    await openFixture(page, state)
    await selectTab(page, 'diary')
    await page.locator('[data-ui-surface="diary-filter-all"]').click()
    const receiptToggle = page.locator('[data-ui-surface="combat-receipt-toggle"]')
      .filter({ hasText: 'Fight receipt' })
      .first()
    await receiptToggle.locator('summary').click()
    const receipt = receiptToggle.locator('.combat-receipt-card')
    await receipt.scrollIntoViewIfNeeded()
    await expect(receipt).toBeVisible()
    await expect(receipt).toContainText('Anxietick')
    await expect(receipt).toContainText('Nervous Lunge')
    await expect(receipt).toContainText('Robot Condition')
    await expect(receipt).toContainText('My Condition')
    await expect(receipt).toContainText('My shield')
    await expect(receipt).toContainText('2 items dropped')
    const text = await receipt.innerText()
    expect(text).not.toMatch(/raw damage|odds|factors?|playerId|itemInstanceId|raidId/iu)
    if (state === 'raid-solo') {
      await expect(receipt.locator('[data-ui-surface="combat-receipt-shared"]')).toHaveCount(0)
    } else {
      await expect(receipt.locator('[data-ui-surface="combat-receipt-shared"]'))
        .toContainText('Wet Socks took most of the hits.')
    }
    await expect(receipt.locator('h4')).toBeInViewport()
    await expect(receipt.locator('.combat-receipt-loot')).toBeInViewport()
    if (state === 'raid-shared')
      await expect(receipt.locator('[data-ui-surface="combat-receipt-shared"]')).toBeInViewport()
    const tabNav = page.locator('.mobile-tab-nav')
    const tabNavDisplay = await tabNav.evaluate(element =>
      (element as HTMLElement).style.display)
    await tabNav.evaluate(element => {
      (element as HTMLElement).style.display = 'none'
    })
    await receipt.screenshot({
      path: path.join(
        uiFix5ScreenshotDirectory,
        `${state === 'raid-solo' ? 'solo' : 'shared'}-fight-receipt-${width}.png`,
      ),
    })
    await tabNav.evaluate((element, display) => {
      (element as HTMLElement).style.display = display
    }, tabNavDisplay)
    await assertNoOverflow(page)
  }

  const expired = page.locator('[data-ui-surface="combat-receipt-unavailable"]')
  await expect(expired).toHaveCount(1)
  await expect(expired).not.toHaveAttribute('open')
  await expect(expired.locator('summary')).toHaveCount(0)
  await expect(expired).toContainText(
    'Receipt filed with A.R.C. Records. A.R.C. Records is not hiring.',
  )
})

test('Raider tab summarizes the current raid and the last raid at Home', async ({
  page,
}) => {
  const width = page.viewportSize()!.width
  await openFixture(page, 'raid-shared')
  await selectTab(page, 'raider')
  const current = page.locator('[data-ui-surface="raider-raid-so-far"]')
  await expect(current).toContainText('This raid so far')
  await expect(current).toContainText('Entry Tunnel')
  await expect(current).toContainText('Fights: 1')
  await expect(current).toContainText('Run-ins with other Raiders: 1')
  await expect(current).toContainText('Loot: 2')
  await expect(current).toContainText('Current stage: Search')
  await current.screenshot({
    path: path.join(uiFix5ScreenshotDirectory, `raid-summary-${width}.png`),
  })

  await page.unrouteAll()
  await openFixture(page, 'home')
  await selectTab(page, 'raider')
  const last = page.locator('[data-ui-surface="raider-last-raid"]')
  await expect(last).toContainText('Last raid')
  await expect(last).toContainText('Extraction Platform')
  await expect(last).not.toContainText('Run-ins with other Raiders')
  await expect(last).toContainText('Outcome: Extracted')
  await last.screenshot({
    path: path.join(uiFix5ScreenshotDirectory, `last-raid-summary-${width}.png`),
  })
  await assertNoOverflow(page)
})

test('conditional and omitted-state manifest surfaces remain guarded', async ({
  page,
}) => {
  const width = page.viewportSize()!.width
  const variants = ['entry', 'gate', 'error', 'sync-error', 'diary-empty', 'records-empty']

  for (const variant of variants) {
    await page.unrouteAll()
    await openFixture(page, variant)
    if (variant === 'entry') {
      await assertSurface(page.locator('[data-ui-surface="auth-signin"]'))
      await expect(page.getByRole('button', { name: 'Continue with Microsoft' })).toBeVisible()
      await expect(page.getByRole('button', { name: 'Continue with Google' })).toBeVisible()
    } else if (variant === 'gate') {
      await assertSurface(page.locator('[data-ui-surface="auth-state"]'))
      await expect(page.getByRole('heading', { name: 'Age confirmation' })).toBeVisible()
    } else if (variant === 'error') {
      await assertSurface(page.locator('[data-ui-surface="app-error"]'))
    } else if (variant === 'sync-error') {
      await selectTab(page, 'diary')
      await assertSurface(page.locator('[data-ui-surface="diary-sync"]'))
      await expect(page.locator('[data-ui-surface="diary-sync"]'))
        .toContainText('Diary could not sync')
    } else if (variant === 'diary-empty') {
      await selectTab(page, 'diary')
      await assertSurface(page.locator('[data-ui-surface="diary-empty"]'))
    } else {
      await selectTab(page, 'records')
      await assertSurface(page.locator('[data-ui-surface="records-no-result"]'))
    }
    const overflow = await page.evaluate(() =>
      document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1,
    )
    expect(overflow, `${variant} at ${width}px has no horizontal overflow`).toBe(true)
  }
})

test.describe('UX-MOTION committed replay', () => {
  test('items 1-6 animate only between accepted states at 390px', async ({
    page,
  }, testInfo) => {
    test.slow()
    const width = page.viewportSize()!.width
    test.skip(width !== 390, 'Motion review capture is recorded at 390px.')
    const consoleErrors: string[] = []
    page.on('console', message => {
      if (message.type() === 'error') consoleErrors.push(message.text())
    })
    page.on('pageerror', error => consoleErrors.push(error.message))
    await page.addInitScript(() => {
      const target = window as unknown as { __longTasks?: number[] }
      target.__longTasks = []
      new PerformanceObserver(list => {
        target.__longTasks?.push(...list.getEntries().map(entry => entry.duration))
      }).observe({ entryTypes: ['longtask'] })
    })

    const controls = await mockFixture(
      page,
      'raid',
      { healthyLiveTransport: true },
    )
    controls.updateProjection('raid', projection => {
      const raid = projection.raid as Loose
      raid.revision = 100
      raid.myHealth = 39
      raid.myInventory = []
      projection.now.phase = 'Deploying'
      projection.now.progressPermille = 40
      projection.now.sentence = 'I am riding the Tube Routes toward the field.'
      Object.assign(projection.loadout as Loose, {
        chargePermille: 900,
        shieldConditionPermille: 900,
        weaponConditionPermille: 900,
      })
    })
    await page.goto('/?ui-state=ux-motion')
    await expect(page.locator('[data-ui-surface="shell-raider-name"]')).toBeVisible()
    await selectTab(page, 'raider')
    await expect(page.locator('.condition-motion-bar.is-condition-drop')).toHaveCount(0)
    await expect(page.locator('.robot-attack-name.is-attack-flash')).toHaveCount(0)

    controls.updateProjection('raid-robot', projection => {
      const raid = projection.raid as Loose
      raid.revision = 101
      raid.myHealth = 27
      projection.now.phase = 'Searching · Service Depot'
      projection.now.progressPermille = 420
      const items = [
        {
          instanceId: 'ux-motion-router',
          catalogId: 'oddly-intact-router',
          name: 'Motion Router',
          value: 180,
          flavor: 'It retained the green light through the review build.',
        },
      ]
      raid.myInventory = items
      Object.assign(projection.loadout as Loose, {
        chargePermille: 510,
        shieldConditionPermille: 640,
        weaponConditionPermille: 690,
      })
    })

    const conditionDrop = page.locator('.condition-motion-bar.is-condition-drop')
    await expect(conditionDrop).toBeVisible({ timeout: 6_000 })
    await expect(page.locator('.condition-ghost')).toBeVisible()
    await expect(page.locator('[data-testid="raid-loadout"] .is-shield-hit')).toHaveCount(2)
    await expect(page.locator('[data-testid="raid-loadout"] .is-weapon-wear')).toHaveCount(1)
    await expect(page.locator('[data-ui-surface="pinned-backpack"] .is-backpack-pop'))
      .toBeVisible()
    await expect(page.locator('[data-ui-surface="pinned-backpack"] .is-backpack-glow'))
      .toBeVisible()
    await expect(page.locator('.robot-attack-name.is-attack-flash')).toBeVisible()
    await expect(page.locator('[data-ui-surface="around-robot"] [role="progressbar"]'))
      .toHaveAttribute('aria-valuenow', '53')
    await expect(page.locator('.now-rail-track [role="presentation"]')).toHaveCount(0)
    await page.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'items-1-4-390.png'),
      fullPage: true,
    })

    controls.updateProjection('raid-stage-3', projection => {
      (projection.raid as Loose).revision = 102
    })
    await expect(page.locator('[data-ui-surface="around-deadline"]'))
      .toHaveAttribute('data-stage', '3', { timeout: 6_000 })
    await expect(page.locator('[data-ui-surface="around-deadline"] .around-deadline-bar i'))
      .toHaveCSS('background-color', 'rgb(255, 93, 93)')
    await page.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'courtesy-flash-inbound-390.png'),
      fullPage: true,
    })

    controls.updateProjection('raid', projection => {
      const raid = projection.raid as Loose
      raid.revision = 103
      raid.myHealth = 27
      raid.myInventory = [{
        instanceId: 'ux-motion-router',
        catalogId: 'oddly-intact-router',
        name: 'Motion Router',
        value: 180,
        flavor: 'It retained the green light through the review build.',
      }]
      projection.now.phase = 'Extracting'
      projection.now.progressPermille = 250
      projection.now.sentence = 'I am heading for the service elevator.'
    })
    await expect(page.locator('[data-ui-surface="now-current"]'))
      .toHaveClass(/is-extracting/, { timeout: 6_000 })
    const extractionBar = page.locator('.now-extraction-fill')
    await expect(extractionBar).toHaveCSS('width', /.+px/u)
    await page.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'extraction-390.png'),
      fullPage: true,
    })

    await selectTab(page, 'diary')
    controls.updateProjection('raid', projection => {
      const raid = projection.raid as Loose
      raid.revision = 104
      raid.myInventory = [{
        instanceId: 'ux-motion-router',
        catalogId: 'oddly-intact-router',
        name: 'Motion Router',
        value: 180,
        flavor: 'It retained the green light through the review build.',
      }]
      projection.now.phase = 'Extracting'
      projection.now.progressPermille = 500
      const entry = structuredClone(projection.fullJournal[0] as Loose)
      entry.sequence = 9999
      entry.sourceEventId = 'ux-motion-diary-entry'
      entry.kind = 'ItemAllocated'
      entry.itemName = 'Motion Router'
      entry.itemValue = 180
      entry.text = 'A Motion Router joined the committed Backpack.'
      projection.fullJournal = [entry, ...projection.fullJournal]
      projection.journalCursor = {
        ...(projection.journalCursor as Loose),
        lastSequence: 9999,
      }
    })
    const normalEntry = page.locator('.diary-entry[data-motion-replayed="true"]')
      .filter({ hasText: 'A Motion Router joined the committed Backpack.' })
    await expect(normalEntry).toBeVisible({ timeout: 6_000 })
    await normalEntry.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'diary-entry-390.png'),
    })

    const receiptToggle = page.locator('[data-ui-surface="combat-receipt-toggle"]').first()
    await receiptToggle.locator('summary').click()
    await expect(receiptToggle).toHaveAttribute('open', '')
    await expect(receiptToggle.locator('.combat-receipt-attacks'))
      .toHaveClass(/is-attack-flash/u)
    await receiptToggle.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'receipt-expanded-390.png'),
    })

    controls.updateProjection('home-ko', projection => {
      projection.lastReturnSummary!.raidId = 'fixture-live-raid'
      for (const entry of projection.fullJournal) {
        if ((entry as Loose).kind === 'KnockedOutReturn')
          (entry as Loose).raidId = 'fixture-live-raid'
      }
    })
    const knockout = page.locator('.knockout-motion')
    await expect(knockout).toBeVisible({ timeout: 6_000 })
    await expect(knockout).toContainText('Motion Router')
    await expect(knockout.locator('li')).toHaveCSS('text-decoration-line', 'line-through')
    const knockoutEntry = page.locator('.diary-entry[data-knockout-motion-replayed="true"]')
    await expect(knockoutEntry).toHaveCount(1)
    await page.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'knockout-390.png'),
      fullPage: true,
    })
    await assertNoOverflow(page)
    expect(consoleErrors).toEqual([])
    const longTasks = await page.evaluate(() =>
      (window as unknown as { __longTasks?: number[] }).__longTasks ?? [])
    testInfo.annotations.push({
      type: 'performance',
      description: `long tasks: ${JSON.stringify(longTasks)}`,
    })
    writeFileSync(
      path.join(uxMotionScreenshotDirectory, 'performance-390.json'),
      `${JSON.stringify({
        longTasks,
        maxDuration: Math.max(0, ...longTasks),
        over100: longTasks.filter(duration => duration > 100).length,
        over200: longTasks.filter(duration => duration > 200).length,
        note: 'Development Vite/Playwright capture session; includes evidence screenshots.',
      }, null, 2)}\n`,
    )
    expect(longTasks.filter(duration => duration > 1000).length).toBe(0)
  })

  test('inactive, hidden, reconnect and reduced-motion states snap without replay', async ({
    page,
  }) => {
    test.slow()
    test.skip(page.viewportSize()!.width !== 390, 'Motion review checks use 390px.')
    const consoleErrors: string[] = []
    page.on('console', message => {
      if (message.type() === 'error') consoleErrors.push(message.text())
    })
    const controls = await mockFixture(
      page,
      'raid-robot',
      { healthyLiveTransport: true },
    )
    controls.updateProjection('raid-robot', projection => {
      (projection.raid as Loose).revision = 200
    })
    await page.goto('/?ui-state=ux-motion-guards')
    await expect(page.locator('[data-ui-surface="shell-raider-name"]')).toBeVisible()
    await selectTab(page, 'diary')

    controls.updateProjection('raid-robot', projection => {
      const raid = projection.raid as Loose
      raid.revision = 201
      raid.robot.roundsResolved = 2
      raid.robot.health = 15
      raid.robot.attackName = 'A Fresh Complaint'
    })
    await expect(page.locator('[data-ui-surface="now-current"]'))
      .toContainText('trading blows', { timeout: 6_000 })
    await expect(page.locator('.robot-attack-name.is-attack-flash')).toHaveCount(0)
    await selectTab(page, 'raider')
    await expect(page.locator('.robot-attack-name.is-attack-flash')).toHaveCount(0)

    controls.updateProjection('raid-robot', projection => {
      const raid = projection.raid as Loose
      raid.revision = 202
      raid.myHealth = 16
    })
    await page.evaluate(() => window.dispatchEvent(new Event('focus')))
    await expect(page.locator('[data-ui-surface="pinned-condition"]'))
      .toContainText('16/40', { timeout: 6_000 })
    await expect(page.locator('.condition-motion-bar.is-condition-drop')).toHaveCount(0)

    await page.evaluate(() => {
      Object.defineProperty(document, 'visibilityState', {
        configurable: true,
        get: () => 'hidden',
      })
      document.dispatchEvent(new Event('visibilitychange'))
    })
    controls.updateProjection('raid-robot', projection => {
      const raid = projection.raid as Loose
      raid.revision = 203
      raid.myHealth = 12
    })
    await expect(page.locator('[data-ui-surface="pinned-condition"]'))
      .toContainText('12/40', { timeout: 6_000 })
    await expect(page.locator('.condition-motion-bar.is-condition-drop')).toHaveCount(0)
    await page.evaluate(() => {
      Object.defineProperty(document, 'visibilityState', {
        configurable: true,
        get: () => 'visible',
      })
      document.dispatchEvent(new Event('visibilitychange'))
    })
    await expect(page.locator('[data-ui-surface="pinned-condition"]'))
      .toContainText('12/40')
    await expect(page.locator('.condition-motion-bar.is-condition-drop')).toHaveCount(0)

    await page.emulateMedia({ reducedMotion: 'reduce' })
    controls.updateProjection('raid-robot', projection => {
      const raid = projection.raid as Loose
      raid.revision = 204
      raid.myHealth = 10
    })
    await expect(page.locator('[data-ui-surface="pinned-condition"]'))
      .toContainText('10/40', { timeout: 6_000 })
    await expect(page.locator('[data-ui-surface="pinned-condition"] .microbar'))
      .toHaveCSS('animation-name', 'none')
    await page.screenshot({
      path: path.join(uxMotionScreenshotDirectory, 'reduced-motion-390.png'),
      fullPage: true,
    })
    await assertNoOverflow(page)
    expect(consoleErrors).toEqual([])
  })
})

test.afterAll(() => {
  expect(existsSync(screenshotDirectory)).toBe(true)
})
