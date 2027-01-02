export type DiaryFilter = 'all' | 'raids' | 'fights' | 'loot' | 'hub' | 'handler'

export type JournalFilterEvent = {
  channel: string
  kind: string
  filterBucket?: string | null
  threadId?: string | null
}

export const diaryFilters: readonly DiaryFilter[] = [
  'all',
  'raids',
  'fights',
  'loot',
  'hub',
  'handler',
]

export const knownJournalKinds = [
  'ActivityStarted', 'ActivityCompleted', 'ActivityInterrupted',
  'AreaActivityCompleted', 'AreaActivityStarted', 'AreaDiary',
  'Arrived', 'ConditionImpact', 'ConsumableUsed', 'CrossedPaths', 'DeadlineExpired',
  'DeadlineStage', 'Departure', 'Deployment', 'Downed', 'DutyAdmission',
  'DutyEnabled', 'DutyPaused', 'EncounterResolved', 'ExtractionAttemptFailed',
  'ExtractionDecision',
  'ExtractionJoined', 'ExtractionStarted', 'ExtractionVehicleArrived', 'Extracted',
  'FoundWeapon', 'HandlerAction', 'HandlerReadyUp', 'HandlerSupportAction',
  'HazardWarning', 'HiddenPocketDesignated', 'HiddenPocketEmpty',
  'HiddenPocketSalvaged', 'HubActivity', 'HubActivityCompleted',
  'HubActivityInterrupted', 'HubReady', 'HubVisitServiceCharge', 'HubVisitStarted',
  'ItemAllocated', 'ItemAppraisal', 'KnockedOut', 'LifeDecision',
  'KnockedOutReturn', 'OpportunityExhausted', 'PackingCompleted', 'PackingStarted',
  'PersonalityChanged', 'PreparationPurchaseSubstitute',
  'PreparationPurchaseUnavailable', 'PreparationReady', 'PreparationRecover',
  'PreparationRepair', 'PreparationRest', 'PreparationSale',
  'PreparationShieldPurchase', 'PreparationShieldRepair',
  'PreparationShieldUnaffordable', 'PreparationSuppliesStaged',
  'PreparationSupplyPurchase', 'PreparationVisitRecoveredAsIs',
  'PreparationWeaponEquipped', 'PreparationWeaponFallback',
  'PreparationWeaponPurchase', 'RaidAdmission', 'RaidWorldClosed',
  'RecoveryCompleted', 'RecoveryStarted', 'Resilience', 'RobotCombatStarted',
  'RobotDefeated', 'RobotDefeatCargoResolved', 'RobotEscaped',
  'RobotParticipantJoined', 'RobotRound', 'Search', 'SearchCompleted',
  'SharedExtractionCalled', 'ShieldAbsorbed', 'ShieldLost', 'StashOverflow',
  'Travel', 'UnmitigatedDamage', 'WeaponLiquidated', 'WeaponLost',
  'WorldCondition',
] as const

export function journalCategories(event: { channel: string; kind: string }): string[] {
  const categories = new Set(['Diary'])
  if (event.channel.toLowerCase() !== 'diary') categories.add(event.channel)
  if (event.kind.startsWith('Robot')) {
    categories.add('Encounter')
    categories.add('Combat')
  } else if (event.kind === 'CrossedPaths' || event.kind === 'EncounterResolved') {
    categories.add('Encounter')
  }
  if (event.channel.toLowerCase() === 'combat') categories.add('Encounter')
  return [...categories]
}

export function isJournalDetails(event: { channel: string; kind: string }): boolean {
  return event.channel.toLowerCase() === 'details' ||
    event.kind === 'PreparationVisitRecoveredAsIs'
}

export function visibleJournalEntries<T extends { channel: string; kind: string }>(
  entries: readonly T[],
): T[] {
  return entries.filter(entry => !isJournalDetails(entry))
}

export function journalFilterBucket(event: JournalFilterEvent): Exclude<DiaryFilter, 'all'> {
  if (event.filterBucket && diaryFilters.includes(event.filterBucket as DiaryFilter) &&
      event.filterBucket !== 'all') {
    return event.filterBucket as Exclude<DiaryFilter, 'all'>
  }
  if (event.channel.toLowerCase() === 'handler' ||
      event.kind === 'HandlerAction' ||
      event.kind.startsWith('Handler') ||
      event.kind === 'DutyEnabled' ||
      event.kind === 'DutyPaused' ||
      event.kind === 'HiddenPocketDesignated' ||
      event.kind === 'ItemAppraisal') {
    return 'handler'
  }
  if (event.kind === 'ItemAllocated' ||
      event.kind === 'FoundWeapon' ||
      event.kind === 'SearchCompleted' ||
      event.kind === 'EncounterResolved') {
    return 'loot'
  }
  if (event.threadId?.startsWith('robot:') ||
      event.kind.startsWith('Robot') ||
      event.kind === 'CrossedPaths') {
    return 'fights'
  }
  if (event.channel.toLowerCase() === 'hub' &&
      event.kind !== 'RaidAdmission' &&
      event.kind !== 'ReturnedHome' &&
      event.kind !== 'KnockedOutReturn' &&
      event.kind !== 'RaidWorldClosed' &&
      event.kind !== 'ShieldLost' &&
      event.kind !== 'WeaponLost' &&
      event.kind !== 'StashOverflow') {
    return 'hub'
  }
  return 'raids'
}

export function matchesJournalFilter(event: JournalFilterEvent, filter: string): boolean {
  if (isJournalDetails(event)) return false
  if (filter === 'all') return true
  return journalFilterBucket(event) === filter
}

export function newestJournalEntries<T extends JournalFilterEvent>(
  entries: readonly T[], filter: string,
): T[] {
  return entries.filter(event => matchesJournalFilter(event, filter)).reverse()
}

export function narrationLabel(source = 'CanonFallback'): string {
  if (source === 'Generated') return 'AI-enhanced'
  if (source === 'CanonFallback' || source === 'ArchivalLog') return 'Authored'
  return source
}

export type EnrichmentRuntimeStatus = {
  generator: string
  available: boolean
  mode: string
}

export function enrichmentHeaderLabel(
  environment: string,
  status: EnrichmentRuntimeStatus | null,
): string | null {
  if (environment.toUpperCase() !== 'DEVELOPMENT' || !status) return null
  const mode = status.mode.trim() || (status.available ? 'available' : 'unavailable')
  const truthfulMode = mode.replace(/\boffline\b/gi, 'unavailable')
  return `AI enrichment: ${status.generator} / ${truthfulMode}`
}

export function enrichmentExplanation(status = 'NotRequested', reason?: string | null): string {
  if (status === 'NotRequested' && reason === 'ModelUnavailable')
    return 'Live AI enrichment is unavailable because the model is unavailable. This eligible entry stays authored; configure the model path and restart the backend.'
  if (status === 'NotRequested' && reason === 'LiveBudgetBusy')
    return 'Another live AI aside is pending for this world. This entry stays authored to avoid an inference backlog.'
  switch (status) {
    case 'NotRequested': return 'AI enrichment was not requested. This is not a generation failure.'
    case 'Pending': return 'Optional AI enrichment is queued or running; authored narration remains available.'
    case 'Ready': return 'An accepted AI aside supplements the authoritative facts.'
    case 'Fallback': return 'AI enrichment did not produce an accepted aside (for example, rejection, timeout or queue saturation). Authored narration remains available.'
    case 'Expired': return 'The AI request became stale. Authored narration remains available.'
    default: return `Unrecognized AI enrichment status: ${status}.`
  }
}

export function mergeJournal<T extends { sourceEventId: string; sequence: number }>(
  existing: readonly T[], incoming: readonly T[],
): T[] {
  const entries = new Map(existing.map(entry => [entry.sourceEventId, entry]))
  for (const entry of incoming) entries.set(entry.sourceEventId, entry)
  return [...entries.values()].sort((a, b) => a.sequence - b.sequence)
}

export type ActionReceiptJournalEntry = {
  sourceEventId: string
  at: string
  text?: string
  correlationId?: string | null
  actionType?: string | null
  receiptOutcome?: string | null
  factsText?: string | null
}

export function latestActionReceiptEntry(
  entries: readonly ActionReceiptJournalEntry[],
  commandId: string,
  actionType: string,
  allowLegacySourceId: boolean,
): ActionReceiptJournalEntry | undefined {
  const expectedActionType = actionType === 'Board'
    ? 'DepartExtraction'
    : actionType
  return entries
    .filter(entry =>
      (entry.correlationId === commandId &&
        (!entry.actionType || entry.actionType === expectedActionType)) ||
      (allowLegacySourceId &&
        !entry.correlationId &&
        !entry.actionType &&
        !entry.receiptOutcome &&
        entry.sourceEventId.includes(commandId)))
    .sort((left, right) => Date.parse(left.at) - Date.parse(right.at))
    .at(-1)
}

export function actionReceiptOutcome(
  entry: ActionReceiptJournalEntry,
): 'pending' | 'applied' | 'expired' | 'rejected' | null {
  if (entry.receiptOutcome) {
    if (entry.receiptOutcome === 'insufficient_signal')
      return 'rejected'
    if (['pending', 'applied', 'expired', 'rejected'].includes(entry.receiptOutcome))
      return entry.receiptOutcome as 'pending' | 'applied' | 'expired' | 'rejected'
  }
  if (entry.sourceEventId.includes(':expired:') ||
      entry.factsText?.startsWith('expired:'))
    return 'expired'
  if (entry.sourceEventId.endsWith(':rejected') ||
      entry.sourceEventId.endsWith(':insufficient_signal'))
    return 'rejected'
  if (entry.sourceEventId.endsWith(':applied'))
    return 'applied'
  if (entry.sourceEventId.endsWith(':pending'))
    return 'pending'
  if (entry.sourceEventId.startsWith('hub:support:') ||
      entry.sourceEventId.startsWith('hub:ready-up:'))
    return 'applied'
  return null
}

export type DiaryTextEvent = {
  kind: string
  text: string
  factsText?: string | null
  reason?: string | null
  itemName?: string | null
  location?: string | null
  robotAttackName?: string | null
}

export type ActivityThreadProgress = {
  totalSeconds: number
  progressTicks?: number | null
  totalTicks?: number | null
}

export function serverTickProgressPercent(thread: ActivityThreadProgress): number | null {
  if (thread.progressTicks == null || thread.totalTicks == null || thread.totalTicks <= 0) return null
  return Math.min(100, Math.max(0, Math.round(thread.progressTicks / thread.totalTicks * 100)))
}

export function diaryPresentation(event: DiaryTextEvent): { main: string; record: string; changed: boolean } {
  const marker = '\nRaider: '
  const leadingMarker = 'Raider: '
  const asideIndex = event.text.lastIndexOf(marker)
  const hasLeadingAside = asideIndex < 0 && event.text.startsWith(leadingMarker)
  const facts = hasLeadingAside
    ? ''
    : asideIndex < 0 ? event.text : event.text.slice(0, asideIndex)
  const aside = hasLeadingAside
    ? event.text.slice(leadingMarker.length)
    : asideIndex < 0 ? '' : event.text.slice(asideIndex + marker.length)
  let main = facts
  if (event.kind === 'PersonalityChanged') {
    const delta = facts.match(/^(.+): Greed -?\d+ -> -?\d+; Mood -?\d+ -> -?\d+; resilience -?\d+\.$/)
    if (delta) main = `${delta[1]}.`
  } else if (event.kind === 'ExtractionDecision') {
    const decision = facts.match(/^(.+): .+ exit chance; (heading for extraction|staying for now)\. Greed -?\d+\.$/)
    if (decision) {
      main = decision[2] === 'heading for extraction'
        ? 'I head for extraction.'
        : 'I stay for now.'
    }
  } else if (event.kind === 'AreaDiary') {
    main = facts.replace(/ No loot, damage or new actor created\.$/, '')
      .replace(/ [^.]+ is also actually present here\.$/, '')
  } else if (event.kind === 'Travel') {
    main = facts.replace(/ ETA \d+s\./, '')
  } else if (event.kind === 'AreaActivityStarted') {
    main = facts.replace(/ \(\d+s\)/, '')
  } else if (event.kind === 'ConsumableUsed') {
    main = `I use ${event.itemName ?? 'a carried supply'}.`
  } else if (event.kind === 'ShieldAbsorbed') {
    main = 'I let the shield take the complaint.'
  } else if (event.kind === 'UnmitigatedDamage') {
    main = 'I take the hit.'
  } else if (event.kind === 'RobotRound') {
    main = event.robotAttackName
      ? `I face ${event.robotAttackName}.`
      : 'I trade another complaint with the A.R.C. unit.'
  } else if (event.kind === 'HazardWarning') {
    main = `I am warned about trouble at ${event.location ?? 'the site'}.`
  } else if (event.kind === 'ConditionImpact') {
    main = `The local condition reaches me at ${event.location ?? 'the site'}.`
  }
  main = main.replace(/(^|\n)\[(?:DRAFT|PRESENTATION)\]\s*/g, '$1')
  if (aside) main += `${main ? '\n' : ''}${aside}`
  return { main, record: event.text, changed: main !== event.text }
}
