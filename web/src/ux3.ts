export type NowView = {
  phase: string
  sentence: string
  progressPermille: number
  progressKind: 'time' | 'rounds' | string
  endsAt?: string | null
  startedAt?: string | null
  encounter?: {
    robotName: string
    robotConditionPermille: number
    raiderConditionPermille: number
    shieldChargePermille?: number | null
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
): boolean {
  return candidate.playerId !== owner.playerId
    && candidate.location === owner.location
    && !isPlayerTransit(owner.activity)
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
    .filter(player => arePlayersCoPresent(owner, player))
    .map(player => ({ callsign: callsign(player.displayName), detail: null }))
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
    'ShieldLost', 'WeaponLost',
  ].includes(event.kind))
    return { category: 'danger', emphasis: 'strong' }
  return { category: 'routine', emphasis: 'normal' }
}

export function hasForbiddenPlayerText(text: string): boolean {
  return /\b(?:HP|ETA|rules?\s*version|revision|server time|greed|mood|resilience|chance)\b/i.test(text)
    || /\b\d+(?:\.\d+)?%\s*mitigation\b/i.test(text)
    || /\bmitigation\s*\d+(?:\.\d+)?%/i.test(text)
    || /\b(?:[a-f0-9]{16,}|raid\s+[a-z0-9_-]{6,}|wpn_|item instance)/i.test(text)
    || /\b[a-z0-9]+(?:_[a-z0-9]+){1,}\b/.test(text)
}
