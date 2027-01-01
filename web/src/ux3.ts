export type NowView = {
  phase: string
  sentence: string
  progressPermille: number
  progressKind: 'time' | 'rounds' | string
  endsAt?: string | null
  startedAt?: string | null
  activity?: {
    header: string
    stageCaption: string
    contextLabel: string
    progressPermille: number
    stageIndex: number
    stageCount: number
    startedAt: string
    endsAt: string
  } | null
  encounter?: {
    robotName: string
    robotConditionPermille: number
    raiderConditionPermille: number
    shieldChargePermille?: number | null
  } | null
  raidCurrentAction?: {
    map: string
    zone: string
    location: string
    action: string
    participants: string
    courtesyFlashStage: string
  } | null
}

export type LoadoutSupplyView = { name: string; count: number }

export type LoadoutView = {
  shieldName?: string | null
  chargePermille?: number | null
  shieldConditionPermille?: number | null
  weaponName: string
  weaponConditionPermille: number
  supplies: LoadoutSupplyView[]
}

export type PreparationDecisionView = { at: string; kind: string; text: string }

export function preparationThought(decision: PreparationDecisionView): string {
  if (decision.kind === 'PreparationSale') {
    const withoutBalance = decision.text.replace(/\s+Balance:\s*\d+\.$/, '')
    if (/^Sold /.test(withoutBalance))
      return withoutBalance.replace(/^Sold /, 'I sold ')
    if (withoutBalance !== decision.text)
      return withoutBalance
  }

  if (/^(I|My)\b/.test(decision.text)) return decision.text

  const replacements: Array<[RegExp, string]> = [
    [/^Purchased /, 'I bought '],
    [/^Sold /, 'I sold '],
    [/^Repaired /, 'I repaired '],
    [/^Equipped /, 'I equipped '],
    [/^Staged /, 'I packed '],
    [/^Restocked /, 'I restocked '],
    [/^Kept /, 'I kept '],
    [/^Preparation is complete\.$/, 'I finished preparing.'],
    [/^The (.+) was gone\./, 'I found the $1 gone.'],
  ]
  for (const [pattern, replacement] of replacements) {
    if (pattern.test(decision.text))
      return decision.text.replace(pattern, replacement)
  }

  if (decision.kind === 'WeaponLiquidated') {
    const liquidation = decision.text.match(
      /^(.+?) \(\d+\/\d+ Condition\) was liquidated from owned overflow.*? for (\d+) coins\./,
    )
    if (liquidation)
      return `I liquidated excess ${liquidation[1]} for ${liquidation[2]} cr.`
  }

  return decision.text
}

export function weaponDamageWord(_damageMin: number, damageMax: number): string {
  if (damageMax <= 4) return 'Hits like a firm suggestion'
  if (damageMax <= 7) return 'Hits with purpose'
  if (damageMax <= 11) return 'Hits hard'
  if (damageMax <= 15) return 'Hits extremely hard'
  return 'Hits like an argument with paperwork'
}

export function shieldMitigationWord(percent: number): string {
  if (percent <= 0) return 'No protection'
  if (percent <= 20) return 'Takes the edge off'
  if (percent <= 40) return 'Deflects a solid complaint'
  if (percent <= 60) return 'Shrugs off most arguments'
  return 'Makes a serious objection'
}

export type ActionAvailabilityView = {
  action: string
  available: boolean
  reasonCode: string
  reasonText: string
  cost: number
}

export type RaidResultView = {
  outcome: string
  creditsDelta?: number | null
  securedCount: number
  highlights: string[]
  wear: string[]
  funnyLineId?: string | null
  funnyLine?: string | null
}

export type SettlementItemView = {
  instanceId: string
  catalogId: string
  name: string
  value: number
  flavor: string
}

export type HaulPayoffView = {
  settlementId: string
  grossSecuredCount: number
  grossSecuredValue: number
  securedItems: SettlementItemView[]
  unitsRetainedInStash: number
  unitsAutoSold: number
  autoSoldItems: SettlementItemView[]
  overflowCoinsEarned: number
  netStashValueChange: number
  stashUnitsAfter: number
  stashValueAfter: number
  coinsBalanceAfter: number
}

export type CombatReceiptParticipantView = {
  displayName: string
  contribution: string
}

export type CombatReceiptView = {
  robotName: string
  attackNames: string[]
  rounds: number
  robotHealthStart: number
  robotHealthEnd: number
  conditionStart: number
  conditionEnd: number
  shieldStart: number
  shieldEnd: number
  outcome: string
  lootDropped: string
  otherParticipants: CombatReceiptParticipantView[]
}

export type RaidThreadSummaryView = {
  zonesVisited: string[]
  fights: number
  runIns: number
  lootCount: number
  currentStage: string
}

export type ReturnSummaryView = {
  raidId: string
  extractedAt: string
  securedLootCount: number
  totalValue: number
  items: SettlementItemView[]
  debriefSummary: string
  highlights: string[]
  payoff?: HaulPayoffView | null
  aarDebrief?: { bullets: string[]; source: string; generatedAt: string } | null
  topItemAppraisal?: {
    catalogId: string
    itemName: string
    appraisal: string
    strategicClassification: string
    source: string
    generatedAt: string
  } | null
  outcome?: string
  causeOfDefeat?: string | null
  lostHaulValue?: number
  pocketSalvagedItem?: SettlementItemView | null
  raidResult?: RaidResultView | null
  terminalCondition?: number | null
  maxCondition?: number | null
  threadSummary?: RaidThreadSummaryView | null
}

export type ConditionPresentation = {
  mode: 'live' | 'last-raid' | 'unavailable'
  label: string | null
  condition: number | null
  maxCondition: number | null
}

export type PresenceRow = {
  callsign: string
  detail: string | null
}

export type DiaryDisplayView = {
  category: 'routine' | 'loot' | 'rare' | 'handler' | 'danger' | 'extraction'
    | 'knockedout' | 'settlement' | string
  emphasis: 'normal' | 'strong' | 'special' | string
}

export type ActionReceiptState = 'accepted' | 'pending' | 'applied' | 'rejected' | 'expired'

export type ActionReceipt = {
  state: ActionReceiptState
  text: string
  remainingSignal?: number
  commandId?: string
}

export const actionCopy: Record<string, { name: string; description: string; help: string }> = {
  ReadyUp: {
    name: 'Ready Up',
    description: 'Skip the remaining Desperanza errands and rejoin the departure line.',
    help: 'Ready Up skips the remaining home wait without bypassing an eligible admission.',
  },
  Calm: {
    name: 'Calm',
    description: 'Tell the Raider that survival is also a kind of haul.',
    help: 'Calm spends Signal to nudge toward leaving. It is not a rescue guarantee.',
  },
  Pressure: {
    name: 'Pressure',
    description: 'Remind the Raider that the Backpack still has unused opinions.',
    help: 'Pressure spends Signal to nudge toward another worthwhile find. It can make the risk less sensible.',
  },
  CallExtract: {
    name: 'Call Extract',
    description: 'Send a vehicle request and protect the haul already in hand.',
    help: 'Calling Extraction spends Signal and requests a vehicle. It does not guarantee a safe arrival.',
  },
  Board: {
    name: 'Board now',
    description: 'The vehicle is here; make the long goodbye shorter.',
    help: 'Boarding confirms departure only while the arrived vehicle is accepting Raiders.',
  },
  Discharge: {
    name: 'Discharge',
    description: 'Leave the Medical Wing and resume paced Home preparation.',
    help: 'Discharge spends 3 Signal once for this knockout. The natural timeout wins an exact tie.',
  },
  Spend: {
    name: 'Spend',
    description: 'Nudge the next autonomous economy decision toward useful gear.',
    help: 'Spend affects the next economy decision only. It never picks a specific item.',
  },
  Save: {
    name: 'Save',
    description: 'Ask the Raider to keep the wallet shut a little longer.',
    help: 'Save affects the next economy decision only. It never buys or rejects a specific item.',
  },
}

export function conditionWord(permille: number): string {
  if (permille <= 0) return 'Broken, still owned'
  if (permille < 210) return 'One bad afternoon away'
  if (permille < 410) return 'Audibly concerned'
  if (permille < 610) return 'Held together by optimism'
  if (permille < 810) return 'Mostly present'
  return 'Suspiciously sound'
}

export function raiderConditionWord(percent: number): string {
  if (percent <= 0) return 'Knocked out'
  if (percent < 26) return 'Barely standing'
  if (percent < 51) return 'Unsteady'
  if (percent < 76) return 'Wobbly'
  return 'Fine, allegedly'
}

export function formatPercent(permille?: number | null): number {
  return Math.max(0, Math.min(100, Math.round((permille ?? 0) / 10)))
}

export function formatRelativeWait(
  deadline: string | null | undefined,
  clientNow: number,
  serverOffset = 0,
): string | null {
  if (!deadline) return null
  const seconds = Math.max(0, Math.ceil(
    (Date.parse(deadline) - clientNow - serverOffset) / 1000,
  ))
  if (seconds <= 0) return 'ready now'
  if (seconds < 60) return 'under a minute'
  const minutes = Math.ceil(seconds / 60)
  if (minutes < 60) return `${minutes} min`
  const hours = Math.ceil(minutes / 60)
  if (hours < 24) return `${hours} hr`
  return `${Math.ceil(hours / 24)} days`
}

export function formatElapsedSince(
  startedAt: string | null | undefined,
  clientNow: number,
  serverOffset = 0,
): string | null {
  if (!startedAt) return null
  const seconds = Math.max(0, Math.floor(
    (clientNow + serverOffset - Date.parse(startedAt)) / 1000,
  ))
  if (seconds < 60) return 'under a minute'
  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${minutes} min`
  const hours = Math.floor(minutes / 60)
  if (hours < 24) return `${hours} hr`
  return `${Math.floor(hours / 24)} days`
}

export function callsign(displayName: string): string {
  const quoted = displayName.match(/"([^"]+)"/)
  if (quoted && quoted[1].length <= 24
      && /^[\p{L}\p{N} .'-]+$/u.test(quoted[1]))
    return quoted[1]
  const generated = displayName.match(/^Desperanza Raider (\d+)$/)
  if (generated) return `Raider ${generated[1]}`
  return displayName.length <= 24 && /^[\p{L}\p{N} .'-]+$/u.test(displayName)
    ? displayName
    : 'Raider'
}

export function projectCondition(input: {
  isHome: boolean
  raid: {
    myHealth: number
    myMaxHealth: number
  } | null | undefined
  lastReturnSummary?: {
    outcome?: string
    terminalCondition?: number | null
    maxCondition?: number | null
  } | null
}): ConditionPresentation {
  if (!input.isHome) {
    if (!input.raid
        || !Number.isFinite(input.raid.myHealth)
        || !Number.isFinite(input.raid.myMaxHealth)
        || input.raid.myMaxHealth <= 0) {
      return { mode: 'unavailable', label: null, condition: null, maxCondition: null }
    }
    return {
      mode: 'live',
      label: null,
      condition: input.raid.myHealth,
      maxCondition: input.raid.myMaxHealth,
    }
  }

  const summary = input.lastReturnSummary
  if (!summary) {
    return { mode: 'unavailable', label: null, condition: null, maxCondition: null }
  }
  const condition = summary.terminalCondition
  const maxCondition = summary.maxCondition
  if (typeof condition !== 'number'
      || typeof maxCondition !== 'number'
      || !Number.isFinite(condition)
      || !Number.isFinite(maxCondition)
      || maxCondition <= 0
      || condition < 0
      || condition > maxCondition) {
    return { mode: 'unavailable', label: null, condition: null, maxCondition: null }
  }

  if (summary.outcome === 'KnockedOut') {
    return {
      mode: 'last-raid',
      label: 'Last raid: Knocked out',
      condition,
      maxCondition,
    }
  }

  return {
    mode: 'last-raid',
    label: condition === maxCondition
      ? 'Last raid: Extracted'
      : `Last raid: ${condition}/${maxCondition}`,
    condition,
    maxCondition,
  }
}

export function displayLocation(location: string): string {
  return location
    .replaceAll('_', ' ')
    .replaceAll('-', ' ')
    .replace(/\s+/g, ' ')
    .trim()
    .replace(/\b\p{L}/gu, letter => letter.toUpperCase())
}

export type PresencePlayerView = {
  playerId: string
  location: string
  activity: string
}

export function isPlayerTransit(activity: string): boolean {
  return activity === 'Preparing' || activity === 'Traveling'
}

export function arePlayersCoPresent(
  owner: PresencePlayerView,
  candidate: PresencePlayerView,
  activeExtractionParticipantIds?: string[] | null,
): boolean {
  if (candidate.playerId === owner.playerId
      || candidate.location !== owner.location) return false
  if (owner.location === 'Extraction Platform') {
    return !!activeExtractionParticipantIds?.includes(owner.playerId)
      && activeExtractionParticipantIds.includes(candidate.playerId)
  }
  return !isPlayerTransit(owner.activity)
    && !isPlayerTransit(candidate.activity)
    && owner.activity !== 'Extracted'
    && owner.activity !== 'KnockedOut'
    && candidate.activity !== 'Extracted'
    && candidate.activity !== 'KnockedOut'
}

export function projectPresence(input: {
  isHome: boolean
  ownerSlot?: string
  hubResidents?: {
    slot: string
    displayName: string
    status: string
  }[] | null
  ownerPlayerId?: string
  raidPlayers?: (PresencePlayerView & {
    displayName: string
  })[] | null
  activeExtractionParticipantIds?: string[] | null
}): PresenceRow[] {
  if (input.isHome) {
    return (input.hubResidents ?? [])
      .filter(resident => resident.slot !== input.ownerSlot)
      .map(resident => ({
        callsign: callsign(resident.displayName),
        detail: resident.status,
      }))
  }

  const owner = (input.raidPlayers ?? []).find(player =>
    player.playerId === input.ownerPlayerId)
  if (!owner) return []
  return (input.raidPlayers ?? [])
    .filter(player => arePlayersCoPresent(
      owner,
      player,
      input.activeExtractionParticipantIds,
    ))
    .map(player => ({ callsign: callsign(player.displayName), detail: null }))
}

export type DeadlineStageView = { stage: number; label: string; barPercent: number }

// Stage words come from the server; this only adds a deadpan caption and never reads a clock.
const deadlineCaptions = [
  'The Courtesy Flash: A.R.C. has scheduled a sky. It is currently clear.',
  'The Courtesy Flash: A.R.C. is testing the siren. Nobody has been told what for.',
  'The Courtesy Flash: A.R.C. says the warheads are warming and the exit is still open.',
  'The Courtesy Flash: A.R.C. says everything still deployed is about to be cleared.',
]

export type AroundMeRaider = {
  key: string
  callsign: string
  isMe: boolean
  where: string
  doing: string | null
}

export type AroundMePlace = { location: string; callsigns: string[] }

export type AroundMeOpportunity = {
  key: string
  title: string
  location: string
  status: string
  participants: string[]
  participantsText: string
}

export type AroundMeRobot = {
  name: string
  location: string
  state: 'Fighting' | 'Defeated' | 'Escaped'
  attackName: string | null
  roundsResolved: number
  conditionPercent: number
  conditionWord: string
  participants: string[]
}

export type AroundMeDeadline = {
  stage: number
  label: string
  barPercent: number
  caption: string
}

export type AroundMeView = {
  raiders: AroundMeRaider[]
  places: AroundMePlace[]
  onTheWay: string[]
  opportunities: AroundMeOpportunity[]
  robot: AroundMeRobot | null
  hazards: string[]
  deadline: AroundMeDeadline | null
  compact: {
    together: string
    withMe: string[]
    othersDeployed: number
    hazard: string | null
    deadline: AroundMeDeadline | null
  }
}

export type AroundMeInput = {
  ownerPlayerId?: string
  players?: (PresencePlayerView & { displayName: string })[] | null
  activeExtractionParticipantIds?: string[] | null
  locations?: { name: string }[] | null
  opportunities?: {
    title: string
    location: string
    status: string
    participantIds: string[]
  }[] | null
  robot?: {
    name: string
    location: string
    status: string
    health: number
    maxHealth: number
    participantIds: string[]
    attackName?: string | null
    roundsResolved?: number
  } | null
  hazardWarnings?: { location: string }[] | null
  deadlineStage?: DeadlineStageView | null
}

export function plainActivity(activity: string): string {
  switch (activity) {
    case 'Preparing': return 'Getting ready'
    case 'Ready': return 'Deciding where to go'
    case 'Traveling': return 'On the way'
    case 'Surveying': return 'Looking around'
    case 'Checking': return 'Checking the area'
    case 'Rummaging': return 'Rummaging'
    case 'Searching': return 'Searching'
    case 'Scavenging': return 'Scavenging'
    case 'Salvaging': return 'Salvaging'
    case 'Dismantling': return 'Dismantling'
    case 'Recovering': return 'Recovering'
    case 'FightingRobot': return 'Fighting a robot'
    case 'Packing': return 'Packing up'
    case 'CallingExtraction':
    case 'WaitingForVehicle': return 'Waiting for the way out'
    case 'WaitingToDepart': return 'Boarding'
    case 'WaitingForExitDecision': return 'Deciding whether to leave'
    case 'Extracting': return 'Leaving'
    case 'Extracted': return 'Extracted'
    case 'Downed': return 'Down'
    case 'KnockedOut': return 'Knocked out'
    default: return 'Busy'
  }
}

export function plainOpportunityStatus(status: string): string {
  switch (status) {
    case 'Unsearched': return 'Untouched'
    case 'Searching': return 'Being searched'
    case 'Resolved': return 'Picked clean'
    default: return 'Unknown'
  }
}

function isOutOfRaid(activity: string): boolean {
  return activity === 'Extracted' || activity === 'KnockedOut'
}

function robotStateOf(status: string): AroundMeRobot['state'] | null {
  if (status === 'Active') return 'Fighting'
  if (status === 'Defeated' || status === 'Escaped') return status
  return null
}

export function deadlineCaption(stage: number): string {
  return deadlineCaptions[Math.max(0, Math.min(deadlineCaptions.length - 1, Math.trunc(stage)))]
}

export function projectAroundMe(input: AroundMeInput): AroundMeView {
  const players = input.players ?? []
  const owner = players.find(player => player.playerId === input.ownerPlayerId)
  const callsignById = new Map(players.map(player => [
    player.playerId, callsign(player.displayName),
  ]))
  const namesFor = (ids: string[]) => [...new Set(ids
    .map(id => callsignById.get(id))
    .filter((name): name is string => !!name))]

  const raiders = players
    .map((player, index) => ({ player, index }))
    .sort((left, right) =>
      Number(right.player.playerId === input.ownerPlayerId)
        - Number(left.player.playerId === input.ownerPlayerId)
      || left.index - right.index)
    .map(({ player, index }): AroundMeRaider => {
      const out = isOutOfRaid(player.activity)
      const transit = isPlayerTransit(player.activity)
      return {
        key: `raider-${index}`,
        callsign: callsign(player.displayName),
        isMe: player.playerId === input.ownerPlayerId,
        where: out
          ? 'Out of the raid'
          : player.activity === 'Preparing'
            ? 'In the pod'
            : transit ? 'On the way' : displayLocation(player.location),
        doing: transit ? null : plainActivity(player.activity),
      }
    })

  const present = players.filter(player =>
    !isOutOfRaid(player.activity) && !isPlayerTransit(player.activity))
  const places = (input.locations ?? []).map(location => ({
    location: displayLocation(location.name),
    callsigns: present
      .filter(player => player.location === location.name)
      .map(player => callsign(player.displayName)),
  }))
  const onTheWay = players
    .filter(player => player.activity === 'Traveling')
    .map(player => callsign(player.displayName))

  const opportunityRank = (status: string) => status === 'Resolved' ? 1 : 0
  const opportunities = (input.opportunities ?? [])
    .map((opportunity, index) => ({ opportunity, index }))
    .sort((left, right) =>
      opportunityRank(left.opportunity.status) - opportunityRank(right.opportunity.status)
      || left.index - right.index)
    .map(({ opportunity, index }): AroundMeOpportunity => {
      const participants = namesFor(opportunity.participantIds)
      const resolved = opportunity.status === 'Resolved'
      return {
        key: `${index}:${opportunity.title}`,
        title: opportunity.title,
        location: displayLocation(opportunity.location),
        status: plainOpportunityStatus(opportunity.status),
        participants,
        participantsText: participants.length
          ? `${resolved ? 'Took part' : 'Searching together'}: ${participants.join(', ')}`
          : resolved ? 'Nobody took part' : 'Nobody is on it',
      }
    })

  const robotState = input.robot ? robotStateOf(input.robot.status) : null
  const robot: AroundMeRobot | null = input.robot && robotState
    ? (() => {
        const permille = input.robot.maxHealth > 0
          ? Math.max(0, Math.min(1000,
            Math.round((input.robot.health / input.robot.maxHealth) * 1000)))
          : 0
        return {
          name: input.robot.name,
          location: displayLocation(input.robot.location),
          state: robotState,
          attackName: robotState === 'Fighting' ? input.robot.attackName ?? null : null,
          roundsResolved: input.robot.roundsResolved ?? 0,
          conditionPercent: formatPercent(permille),
          conditionWord: conditionWord(permille),
          participants: robotState === 'Fighting'
            ? namesFor(input.robot.participantIds.filter(id => players.some(player =>
                player.playerId === id && player.activity === 'FightingRobot'
                && player.location === input.robot?.location)))
            : [],
        }
      })()
    : null

  const hazards = [...new Set((input.hazardWarnings ?? [])
    .map(warning => `${displayLocation(warning.location)} looks hazardous soon.`))]
  const deadline = input.deadlineStage
    ? {
        stage: input.deadlineStage.stage,
        label: input.deadlineStage.label,
        barPercent: Math.max(0, Math.min(100, Math.round(input.deadlineStage.barPercent))),
        caption: deadlineCaption(input.deadlineStage.stage),
      }
    : null

  const mySpot = owner && !isPlayerTransit(owner.activity) && !isOutOfRaid(owner.activity)
    ? displayLocation(owner.location)
    : null
  const myHazard = mySpot
    ? hazards.find(text => text.startsWith(`${mySpot} `)) ?? null
    : null
  const withMe = owner
    ? players.filter(player => arePlayersCoPresent(
        owner,
        player,
        input.activeExtractionParticipantIds,
      ))
      .map(player => callsign(player.displayName))
    : []
  const together = !owner ? 'Raid roster unavailable'
    : isOutOfRaid(owner.activity) ? 'Out of the raid'
    : owner.activity === 'Preparing' ? 'In the pod'
    : owner.activity === 'Traveling' ? 'On the way'
    : withMe.length ? `With me: ${withMe.join(', ')}`
    : 'Alone here'
  return {
    raiders,
    places,
    onTheWay,
    opportunities,
    robot,
    hazards,
    deadline,
    compact: {
      together,
      withMe,
      othersDeployed: players.filter(player =>
        player.playerId !== input.ownerPlayerId && !isOutOfRaid(player.activity)).length,
      hazard: myHazard ? 'My spot looks hazardous soon.' : hazards[0] ?? null,
      deadline,
    },
  }
}

export function diaryMark(display: DiaryDisplayView | undefined): {
  icon: string
  label: string
} {
  switch (display?.category) {
    case 'loot': return { icon: '◆', label: 'Loot' }
    case 'rare': return { icon: '★', label: 'Rare loot' }
    case 'handler': return { icon: '↗', label: 'Handler' }
    case 'danger': return { icon: '!', label: 'Danger' }
    case 'extraction': return { icon: '→', label: 'Extraction' }
    case 'knockedout': return { icon: '×', label: 'Knocked out' }
    case 'settlement': return { icon: '▣', label: 'Settlement' }
    default: return { icon: '•', label: 'Routine' }
  }
}

export function diaryDisplayFor(
  event: { kind: string; itemValue?: number | null; display?: DiaryDisplayView | null },
): DiaryDisplayView {
  if (event.display) return event.display
  if (['ReturnedHome', 'KnockedOutReturn', 'RaidWorldClosed'].includes(event.kind))
    return { category: 'settlement', emphasis: 'special' }
  if (['KnockedOut', 'Downed'].includes(event.kind))
    return { category: 'knockedout', emphasis: 'strong' }
  if (['Extracted', 'ExtractionStarted', 'ExtractionVehicleArrived',
    'ExtractionJoined', 'SharedExtractionCalled'].includes(event.kind))
    return { category: 'extraction', emphasis: 'strong' }
  if (['HandlerSupportAction', 'HandlerReadyUp', 'HiddenPocketDesignated'].includes(event.kind))
    return { category: 'handler', emphasis: 'normal' }
  if (['ItemAllocated', 'FoundWeapon', 'SearchCompleted', 'EncounterResolved'].includes(event.kind))
    return (event.itemValue ?? 0) >= 150
      ? { category: 'rare', emphasis: 'special' }
      : { category: 'loot', emphasis: 'strong' }
  if (event.kind.startsWith('Robot') || [
    'HazardWarning', 'ConditionImpact', 'UnmitigatedDamage',
    'ShieldLost', 'WeaponLost', 'DeadlineExpired',
  ].includes(event.kind))
    return { category: 'danger', emphasis: 'strong' }
  if (event.kind === 'DeadlineStage')
    return { category: 'danger', emphasis: 'normal' }
  return { category: 'routine', emphasis: 'normal' }
}

export function hasForbiddenPlayerText(text: string): boolean {
  return /\b(?:HP|ETA|rules?\s*version|revision|server time|greed|mood|resilience|chance)\b/i.test(text)
    || /\b\d+(?:\.\d+)?%\s*mitigation\b/i.test(text)
    || /\bmitigation\s*\d+(?:\.\d+)?%/i.test(text)
    || /\b(?:[a-f0-9]{16,}|raid\s+[a-z0-9_-]{6,}|wpn_|item instance)/i.test(text)
    || /\b[a-z0-9]+(?:_[a-z0-9]+){1,}\b/.test(text)
}
