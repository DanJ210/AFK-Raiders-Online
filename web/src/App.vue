<script setup lang="ts">
import {
  actionReceiptOutcome,
  latestActionReceiptEntry,
  mergeJournal,
} from './journal'
import {
  clearLiveWarning,
  liveClosedMessage,
  liveConnectionLabel,
  liveConnectionTone,
  stopOwnedConnection,
  type LiveTransportState,
} from './liveConnection'
import { computed, nextTick, onBeforeUnmount, onMounted, ref, shallowRef, watch } from 'vue'
import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr'
import HandlerCommsPanel from './components/HandlerCommsPanel.vue'
import HandlerActionBoard from './components/HandlerActionBoard.vue'
import MobileTabNav from './components/MobileTabNav.vue'
import MobileTabPanel from './components/MobileTabPanel.vue'
import NowStrip from './components/NowStrip.vue'
import PinnedTopBar from './components/PinnedTopBar.vue'
import RaidLoadoutCard from './components/RaidLoadoutCard.vue'
import RaiderTab from './components/RaiderTab.vue'
import GearTab from './components/GearTab.vue'
import RecordsTab from './components/RecordsTab.vue'
import type { RaiderStatsView } from './components/RaiderStatsPanel.vue'
import type { ReturnSummaryView } from './ux3'
import { type MobileTabId, useMobileTabs } from './mobileTabs'
import type {
  ActionAvailabilityView,
  ActionReceipt,
  CombatReceiptView,
  DeadlineStageView,
  DiaryDisplayView,
  LoadoutView,
  NowView,
  RaidResultView,
  RaidThreadSummaryView,
} from './ux3'
import { projectAroundMe, projectCondition, projectPresence } from './ux3'

type PlayerView = {
  playerId: string; displayName: string; primaryTrait: string; location: string
  activity: string; destination: string | null; activityEndsAt: string | null
}
type ItemView = { instanceId: string; catalogId: string; name: string; value: number; flavor: string }
type EncounterView = {
  encounterId: string; resolvedAt: string; location: string; participantIds: string[]; resolution: string; reason: string
  factors: { playerId: string; displayName: string; primaryTrait: string; greed: number
    aptitude: number; backpackValue: number; initiative: number; score: number }[]
  awards: { instanceId: string; itemName: string; recipientId: string; recipientName: string }[]
  recipientResults?: { displayName: string; itemCount: number }[] | null
}
type RobotEncounterView = {
  encounterId: string; startedAt: string; resolvedAt: string; location: string; resolution: string
  participantIds: string[]; damage: { playerId: string; damageDealt: number; damageTaken: number }[]; reason: string
  finalRound?: {
    round: number; sharedDamageDealt: number; remainingHealth: number
    retaliationRawDamage: number; contributions: { displayName: string; damageDealt: number }[]
    attackName?: string | null
    attackRawDamage?: number | null
  } | null
  cargoRecipients?: { displayName: string; itemCount: number }[] | null
}
type ActivityThreadView = {
  threadId: string; kind: string; title: string; location: string; status: string
  startedAt: string; endsAt: string | null; totalSeconds: number; summary: string; logs: string[]
  expectedEndsAt?: string | null; progressTicks?: number | null; totalTicks?: number | null
  endingLine?: string | null; interruptedLine?: string | null
}
type StashGroupView = {
  catalogId: string; name: string; unitValue: number; quantity: number
  totalValue: number; flavor: string; instanceIds: string[]
}
type WeaponDefinition = {
  id: string; name: string; damage: number; damageMultiplier: number
  damageMin: number; damageMax: number; value: number; rarity: number
  durabilityMax: number; repairCost: number; description: string; flavor: string
}
type SupplyDefinition = {
  id: string; name: string; category: string; value: number; rarity: number
  healAmount: number; reviveAmount: number; chargeAmount: number; maxStack: number
  description: string; flavor: string
}
type OwnedWeapon = {
  instanceId: string; catalogId: string; name: string; currentDurability: number
  maxDurability: number; repairCost: number; rarity: number; flavor: string
}
type OwnedSupplyStack = {
  catalogId: string; name: string; category: string; quantity: number; costPerUnit: number
  healAmount: number; reviveAmount: number; chargeAmount: number; rarity: number; flavor: string
}
type StagedSupplyItem = {
  catalogId: string; name: string; category: string; quantity: number
}
type ShopCatalogView = {
  weapons: WeaponDefinition[]; supplies: SupplyDefinition[]
}
type TraderStockItemView = {
  catalogId: string; name: string; category: string; quantity: number | null; unitPrice: number
}
type TraderStockView = { cycleIndex: number; items: TraderStockItemView[] }
type ItemAppraisalView = {
  catalogId: string; itemName: string; appraisal: string
  strategicClassification: string; source: string; generatedAt: string
}
type HandlerJournalEntryView = {
  sequence: number; sourceEventId: string; raidId: string | null; at: string
  kind: string; channel: string; text: string; location?: string | null
  activity?: string | null; destination?: string | null; durationSeconds?: number | null
  healthDelta?: number | null; robotDamageDealt?: number | null; robotDamageTaken?: number | null
  robotRemainingHealth?: number | null; robotAttackName?: string | null
  robotAttackRawDamage?: number | null; itemName?: string | null; itemValue?: number | null
  itemInstanceId?: string | null; opportunityId?: string | null; reason?: string | null
  choiceOrOutcomeToken?: string | null; reasonTokens?: string[] | null
  lifeStream?: boolean
  threadId?: string | null
  factsText?: string | null; flavor?: string | null
  narrativeSource?: string; enrichmentStatus?: string; enrichmentReason?: string | null
  display?: DiaryDisplayView | null
  raidResult?: RaidResultView | null
  eventPresentation?: { eventClass: string; scope: string; diarySummaryAllowed: boolean } | null
  sharedRecipients?: { displayName: string; itemCount: number }[] | null
  correlationId?: string | null
  actionType?: string | null
  receiptOutcome?: string | null
  filterBucket?: string | null
  combatReceipt?: CombatReceiptView | null
}
type Projection = {
  raidId: string; revision: number; rulesVersion: string; serverTime: string; status: string
  departsAt: string; nextActivityAt: string | null; location: string; players: PlayerView[]
  mapId?: string | null; zoneId?: string | null; zoneName?: string | null; exactLocation?: string | null
  activeExtractionParticipantIds?: string[] | null
  locations: { name: string; neighbors: string[] }[]
  crate: { crateId: string; location: string; status: string; remainingItems: number }
  robot: { robotId: string; name: string; location: string; status: string; health: number; maxHealth: number
    roundsResolved: number; nextRoundAt: string | null; participantIds: string[]; attackName?: string | null }
  myHealth: number; myMaxHealth: number
  myShieldCharge?: number
  myShieldMaxCharge?: number
  myShieldDurability?: number
  myShieldTier?: string | null
  myShieldMitigationPermille?: number
  myHiddenPocketInstanceId?: string | null
  myFieldSupplies?: StagedSupplyItem[] | null
  myCauseOfDefeat?: string | null
  myLostHaulValue?: number
  myLostHaulCount?: number
  condition?: { id: string; name: string; description: string; danger: string } | null
  deadlineAt?: string | null
  deadlineStage?: DeadlineStageView | null
  myGreed?: number; myMood?: number; myResilience?: number; myExtractChance?: number
  myAppetite?: number; exposure?: number
  hazardWarnings?: { location: string; resolvesAt: string; rawDamage: number }[]
  opportunities: { opportunityId: string; location: string; activity: string; title: string
    status: string; closesAt: string | null; remainingItems: number; participantIds: string[]
    recipientResults?: { displayName: string; itemCount: number }[] | null }[]
  myInventory: ItemView[]; myExtractedLoot: ItemView[]; encounters: EncounterView[]
  robotEncounter: RobotEncounterView | null
  events?: { sequence: number; at: string; kind: string; text: string }[]
  currentThread: ActivityThreadView | null
  recentThreads: ActivityThreadView[]
  combatReceipt?: CombatReceiptView | null
  threadSummary?: RaidThreadSummaryView | null
  lifeEnabled?: boolean
}
type HandlerAccess = { slot: string; playerId: string; sessionKey: string }
type HandlerProjection = {
  slot: string; playerId: string; displayName: string; dutyEnabled: boolean; status: string
  homeAvailableAt: string | null; currentRaidId: string | null; raid: Projection | null
  isHome: boolean; canReadyUp: boolean
  readyUpSignalCost: number
  hubResidents?: {
    slot: string
    displayName: string
    callsign?: string | null
    status: string
    homeAvailableAt: string | null
  }[] | null
  myLastExtractedLoot: ItemView[]
  comms?: { sequence: number; at: string; kind: string; text: string }[]
  serverTime: string
  lastReturnSummary?: ReturnSummaryView | null
  fullJournal?: HandlerJournalEntryView[] | null
  coins?: number
  stashValue?: number
  stashCount?: number
  stashCapacity?: number
  stash?: ItemView[] | null
  stashGroups?: StashGroupView[] | null
  equippedWeapon?: OwnedWeapon | null
  ownedWeapons?: OwnedWeapon[] | null
  supplyStock?: OwnedSupplyStack[] | null
  stagedSupplies?: StagedSupplyItem[] | null
  shopCatalog?: ShopCatalogView | null
  lastTopItemAppraisal?: ItemAppraisalView | null
  signalCurrent?: number
  signalMax?: number
  secretHiddenPocketInstanceId?: string | null
  primaryTrait: string
  latestPreparationDecisions?: { at: string; kind: string; text: string }[] | null
  hubErrand?: string | null
  traderStock?: TraderStockView | null
  stats?: RaiderStatsView | null
  shield?: OwnedShieldView | null
  currentThread?: ActivityThreadView | null
  pendingEconomyNudge?: string | null
  technicalJournal?: HandlerJournalEntryView[] | null
  activityEvents?: HandlerJournalEntryView[] | null
  journalCursor?: { raiderId: string; lastSequence: number; retentionFloorSequence: number } | null
  now?: NowView | null
  loadout?: LoadoutView | null
  actionAvailability?: ActionAvailabilityView[] | null
  nextSignalAt?: string | null
}
type PagedCommsResponse = {
  entries: HandlerJournalEntryView[]
  totalCount: number
  nextSequence: number
  hasMore: boolean
  cursor?: HandlerProjection['journalCursor']
  snapshotReset?: string | null
  snapshot?: HandlerProjection | null
}
type OwnedShieldView = {
  tier: string; catalogId: string | null; name: string | null; color: string | null
  durability: number; maxDurability: number; maxCharge: number; mitigationPercent: number
}
type HandlerSupportActionResponse = {
  commandId: string
  actionType: string
  success: boolean
  message: string
  remainingSignal: number
  outcome?: string | null
}
type DesignateHiddenPocketResponse = {
  commandId: string
  itemInstanceId?: string | null
  success: boolean
  message: string
}
type AuthSession = {
  state: 'anonymous' | 'age-required' | 'capacity-full' | 'recovery-required' | 'complete-signin' | 'authenticated'
  accountId?: string
  gameplayMode?: 'Off' | 'AllowList' | 'Everyone'
  gameplayAccessEnabled?: boolean
  projection?: HandlerProjection | null
}

const developmentIdentities = [
  { slot: 'raider-one', name: 'Mira "Refund" Malone' },
  { slot: 'raider-two', name: 'Dev "Wet Socks" Kowalski' },
  { slot: 'raider-003', name: 'Desperanza Raider 003' },
  { slot: 'raider-004', name: 'Desperanza Raider 004' },
  { slot: 'raider-005', name: 'Desperanza Raider 005' },
  { slot: 'raider-006', name: 'Desperanza Raider 006' },
  { slot: 'raider-007', name: 'Desperanza Raider 007' },
] as const
type DevelopmentSlot = typeof developmentIdentities[number]['slot']

const expectedRulesVersion = 'desperanza-bal-4-arm3-econ3b-ko1-life1a-v1'
const supportedRulesVersions = new Set([
  expectedRulesVersion,
  'desperanza-bal-4-arm3-econ3b-ko1-v1',
])
const isSupportedRulesVersion = (value: unknown) =>
  typeof value === 'string' && supportedRulesVersions.has(value)
const requestedIdentity = new URLSearchParams(window.location.search).get('handler')
const slot = ref<DevelopmentSlot>(requestedIdentity === 'two' ? 'raider-two' : 'raider-one')
const session = shallowRef<HandlerAccess | null>(null)
const handlerProjection = ref<HandlerProjection | null>(null)
const projection = ref<Projection | null>(null)
const error = ref('')
const connecting = ref(false)
const readyUpPending = ref(false)
let readyUpIntent: { sessionKey: string; commandId: string } | null = null
let dischargeIntent: { sessionKey: string; recoveryDeadline: string; commandId: string } | null = null
const authState = ref<AuthSession['state']>('anonymous')
const providers = ref({ microsoft: false, google: false, development: false })
const observationCohortPending = ref(false)
const observationCohortStarted = ref(false)
const ageConfirmed = ref(false)
const serverReady = ref(false)
const serverEnvironment = ref('UNKNOWN')
const serverPersistence = ref('Unknown')
const liveRaiderCap = ref(200)
const worldRaidCapacity = ref(2)
const gameplayEndpointsEnabled = ref(false)
const gameplayAccessEnabled = ref(false)
const gameplayMode = ref<'Off' | 'AllowList' | 'Everyone'>('Off')
const gameplayEnabled = computed(() =>
  gameplayEndpointsEnabled.value
  && (!session.value ? gameplayMode.value === 'Everyone' : gameplayAccessEnabled.value))
const accountId = ref('')
const serverStatus = ref('Checking game server')
const aiStatus = ref<{ generator: string; available: boolean; mode: string } | null>(null)
const transport = ref<LiveTransportState>('Disconnected')
const connectionLabel = computed(() => liveConnectionLabel(transport.value))
const connectionTone = computed(() => liveConnectionTone(transport.value))
const now = ref(Date.now())
const journalEntries = ref<HandlerJournalEntryView[]>([])
const commsUnread = ref(false)
const journalSyncState = ref<'idle' | 'syncing' | 'error'>('idle')
const { activeTab, selectTab } = useMobileTabs()
const documentVisible = ref(document.visibilityState === 'visible')
const motionReady = ref(false)
const motionSuspended = ref(true)
const motionRevision = ref(0)
const motionJournalEligible = ref(false)
const motionReconciliationRequired = ref(false)
const reducedMotionMedia = window.matchMedia('(prefers-reduced-motion: reduce)')
const reducedMotion = ref(reducedMotionMedia.matches)
const motionEnabled = computed(() =>
  documentVisible.value && motionReady.value && !motionSuspended.value
  && !reducedMotion.value)
const knockoutMotionToken = ref(0)
const knockoutMotionRaidId = ref<string | null>(null)
const knockoutLostItems = ref<ItemView[]>([])
watch(motionEnabled, enabled => {
  if (enabled) return
  knockoutMotionToken.value = 0
  knockoutMotionRaidId.value = null
  knockoutLostItems.value = []
})
let serverOffset = 0
let connection: HubConnection | null = null
let liveRaidId: string | null = null
let liveGeneration = 0
let gameplayEpoch = 0
let sessionRefreshSequence = 0
let sessionMetadataStale = false
let journalSyncInFlight = false
let journalConsumerKey: string | null = null
let journalCursor: number | null = null
let refreshTimer: ReturnType<typeof setInterval> | undefined
let displayTimer: ReturnType<typeof setInterval> | undefined

const me = computed(() => projection.value?.players.find(player => player.playerId === session.value?.playerId))
const stashGroups = computed(() => handlerProjection.value?.stashGroups ?? [])
const coins = computed(() => handlerProjection.value?.coins ?? 0)
const stashCount = computed(() => handlerProjection.value?.stashCount ?? 0)
const stashCapacity = computed(() => handlerProjection.value?.stashCapacity ?? 120)
const stashValue = computed(() => handlerProjection.value?.stashValue ?? 0)
const backpackCount = computed(() => handlerProjection.value?.isHome
  ? 0
  : projection.value?.myInventory.length ?? 0)
const raidBackpackValue = computed(() => handlerProjection.value?.isHome
  ? 0
  : (projection.value?.myInventory ?? [])
      .reduce((total, item) => total + item.value, 0))
const actionAvailability = computed(() => handlerProjection.value?.actionAvailability ?? [])
const currentNow = computed<NowView>(() => handlerProjection.value?.now ?? {
  phase: handlerProjection.value?.isHome ? 'Hub' : 'Raid activity',
  sentence: handlerProjection.value?.isHome
    ? 'I am in Desperanza until the next departure.'
    : 'I am moving through the current phase.',
  progressPermille: 0,
  progressKind: 'time',
  endsAt: handlerProjection.value?.isHome
    ? handlerProjection.value.homeAvailableAt
    : me.value?.activityEndsAt ?? null,
  startedAt: null,
})
const isDevelopment = computed(() => serverEnvironment.value === 'DEVELOPMENT')

// G5 Survival & Handler Support state
const supportActionPending = ref(false)
const supportPendingAction = ref<string | null>(null)
const supportActionFeedback = ref('')
const supportActionError = ref(false)
const actionReceipts = ref<Record<string, ActionReceipt>>({})
const pocketActionPending = ref(false)
const pocketFeedback = ref('')
const appraisalPending = ref(false)
const appraisalItemId = ref<string | null>(null)
const appraisalResult = ref<ItemAppraisalView | null>(null)
const appraisalError = ref('')
let supportActionSequence = 0
let pocketActionSequence = 0
let appraisalSequence = 0
let appraisalOriginKey = ''

const isRaidActive = computed(() => !!projection.value && me.value?.activity !== 'Extracted' && me.value?.activity !== 'KnockedOut')
const signalCurrent = computed(() => handlerProjection.value?.signalCurrent ?? 3)
const signalMax = computed(() => handlerProjection.value?.signalMax ?? 9)

const condition = computed(() => projectCondition({
  isHome: handlerProjection.value?.isHome ?? false,
  raid: projection.value,
  lastReturnSummary: handlerProjection.value?.lastReturnSummary,
}))
const lifetimeStats = computed(() => handlerProjection.value?.stats?.total ?? null)
const lifetimeCredits = computed(() => {
  const economy = handlerProjection.value?.stats?.economy
  return (economy?.coinsFromSales ?? 0) +
    (economy?.coinsFromWeaponLiquidations ?? 0)
})
const ownedShield = computed(() => handlerProjection.value?.shield ?? null)
const myHiddenPocketInstanceId = computed(() =>
  projection.value?.myHiddenPocketInstanceId
  ?? handlerProjection.value?.secretHiddenPocketInstanceId
  ?? null)
const activeFieldSupplies = computed(() => projection.value?.myFieldSupplies ?? [])
const activeSupplyNames = computed(() => activeFieldSupplies.value
  .map(item => `${item.name} ${item.quantity}`)
  .join(' · '))
const nearbyRaiders = computed(() => projectPresence({
  isHome: handlerProjection.value?.isHome ?? false,
  ownerSlot: handlerProjection.value?.slot ?? session.value?.slot,
  ownerPlayerId: session.value?.playerId,
  hubResidents: handlerProjection.value?.hubResidents,
  raidPlayers: projection.value?.players,
  activeExtractionParticipantIds: projection.value?.activeExtractionParticipantIds,
}))
// Only a live raid has a shared world; at Home the stale raid projection is never read.
const aroundMe = computed(() => {
  const raid = projection.value
  if (!raid || (handlerProjection.value?.isHome ?? true) || raid.status === 'Completed') return null
  return projectAroundMe({
    ownerPlayerId: session.value?.playerId,
    players: raid.players,
    activeExtractionParticipantIds: raid.activeExtractionParticipantIds,
    locations: raid.locations,
    opportunities: raid.opportunities,
    robot: raid.robot,
    hazardWarnings: raid.hazardWarnings,
    deadlineStage: raid.deadlineStage,
  })
})

async function triggerSupportAction(actionType: 'CallExtract' | 'DepartExtraction' | 'Calm' | 'Pressure' | 'Spend' | 'Save') {
  const access = session.value
  if (!access || supportActionPending.value) return
  const requestSequence = ++supportActionSequence
  const action = actionType === 'DepartExtraction' ? 'Board' : actionType
  supportActionPending.value = true
  supportPendingAction.value = action
  supportActionFeedback.value = ''
  supportActionError.value = false
  const commandId = `support:${crypto.randomUUID()}`
  actionReceipts.value[action] = {
    state: 'accepted',
    text: 'Accepted by the console. Waiting for the server receipt.',
    commandId,
  }
  try {
    const res = await request<HandlerSupportActionResponse>('/api/dev/handler/support/action', access, {
      method: 'POST',
      body: JSON.stringify({ commandId, actionType })
    })
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== access.sessionKey
      || !gameplayAccessEnabled.value) return
    supportActionFeedback.value = res.message
    supportActionError.value = !res.success
    actionReceipts.value[action] = {
      state: !res.success ? 'rejected' : res.outcome === 'pending' ? 'pending' : 'applied',
      text: res.success
        ? res.outcome === 'pending'
          ? 'Accepted. It is waiting for the next economy decision.'
          : acceptedActionText(action)
        : rejectedActionText(res.message),
      remainingSignal: res.remainingSignal,
      commandId,
    }
    await refreshProjection()
    setTimeout(() => {
      if (requestSequence === supportActionSequence
        && session.value?.sessionKey === access.sessionKey
        && supportActionFeedback.value === res.message) {
        supportActionFeedback.value = ''
      }
    }, 6000)
  } catch (cause) {
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== access.sessionKey) return
    if (isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    }
    supportActionError.value = true
    supportActionFeedback.value = cause instanceof Error ? cause.message : 'Support action failed'
    actionReceipts.value[action] = {
      state: 'rejected',
      text: rejectedActionText(supportActionFeedback.value),
      commandId,
    }
  } finally {
    if (requestSequence === supportActionSequence
      && session.value?.sessionKey === access.sessionKey) {
      supportActionPending.value = false
      supportPendingAction.value = null
    }
  }
}

async function designatePocket(itemInstanceId: string | null) {
  const access = session.value
  if (!access || pocketActionPending.value) return
  const requestSequence = ++pocketActionSequence
  pocketActionPending.value = true
  pocketFeedback.value = ''
  const commandId = `pocket:${crypto.randomUUID()}`
  try {
    const res = await request<DesignateHiddenPocketResponse>(
      '/api/dev/handler/pocket/designate',
      access,
      {
        method: 'POST',
        body: JSON.stringify({ commandId, itemInstanceId }),
      },
    )
    if (requestSequence !== pocketActionSequence
      || session.value?.sessionKey !== access.sessionKey
      || !gameplayAccessEnabled.value) return
    pocketFeedback.value = itemInstanceId
      ? `${res.message} The item is protected if the raid ends badly.`
      : `${res.message} No item is protected.`
    await refreshProjection()
  } catch (cause) {
    if (requestSequence !== pocketActionSequence
      || session.value?.sessionKey !== access.sessionKey) return
    if (isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    }
    pocketFeedback.value = cause instanceof Error
      ? cause.message
      : 'Pocket designation failed.'
  } finally {
    if (requestSequence === pocketActionSequence
      && session.value?.sessionKey === access.sessionKey) {
      pocketActionPending.value = false
    }
  }
}

async function appraiseItem(catalogId: string) {
  const access = session.value
  if (!access || appraisalPending.value) return
  const originKey = appraisalContextKey(handlerProjection.value)
  if (!originKey) {
    appraisalError.value = 'The appraisal item is no longer visible.'
    return
  }
  const requestSequence = ++appraisalSequence
  appraisalOriginKey = originKey
  appraisalPending.value = true
  appraisalItemId.value = catalogId
  appraisalResult.value = null
  appraisalError.value = ''
  try {
    const result = await request<ItemAppraisalView>(
      '/api/dev/handler/item/appraise',
      access,
      {
        method: 'POST',
        body: JSON.stringify({ catalogId }),
      },
    )
    if (requestSequence !== appraisalSequence
      || session.value?.sessionKey !== access.sessionKey
      || !gameplayAccessEnabled.value
      || originKey !== appraisalContextKey(handlerProjection.value)) return
    appraisalResult.value = result
  } catch (cause) {
    if (requestSequence !== appraisalSequence
      || session.value?.sessionKey !== access.sessionKey) return
    if (isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    }
    appraisalError.value = cause instanceof Error
      ? cause.message
      : 'The appraisal could not be completed.'
  } finally {
    if (requestSequence === appraisalSequence
      && session.value?.sessionKey === access.sessionKey) {
      appraisalPending.value = false
      appraisalItemId.value = null
    }
  }
}

function clearAppraisal() {
  if (typeof appraisalSequence === 'number') {
    appraisalSequence++
    appraisalOriginKey = ''
    appraisalOriginKey = ''
    appraisalPending.value = false
    appraisalItemId.value = null
    appraisalResult.value = null
    appraisalError.value = ''
  }
}

function appraisalContextKey(value: HandlerProjection | null) {
  if (!value) return ''
  const items = value.isHome
    ? (value.stashGroups ?? []).flatMap(group =>
      group.instanceIds.map(instanceId => `${group.catalogId}:${instanceId}`))
    : (value.raid?.myInventory ?? []).map(item =>
      `${item.catalogId}:${item.instanceId}`)
  return `${value.isHome ? 'home' : 'raid'}:${value.currentRaidId ?? ''}:${items.sort().join('|')}`
}

function useHandlerAction(action: string) {
  if (action === 'ReadyUp') {
    void readyUp()
    return
  }
  if (action === 'Board') {
    void triggerSupportAction('DepartExtraction')
    return
  }
  if (action === 'Discharge') {
    void discharge()
    return
  }
  if (action === 'CallExtract' || action === 'Calm' || action === 'Pressure' ||
      action === 'Spend' || action === 'Save') {
    void triggerSupportAction(action)
  }
}

function openGear() {
  selectTab('gear')
  requestAnimationFrame(() => {
    document.getElementById('equipped-gear')?.scrollIntoView({
      behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
      block: 'start',
    })
  })
}

function openRecords() {
  selectTab('records')
  requestAnimationFrame(() => {
    document.querySelector<HTMLElement>('.records-screen')?.scrollIntoView({
      behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
      block: 'start',
    })
  })
}

function acceptedActionText(action: string) {
  return action === 'ReadyUp'
    ? 'Ready Up applied. The Raider is queued for the next eligible admission.'
    : action === 'Discharge'
      ? 'Discharge applied. The Raider left the Medical Wing and resumed paced preparation.'
    : action === 'CallExtract'
      ? 'The vehicle request was applied. Safe arrival is still not guaranteed.'
      : action === 'Board'
        ? 'Boarding was applied. The Raider is leaving the field.'
        : action === 'Calm'
          ? 'Calm was applied. The next decision may favor leaving.'
          : action === 'Pressure'
            ? 'Pressure was applied. The next decision may favor another find.'
            : action === 'Spend'
              ? 'Spend was applied at the next autonomous economy decision.'
              : 'Save was applied at the next autonomous economy decision.'
}

function rejectedActionText(message: string) {
  if (message.includes('AlreadyRecovered')) return 'The Raider is already out of the Medical Wing. No Signal was spent.'
  if (message.includes('RecoveryTimedOut')) return 'The recovery timeout won. No Signal was spent.'
  if (message.includes('InsufficientSignal')) return 'Not enough Signal. Wait for the next point.'
  if (message.includes('HandlerActionPending')) return 'A previous Signal is still resolving.'
  if (message.includes('ExtractionAlreadyInProgress')) return 'Extraction is already requested.'
  if (message.includes('ExtractionVehicleNotArrived')) return 'The vehicle is not here yet.'
  if (message.includes('RaiderNotInRaid')) return 'Field actions open only during a raid.'
  return 'The server rejected the Signal. No outcome was guaranteed.'
}

function isUnauthorized(cause: unknown): boolean {
  if (!(cause instanceof Error)) return false
  if ('status' in cause &&
    (cause as Error & { status?: unknown }).status === 401) return true
  return /\b401\b|unauthorized/iu.test(cause.message)
}

function clearSession(_targetSlot?: string, message?: string) {
  supportActionSequence++
  pocketActionSequence++
  sessionRefreshSequence++
  gameplayEpoch++
  liveGeneration++
  session.value = null
  accountId.value = ''
  gameplayAccessEnabled.value = false
  handlerProjection.value = null
  projection.value = null
  journalEntries.value = []
  journalSyncState.value = 'idle'
  journalConsumerKey = null
  journalCursor = null
  motionReady.value = false
  motionSuspended.value = true
  motionRevision.value = 0
  knockoutMotionToken.value = 0
  knockoutMotionRaidId.value = null
  knockoutLostItems.value = []
  readyUpIntent = null
  dischargeIntent = null
  actionReceipts.value = {}
  readyUpPending.value = false
  supportActionPending.value = false
  supportPendingAction.value = null
  supportActionFeedback.value = ''
  supportActionError.value = false
  pocketActionPending.value = false
  pocketFeedback.value = ''
  if (typeof appraisalSequence === 'number') {
    appraisalSequence++
    appraisalOriginKey = ''
    appraisalPending.value = false
    appraisalItemId.value = null
    appraisalResult.value = null
    appraisalError.value = ''
  }
  void stopOwnedConnection(connection, () => {
    connection = null
    liveRaidId = null
  }).catch(cause => console.error('Unable to stop the released live connection', cause))
  transport.value = 'Disconnected'
  if (message !== undefined) {
    error.value = message
  }
}

const equippedWeapon = computed(() => handlerProjection.value?.equippedWeapon ?? null)
const ownedWeapons = computed(() => handlerProjection.value?.ownedWeapons ?? [])
const primaryTrait = computed(() => handlerProjection.value?.primaryTrait ?? 'Unknown')
const stagedSupplies = computed(() => handlerProjection.value?.stagedSupplies ?? [])

function selectMobileTab(tab: MobileTabId) {
  selectTab(tab)
  requestAnimationFrame(() => {
    const raid = document.querySelector<HTMLElement>('.raid')
    if (raid && window.matchMedia('(max-width: 640px)').matches) {
      window.scrollTo({
        top: Math.max(0, window.scrollY + raid.getBoundingClientRect().top - 8),
        behavior: 'auto',
      })
    }
  })
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function assertCurrentProjection(value: unknown): asserts value is Projection {
  if (!isRecord(value) || !isSupportedRulesVersion(value.rulesVersion)
    || !isRecord(value.robot) || !Array.isArray(value.opportunities)
    || typeof value.myHealth !== 'number' || typeof value.myMaxHealth !== 'number'
    || !Array.isArray(value.players) || !Array.isArray(value.locations)
    || (value.events !== undefined && !Array.isArray(value.events))
    || !Array.isArray(value.encounters)
    || !Array.isArray(value.myInventory) || !Array.isArray(value.myExtractedLoot)) {
    throw new Error(`The API returned an incompatible raid snapshot. Restart the AFK Raiders server from this repository; the client requires ${expectedRulesVersion}.`)
  }
}

async function verifyServerVersion(isCurrent: () => boolean = () => true) {
  let status: unknown
  try {
    status = await request<unknown>('/health', null)
  } catch (cause) {
    const detail = cause instanceof Error ? ` (${cause.message})` : ''
    throw new Error(`Can't reach the matching game server${detail}. Check the deployed service or local server.`)
  }
  if (!isRecord(status) || !isSupportedRulesVersion(status.rulesVersion)) {
    const reported = isRecord(status) && typeof status.rulesVersion === 'string'
      ? ` The server reports ${status.rulesVersion}.` : ''
    throw new Error(`This web client needs ${expectedRulesVersion}.${reported} Restart the server from this repository, then reload the page.`)
  }
  if (typeof status.environment !== 'string' || typeof status.gameplayEndpointsEnabled !== 'boolean'
    || !['Off', 'AllowList', 'Everyone'].includes(String(status.gameplayMode))) {
    throw new Error('The server returned invalid environment metadata.')
  }
  if (!isCurrent()) return
  serverEnvironment.value = status.environment.toUpperCase()
  serverPersistence.value = typeof status.statePersistence === 'string' ? status.statePersistence : 'Unknown'
  liveRaiderCap.value = typeof status.liveRaiderCap === 'number' ? status.liveRaiderCap : 200
  worldRaidCapacity.value = typeof status.worldRaidCapacity === 'number' ? status.worldRaidCapacity : 2
  gameplayEndpointsEnabled.value = status.gameplayEndpointsEnabled
  gameplayMode.value = status.gameplayMode as 'Off' | 'AllowList' | 'Everyone'
}

async function verifyGameplayRuntime() {
  const runtime = await request<unknown>('/api/gameplay/status', session.value)
  if (!isRecord(runtime) || !isSupportedRulesVersion(runtime.rulesVersion)) {
    throw new Error('The gameplay endpoint does not match the verified server version.')
  }
  if (isRecord(runtime.ai) && typeof runtime.ai.generator === 'string') {
    aiStatus.value = {
      generator: runtime.ai.generator,
      available: Boolean(runtime.ai.available),
      mode: String(runtime.ai.mode ?? 'Unavailable')
    }
  }
}

async function csrfToken(): Promise<string> {
  const response = await fetch('/api/auth/csrf')
  if (!response.ok) throw new Error(`Unable to obtain antiforgery token (${response.status})`)
  const value: unknown = await response.json()
  if (!isRecord(value) || typeof value.token !== 'string') throw new Error('Invalid antiforgery response')
  return value.token
}

async function request<T>(path: string, access: HandlerAccess | null, init: RequestInit = {}): Promise<T> {
  const epoch = gameplayEpoch
  const gameplayRequest = access !== null && path.startsWith('/api/dev/')
  const sessionKey = access?.sessionKey ?? null
  const headers = new Headers(init.headers)
  if (init.method && !['GET', 'HEAD', 'OPTIONS'].includes(init.method.toUpperCase()))
    headers.set('X-CSRF-TOKEN', await csrfToken())
  if (access !== null &&
    (session.value?.sessionKey !== sessionKey || gameplayEpoch !== epoch))
    throw new Error('Session access changed before the request was sent.')
  if (init.body) headers.set('Content-Type', 'application/json')
  const response = await fetch(path, { ...init, headers })
  if (!response.ok) {
    let reason = `Request failed (${response.status})`
    if (response.headers.get('content-type')?.includes('application/json')) {
      const body: unknown = await response.json()
      if (isRecord(body) && typeof body.error === 'string') reason = body.error
    }
    if (gameplayRequest && access && (response.status === 403 || response.status === 404)
      && session.value?.sessionKey === access.sessionKey) {
      try {
        await refreshSession(access)
      } catch (cause) {
        if (session.value?.sessionKey === access.sessionKey)
          error.value = cause instanceof Error ? cause.message : 'Unable to revalidate sign-in'
      }
    }
    throw Object.assign(new Error(reason), { status: response.status })
  }
  const value = await response.json() as T
  if (gameplayRequest &&
    (epoch !== gameplayEpoch || session.value?.sessionKey !== sessionKey))
    throw new Error('Gameplay access changed while the request was in progress.')
  return value
}

async function syncPrivateJournal(access: HandlerAccess) {
  const requestEpoch = gameplayEpoch
  if (journalSyncInFlight || !gameplayEnabled.value
    || !session.value || session.value.sessionKey !== access.sessionKey
    || !accountId.value) return
  journalSyncInFlight = true
  journalSyncState.value = 'syncing'
  const initialSync = journalCursor === null
  let catchUpEncountered = false
  if (initialSync) motionJournalEligible.value = false
  try {
    const consumerKey = `${accountId.value}:${access.sessionKey}`
    if (journalConsumerKey !== consumerKey) {
      journalConsumerKey = consumerKey
      journalCursor = null
      journalEntries.value = []
      journalSyncState.value = 'idle'
    }
    let cursor = journalCursor
    while (session.value?.sessionKey === access.sessionKey && gameplayEnabled.value) {
      const query = cursor === null ? '' : `?sinceSequence=${encodeURIComponent(cursor)}&limit=200`
      const page = await request<PagedCommsResponse>(
        `/api/dev/handler/comms${query}`, access)
      if (page.snapshotReset) {
        catchUpEncountered = true
        motionSuspended.value = true
        motionJournalEligible.value = false
        if (page.snapshot) acceptProjection(page.snapshot, access, false)
        journalEntries.value = mergeJournal(
          [],
          page.snapshot?.fullJournal ?? page.entries,
        )
        cursor = page.nextSequence
      } else {
        journalEntries.value = mergeJournal(journalEntries.value, page.entries)
        motionJournalEligible.value = !initialSync
          && cursor !== null
          && motionEnabled.value
          && page.entries.length > 0
        cursor = page.nextSequence
      }
      journalCursor = cursor
      if (!page.hasMore) break
    }
    syncActionReceipts()
    journalSyncState.value = 'idle'
  } catch (cause) {
    if (session.value?.sessionKey === access.sessionKey &&
      requestEpoch === gameplayEpoch) {
      if (isUnauthorized(cause)) {
        clearSession(access.slot, 'Your session expired. Please sign in again.')
        authState.value = 'anonymous'
        return
      }
      journalSyncState.value = 'error'
      error.value = cause instanceof Error
        ? `Private journal sync failed: ${cause.message}`
        : 'Private journal sync failed.'
    }
  } finally {
    journalSyncInFlight = false
    void nextTick(() => {
      motionJournalEligible.value = false
      if (catchUpEncountered) {
        motionSuspended.value = false
        motionReconciliationRequired.value = false
      }
    })
  }
}

function syncActionReceipts() {
  for (const [action, receipt] of Object.entries(actionReceipts.value)) {
    if (!receipt.commandId) continue
    const latest = latestActionReceiptEntry(
      journalEntries.value,
      receipt.commandId,
      action,
      isDevelopment.value,
    )
    if (!latest) continue
    const outcome = actionReceiptOutcome(latest)
    if (outcome === 'pending') {
      actionReceipts.value[action] = {
        ...receipt,
        state: 'pending',
        text: action === 'ReadyUp'
          ? 'Ready Up is committed and waiting for the next eligible admission.'
          : 'Accepted. It is waiting for the next autonomous economy decision.',
      }
    } else if (outcome === 'expired') {
      actionReceipts.value[action] = {
        ...receipt,
        state: 'expired',
        text: 'The Signal expired before it could apply. Any credited Signal is shown in the top bar.',
      }
    } else if (outcome === 'rejected') {
      actionReceipts.value[action] = {
        ...receipt,
        state: 'rejected',
        text: latest.receiptOutcome === 'insufficient_signal'
          ? 'Not enough Signal. Wait for the next point.'
          : rejectedActionText(
              latest.factsText ?? latest.text ?? latest.sourceEventId,
            ),
      }
    } else if (outcome === 'applied') {
      actionReceipts.value[action] = {
        ...receipt,
        state: 'applied',
        text: acceptedActionText(action),
        remainingSignal: handlerProjection.value?.signalCurrent,
      }
    }
  }
}

function retryJournalSync() {
  if (session.value) void syncPrivateJournal(session.value)
}

async function reconcilePollingTransport() {
  liveGeneration++
  await stopOwnedConnection(connection, () => {
    connection = null
    liveRaidId = null
    transport.value = 'At home - polling'
    error.value = clearLiveWarning(error.value)
  })
}

function acceptProjection(
  value: HandlerProjection,
  access: HandlerAccess,
  syncJournal = true,
) {
  if (!gameplayAccessEnabled.value || !session.value || session.value.sessionKey !== access.sessionKey || (projection.value && value.raid
    && value.raid.raidId === projection.value.raidId && value.raid.revision < projection.value.revision)) return
  if (value.raid) assertCurrentProjection(value.raid)
  if (typeof appraisalOriginKey === 'string'
    && appraisalOriginKey
    && appraisalOriginKey !== appraisalContextKey(value)) {
    appraisalSequence++
    appraisalPending.value = false
    appraisalItemId.value = null
    appraisalResult.value = null
    appraisalError.value = ''
    appraisalOriginKey = ''
  }
  const previousProjection = handlerProjection.value
  const previousRaidBackpack = !previousProjection?.isHome
    ? projection.value?.myInventory ?? []
    : []
  const previousSettlementId = previousProjection?.lastReturnSummary?.raidId ?? null
  const shouldArmMotion = syncJournal
    && !!previousProjection
    && motionEnabled.value
  if (!syncJournal) motionJournalEligible.value = false
  else if (shouldArmMotion) motionJournalEligible.value = true
  else motionJournalEligible.value = false
  now.value = Date.now()
  serverOffset = Date.parse(value.serverTime) - now.value
  handlerProjection.value = value
  projection.value = value.raid

  if (value.fullJournal && value.fullJournal.length > 0) {
    journalEntries.value = mergeJournal(journalEntries.value, value.fullJournal)
  }
  const latestResult = value.lastReturnSummary
  if (latestResult?.raidResult) {
    journalEntries.value = journalEntries.value.map(entry =>
      !entry.raidResult &&
        entry.raidId === latestResult.raidId &&
        (entry.kind === 'ReturnedHome' || entry.kind === 'KnockedOutReturn')
        ? { ...entry, raidResult: latestResult.raidResult }
        : entry
    )
  }
  if (shouldArmMotion
    && latestResult?.raidResult?.outcome === 'KnockedOut'
    && latestResult.raidId !== previousSettlementId) {
    const pocketItemId = latestResult.pocketSalvagedItem?.instanceId ?? null
    knockoutLostItems.value = previousRaidBackpack
      .filter(item => item.instanceId !== pocketItemId)
      .map(item => ({ ...item }))
    knockoutMotionRaidId.value = latestResult.raidId
    knockoutMotionToken.value++
  }
  if (shouldArmMotion) motionRevision.value++
  syncActionReceipts()
  if (syncJournal && typeof syncPrivateJournal === 'function')
    void syncPrivateJournal(access)
  if (!previousProjection) {
    void nextTick(() => {
      if (documentVisible.value && !session.value) return
      motionReady.value = true
      motionSuspended.value = false
    })
  }
}

async function applySessionState(state: AuthSession, access: HandlerAccess, sequence: number) {
  const isCurrent = () => session.value?.sessionKey === access.sessionKey && sequence === sessionRefreshSequence
  if (state.state !== 'authenticated') {
    clearSession(access.slot, 'Your session expired. Please sign in again.')
    authState.value = state.state
    return
  }
  if (state.gameplayAccessEnabled === true && !state.projection)
    throw new Error('The server returned an invalid gameplay session.')
  const modeChanged = state.gameplayMode !== undefined && state.gameplayMode !== gameplayMode.value
  const allowed = state.gameplayAccessEnabled === true
  const accessChanged = allowed !== gameplayAccessEnabled.value
  const previousAccountId = accountId.value
  accountId.value = state.accountId ?? ''
  if (previousAccountId && previousAccountId !== accountId.value) {
    supportActionSequence++
    pocketActionSequence++
    actionReceipts.value = {}
    readyUpPending.value = false
    supportActionPending.value = false
    supportPendingAction.value = null
    supportActionFeedback.value = ''
    supportActionError.value = false
    pocketActionPending.value = false
    pocketFeedback.value = ''
    appraisalSequence++
    appraisalPending.value = false
    appraisalItemId.value = null
    appraisalResult.value = null
    appraisalError.value = ''
  }
  if (state.gameplayMode) gameplayMode.value = state.gameplayMode
  if (!allowed) {
    supportActionSequence++
    pocketActionSequence++
    gameplayEpoch++
    liveGeneration++
    gameplayAccessEnabled.value = false
    handlerProjection.value = null
    projection.value = null
    journalEntries.value = []
    journalConsumerKey = null
    journalCursor = null
    readyUpIntent = null
    dischargeIntent = null
    actionReceipts.value = {}
    readyUpPending.value = false
    supportActionPending.value = false
    supportPendingAction.value = null
    supportActionFeedback.value = ''
    supportActionError.value = false
    pocketActionPending.value = false
    pocketFeedback.value = ''
    aiStatus.value = null
    void stopOwnedConnection(connection, () => {
      connection = null
      liveRaidId = null
      transport.value = 'Disconnected'
      error.value = clearLiveWarning(error.value)
    }).catch(cause => console.error('Unable to stop the released live connection', cause))
  }
  sessionMetadataStale ||= modeChanged || accessChanged
  const refreshMetadata = sessionMetadataStale
  if (refreshMetadata) {
    await verifyServerVersion(isCurrent)
    if (isCurrent()) sessionMetadataStale = false
  }
  if (!isCurrent()) return
  gameplayAccessEnabled.value = allowed
  if (gameplayAccessEnabled.value && state.projection) {
    session.value = { ...access, slot: state.projection.slot, playerId: state.projection.playerId }
    acceptProjection(state.projection, access)
    if (state.projection.isHome || !state.projection.raid) {
      await reconcilePollingTransport()
    }
    if (gameplayEnabled.value && refreshMetadata) {
      try {
        await verifyGameplayRuntime()
      } catch (cause) {
        if (isUnauthorized(cause) &&
          session.value?.sessionKey === access.sessionKey &&
          sequence === sessionRefreshSequence) {
          clearSession(access.slot, 'Your session expired. Please sign in again.')
          authState.value = 'anonymous'
          return
        }
        throw cause
      }
      if (!isCurrent() || !gameplayEnabled.value) return
      if (state.projection.raid && !state.projection.isHome) void connectLive()
    }
  }
}

async function refreshSession(access: HandlerAccess) {
  const sequence = ++sessionRefreshSequence
  let state: AuthSession
  try {
    state = await request<AuthSession>('/api/auth/session', access)
  } catch (cause) {
    if (session.value?.sessionKey === access.sessionKey && sequence === sessionRefreshSequence
      && isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      authState.value = 'anonymous'
      return
    }
    throw cause
  }
  if (session.value?.sessionKey !== access.sessionKey || sequence !== sessionRefreshSequence) return
  await applySessionState(state, access, sequence)
}

async function refreshProjection() {
  const access = session.value
  if (!access) return
  const requestEpoch = gameplayEpoch
  const reconciliation = motionReconciliationRequired.value
  if (reconciliation) motionSuspended.value = true
  if (!gameplayEnabled.value || sessionMetadataStale) {
    try {
      await refreshSession(access)
    } catch (cause) {
      error.value = cause instanceof Error ? cause.message : 'Unable to refresh sign-in'
    }
    return
  }
  try {
    const value = await request<HandlerProjection>('/api/dev/handler', access)
    if (session.value?.sessionKey !== access.sessionKey || !gameplayEnabled.value) return
    acceptProjection(value, access, !reconciliation)
    if (reconciliation) {
      void syncPrivateJournal(access)
      await nextTick()
      motionSuspended.value = false
      motionReconciliationRequired.value = false
    }
    if (value.raid && !value.isHome && liveRaidId !== value.raid.raidId) void connectLive()
    if (value.isHome || !value.raid) {
      await reconcilePollingTransport()
    }
  } catch (cause) {
    if (session.value?.sessionKey === access.sessionKey &&
      requestEpoch === gameplayEpoch) {
      if (isUnauthorized(cause)) {
        clearSession(access.slot, 'Your session expired. Please sign in again.')
        return
      } else {
        error.value = cause instanceof Error ? cause.message : 'Unable to refresh raid'
      }
    }
  }
}

async function connectLive() {
  const access = session.value
  const raidId = projection.value?.raidId
  if (!access || !raidId || liveRaidId === raidId) return
  const generation = ++liveGeneration
  try {
    await stopOwnedConnection(connection, () => {
      connection = null
      liveRaidId = raidId
    })
  } catch (cause) {
    if (generation === liveGeneration && session.value?.sessionKey === access.sessionKey && liveRaidId === raidId && !connection) {
      liveRaidId = null
      transport.value = 'Disconnected - polling'
      error.value = cause instanceof Error ? cause.message : 'Unable to stop the previous live connection'
    }
    return
  }
  if (generation !== liveGeneration || session.value?.sessionKey !== access.sessionKey || projection.value?.raidId !== raidId) {
    if (generation === liveGeneration && !connection && liveRaidId === raidId) liveRaidId = null
    return
  }
  let token: string
  try {
    token = await csrfToken()
  } catch (cause) {
    if (isUnauthorized(cause) &&
      generation === liveGeneration &&
      session.value?.sessionKey === access.sessionKey) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      authState.value = 'anonymous'
      return
    }
    if (generation === liveGeneration) {
      liveRaidId = null
      error.value = cause instanceof Error ? cause.message : 'Unable to protect live connection'
    }
    return
  }
  if (generation !== liveGeneration || session.value?.sessionKey !== access.sessionKey || projection.value?.raidId !== raidId) return
  const live = new HubConnectionBuilder()
    .withUrl(`/hubs/raid?raidId=${encodeURIComponent(raidId)}`, {
      headers: { 'X-CSRF-TOKEN': token },
    })
    .withAutomaticReconnect()
    .build()
  connection = live
  liveRaidId = raidId
  transport.value = 'Connecting'
  live.on('SnapshotChanged', () => {
    if (connection === live && session.value?.sessionKey === access.sessionKey) void refreshProjection()
  })
  live.onreconnecting(() => {
    if (connection === live && session.value?.sessionKey === access.sessionKey) {
      motionReconciliationRequired.value = true
      motionSuspended.value = true
      transport.value = 'Reconnecting - polling'
    }
  })
  live.onreconnected(() => {
    if (connection === live && session.value?.sessionKey === access.sessionKey) {
      transport.value = 'Connected live'
      error.value = clearLiveWarning(error.value)
      void refreshAsReconciliation()
    }
  })
  live.onclose(() => {
    if (session.value?.sessionKey === access.sessionKey && connection === live) {
      motionReconciliationRequired.value = true
      motionSuspended.value = true
      transport.value = 'Disconnected - polling'
      error.value = liveClosedMessage
      connection = null
      liveRaidId = null
    }
  })
  try {
    await live.start()
    if (connection === live && session.value?.sessionKey === access.sessionKey) {
      transport.value = 'Connected live'
      error.value = clearLiveWarning(error.value)
      await refreshProjection()
    }
  } catch (cause) {
    const stillOwned = connection === live
    if (stillOwned) {
      connection = null
      liveRaidId = null
    }
    if (stillOwned && session.value?.sessionKey === access.sessionKey) {
      if (isUnauthorized(cause)) {
        clearSession(access.slot, 'Your session expired. Please sign in again.')
        authState.value = 'anonymous'
        return
      }
      transport.value = 'Disconnected - polling'
      error.value = cause instanceof Error ? cause.message : 'Unable to connect live'
    }
  }
}

async function startDuty() {
  error.value = ''
  connecting.value = true
  try {
    await request('/api/auth/signout', null, { method: 'POST' })
    await request('/api/auth/development', null, {
      method: 'POST',
      body: JSON.stringify({ slot: slot.value }),
    })
    await restoreHandler()
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to sign in'
  } finally {
    connecting.value = false
  }
}

async function startObservationCohort() {
  error.value = ''
  observationCohortPending.value = true
  try {
    await request('/api/auth/development/observation-cohort', null, { method: 'POST' })
    observationCohortStarted.value = true
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to start observation cohort'
  } finally {
    observationCohortPending.value = false
  }
}

async function signInProvider(provider: 'microsoft' | 'google') {
  error.value = ''
  try {
    const token = await csrfToken()
    const form = document.createElement('form')
    form.method = 'POST'
    form.action = `/api/auth/signin/${provider}`
    const input = document.createElement('input')
    input.type = 'hidden'
    input.name = '__RequestVerificationToken'
    input.value = token
    form.append(input)
    document.body.append(form)
    form.submit()
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to start sign-in'
  }
}

async function completeAuth(path: string, body?: unknown) {
  error.value = ''
  connecting.value = true
  try {
    await request(path, null, { method: 'POST', ...(body ? { body: JSON.stringify(body) } : {}) })
    await restoreHandler()
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to complete sign-in'
  } finally {
    connecting.value = false
  }
}

async function endSession(action: 'signout' | 'revoke-all' | 'delete') {
  if (action === 'delete' && !window.confirm('Delete this account? You can recover it for 30 days.')) return
  if (action === 'revoke-all' && !window.confirm('Sign out all sessions?')) return
  const access = session.value
  const originSessionKey = access?.sessionKey ?? null
  const requestEpoch = gameplayEpoch
  const path = action === 'delete' ? '/api/auth/account'
    : action === 'revoke-all' ? '/api/auth/sessions/revoke-all' : '/api/auth/signout'
  try {
    await request(path, access, { method: action === 'delete' ? 'DELETE' : 'POST' })
    if (session.value?.sessionKey !== (originSessionKey ?? undefined) ||
      requestEpoch !== gameplayEpoch) return
    clearSession()
    authState.value = 'anonymous'
  } catch (cause) {
    if (isUnauthorized(cause) &&
      session.value?.sessionKey === (originSessionKey ?? undefined) &&
      requestEpoch === gameplayEpoch) {
      clearSession(undefined, 'Your session expired. Please sign in again.')
      authState.value = 'anonymous'
      return
    }
    error.value = cause instanceof Error ? cause.message : 'Unable to update account'
  }
}

async function toggleDuty() {
  const access = session.value
  const home = handlerProjection.value
  if (!access || !home) return
  const requestEpoch = gameplayEpoch
  error.value = ''
  try {
    const value = await request<HandlerProjection>('/api/dev/handler/duty', access, {
      method: 'PUT',
      body: JSON.stringify({ enabled: !home.dutyEnabled }),
    })
    if (requestEpoch !== gameplayEpoch ||
      session.value?.sessionKey !== access.sessionKey) return
    acceptProjection(value, access)
  } catch (cause) {
    if (isUnauthorized(cause) &&
      requestEpoch === gameplayEpoch &&
      session.value?.sessionKey === access.sessionKey) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    } else {
      error.value = cause instanceof Error ? cause.message : 'Unable to update autonomous duty'
    }
  }
}

async function discharge() {
  const access = session.value
  if (!access || supportActionPending.value) return
  const dischargeAction = actionAvailability.value.find(action => action.action === 'Discharge')
  if (!dischargeAction?.available || signalCurrent.value < dischargeAction.cost) return
  const requestSequence = ++supportActionSequence
  supportActionPending.value = true
  supportPendingAction.value = 'Discharge'
  supportActionFeedback.value = ''
  supportActionError.value = false
  const recoveryDeadline = currentNow.value.endsAt ?? currentNow.value.activity?.startedAt ?? access.sessionKey
  if (dischargeIntent?.sessionKey !== access.sessionKey
      || dischargeIntent.recoveryDeadline !== recoveryDeadline) {
    dischargeIntent = {
      sessionKey: access.sessionKey,
      recoveryDeadline,
      commandId: `discharge:${crypto.randomUUID()}`,
    }
  }
  const commandId = dischargeIntent.commandId
  actionReceipts.value.Discharge = {
    state: 'accepted',
    text: 'Discharge reached the server. Waiting for the recovery receipt.',
    commandId,
  }
  try {
    const response = await request<HandlerSupportActionResponse>(
      '/api/dev/handler/discharge',
      access,
      {
        method: 'POST',
        body: JSON.stringify({ commandId }),
      })
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== access.sessionKey
      || !gameplayAccessEnabled.value) return
    actionReceipts.value.Discharge = {
      state: response.success ? 'applied' : 'rejected',
      text: response.success
        ? acceptedActionText('Discharge')
        : rejectedActionText(response.message),
      remainingSignal: response.remainingSignal,
      commandId,
    }
    dischargeIntent = null
    await refreshProjection()
  } catch (cause) {
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== access.sessionKey) return
    if (isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    }
    if (isRecord(cause) && typeof cause.status === 'number') {
      dischargeIntent = null
    }
    const message = cause instanceof Error ? cause.message : 'Unable to discharge'
    actionReceipts.value.Discharge = {
      state: 'rejected',
      text: message,
      commandId,
    }
  } finally {
    if (requestSequence === supportActionSequence
      && session.value?.sessionKey === access.sessionKey) {
      supportActionPending.value = false
      supportPendingAction.value = null
    }
  }
}

async function readyUp() {
  const access = session.value
  if (!access || !handlerProjection.value?.canReadyUp || readyUpPending.value
    || signalCurrent.value < handlerProjection.value.readyUpSignalCost) return
  const originSessionKey = access.sessionKey
  const requestSequence = ++supportActionSequence
  readyUpPending.value = true
  error.value = ''
  if (readyUpIntent?.sessionKey !== access.sessionKey) {
    readyUpIntent = { sessionKey: access.sessionKey, commandId: crypto.randomUUID() }
  }
  const commandId = readyUpIntent.commandId
  actionReceipts.value.ReadyUp = {
    state: 'accepted',
    text: 'Ready Up reached the server. The next eligible admission is still required.',
    commandId,
  }
  try {
    const value = await request<HandlerProjection>('/api/dev/handler/ready-up', access, {
      method: 'POST',
      body: JSON.stringify({ commandId }),
    })
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== originSessionKey
      || !gameplayAccessEnabled.value) return
    acceptProjection(value, access)
    actionReceipts.value.ReadyUp = {
      state: 'applied',
      text: 'Ready Up applied. The Raider is queued for the next eligible admission.',
      commandId,
      remainingSignal: value.signalCurrent,
    }
    readyUpIntent = null
  } catch (cause) {
    if (requestSequence !== supportActionSequence
      || session.value?.sessionKey !== originSessionKey) return
    if (isUnauthorized(cause)) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
      return
    } else {
      error.value = cause instanceof Error ? cause.message : 'Unable to ready up'
    }
    actionReceipts.value.ReadyUp = {
      state: 'rejected',
      text: error.value || 'The server rejected Ready Up.',
      commandId,
    }
  } finally {
    if (requestSequence === supportActionSequence
      && session.value?.sessionKey === originSessionKey) {
      readyUpPending.value = false
    }
  }
}

async function restoreHandler() {
  let state = await request<AuthSession>('/api/auth/session', null)
  if (state.state === 'complete-signin') {
    await request('/api/auth/finish', null, { method: 'POST' })
    state = await request<AuthSession>('/api/auth/session', null)
  }
  authState.value = state.state
  if (state.state !== 'authenticated') return
  const access: HandlerAccess = {
    slot: state.projection?.slot ?? '', playerId: state.projection?.playerId ?? '', sessionKey: crypto.randomUUID(),
  }
  session.value = access
  await applySessionState(state, access, ++sessionRefreshSequence)
}

async function refreshAsReconciliation() {
  motionReconciliationRequired.value = true
  motionSuspended.value = true
  now.value = Date.now()
  try {
    await refreshProjection()
  } finally {
    await nextTick()
    if (documentVisible.value) motionSuspended.value = false
  }
}

function resumeView() {
  documentVisible.value = document.visibilityState === 'visible'
  if (!documentVisible.value) {
    motionReconciliationRequired.value = true
    motionSuspended.value = true
    return
  }
  void refreshAsReconciliation()
}

function syncReducedMotion(event: MediaQueryListEvent) {
  reducedMotion.value = event.matches
}

onMounted(async () => {
  for (const { slot: oldSlot } of developmentIdentities) {
    localStorage.removeItem(`afk-raiders-handler-session:${oldSlot}`)
    sessionStorage.removeItem(`afk-raiders-handler-enrollment-request:${oldSlot}`)
  }
  document.addEventListener('visibilitychange', resumeView)
  window.addEventListener('focus', resumeView)
  reducedMotionMedia.addEventListener('change', syncReducedMotion)
  displayTimer = setInterval(() => { now.value = Date.now() }, 250)
  refreshTimer = setInterval(() => { void refreshProjection() }, 3000)
  try {
    await verifyServerVersion()
  } catch (cause) {
    serverStatus.value = 'SERVER UNAVAILABLE OR OUTDATED'
    error.value = cause instanceof Error ? cause.message : 'Unable to verify the local game server'
    return
  }
  serverReady.value = true
  serverStatus.value = 'GAME SERVER READY'
  try {
    providers.value = await request('/api/auth/providers', null)
    await restoreHandler()
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to restore sign-in'
  }
})

onBeforeUnmount(() => {
  document.removeEventListener('visibilitychange', resumeView)
  window.removeEventListener('focus', resumeView)
  reducedMotionMedia.removeEventListener('change', syncReducedMotion)
  clearInterval(refreshTimer)
  clearInterval(displayTimer)
  clearSession()
})
</script>

<template>
  <main class="shell">
    <aside v-if="knockoutMotionToken"
      :key="knockoutMotionToken"
      class="knockout-motion"
      aria-hidden="true"
      @animationend.self="knockoutMotionToken = 0; knockoutMotionRaidId = null">
      <div v-if="knockoutLostItems.length" class="knockout-motion-copy">
        <span>Backpack lost</span>
        <ul>
          <li v-for="item in knockoutLostItems" :key="item.instanceId">
            {{ item.name }}
          </li>
        </ul>
      </div>
    </aside>
    <header class="topbar">
      <a class="brand" href="#" aria-label="AFK Raiders home"
        data-ui-surface="shell-brand"><span class="brand-mark">AR</span><span>AFK <strong>RAIDERS</strong></span></a>
      <div class="header-status">
        <span v-if="!session" class="environment">DESPERANZA / {{ gameplayEnabled ? 'AUTONOMOUS DUTY' : 'SIGN-IN' }}</span>
        <span v-else class="environment">LIVE AT DESPERANZA</span>
      </div>
    </header>

    <section v-if="!session" class="entry" data-ui-surface="auth-signin">
      <div class="entry-heading">
        <div>
          <p class="eyebrow">HANDLER CONSOLE / DESPERANZA</p>
          <h1 v-if="gameplayEnabled">Home is a stop,<br /><span>not the end.</span></h1>
          <h1 v-else>Account identity,<br /><span>not live gameplay.</span></h1>
          <p v-if="gameplayEnabled" class="intro">Desperanza is home between raids. Enroll once for autonomous duty: a single-person pod carries each Raider through the tunnel to the surface in 60 seconds, then they return by train or service elevator.</p>
          <p v-else-if="gameplayMode === 'AllowList'" class="intro">Alpha testing is invite-only right now. Sign in to verify your account and whether it has operator access.</p>
          <p v-else class="intro">Sign-in verification only. Gameplay is disabled in this server environment; identity state uses {{ serverPersistence }} persistence.</p>
        </div>
        <div class="server-status" :class="{ ready: serverReady }" role="status">
          <span class="status-dot"></span>
          <span>{{ serverStatus }}</span>
        </div>
      </div>

      <div class="entry-dashboard">
        <section class="panel deploy-panel" data-ui-surface="auth-state">
          <p class="eyebrow">01 / {{ gameplayEnabled ? 'AUTONOMOUS DUTY' : 'IDENTITY VERIFICATION' }}</p>
          <template v-if="authState === 'capacity-full'">
            <h2>Alpha is full — try again later.</h2>
            <p class="panel-note">Sign-in succeeded, but the configured live-Raider cap has been reached. No Raider was created and no account state was changed.</p>
            <button class="secondary" :disabled="connecting" @click="endSession('signout')">Sign out</button>
          </template>
          <template v-else-if="authState === 'age-required'">
            <h2>Age confirmation</h2>
            <p class="panel-note">Draft for designer and legal review: You must be at least 16 years old to play.</p>
            <label><input v-model="ageConfirmed" type="checkbox" /> I confirm that I am at least 16 years old.</label>
            <button class="primary" :disabled="connecting || !ageConfirmed" @click="completeAuth('/api/auth/confirm-age', { confirmed: true })">Continue</button>
            <button class="secondary" :disabled="connecting" @click="endSession('signout')">Cancel sign-in</button>
          </template>
          <template v-else-if="authState === 'recovery-required'">
            <h2>Recover account</h2>
            <p class="panel-note">This account is scheduled for deletion. Recover it within 30 days of deletion.</p>
            <button class="primary" :disabled="connecting" @click="completeAuth('/api/auth/recover')">Recover account</button>
            <button class="secondary" :disabled="connecting" @click="endSession('signout')">Cancel sign-in</button>
          </template>
          <template v-else>
            <h2>Sign in</h2>
            <button v-if="providers.microsoft" class="primary" :disabled="connecting || !serverReady" @click="signInProvider('microsoft')">Continue with Microsoft</button>
            <button v-if="providers.google" class="primary" :disabled="connecting || !serverReady" @click="signInProvider('google')">Continue with Google</button>
            <template v-if="providers.development">
              <label for="identity">Development test identity</label>
              <select id="identity" v-model="slot">
                <option v-for="identity in developmentIdentities" :key="identity.slot" :value="identity.slot">
                  {{ identity.name }}
                </option>
              </select>
              <button class="primary" :disabled="connecting || !serverReady" @click="startDuty">Development sign-in</button>
              <button class="secondary" :disabled="observationCohortPending || observationCohortStarted || !serverReady"
                @click="startObservationCohort">
                {{ observationCohortStarted ? '5 observation Raiders started' : 'Start 5 observation Raiders' }}
              </button>
              <p class="panel-note">Local Development only. The extra accounts use the normal autonomous cycle; Development raids still admit at most two Raiders at once.</p>
            </template>
            <p v-if="gameplayEnabled" class="panel-note">Closing this page does not withdraw your Raider. The alpha live-Raider cap is {{ liveRaiderCap }}; each active raid admits up to {{ worldRaidCapacity }} Raiders in this environment.</p>
            <p v-else-if="gameplayMode === 'AllowList'" class="panel-note">Alpha testing is invite-only right now. The server will show whether this signed-in account is allowed.</p>
            <p v-else class="panel-note">The alpha live-Raider cap is {{ liveRaiderCap }}. Sign in to verify your own account and session controls.</p>
          </template>
          <p v-if="error" class="error" role="alert" data-ui-surface="app-error">{{ error }}</p>
        </section>

        <section v-if="gameplayEnabled" class="panel briefing-panel">
          <p class="eyebrow">02 / THE RECURRING LOOP</p>
          <h2>Home, raid, home</h2>
          <ol class="mission-steps">
            <li><span>01</span><div><strong>Join</strong><small>Enter an ongoing server-owned raid when an admission slot opens.</small></div></li>
            <li><span>02</span><div><strong>Act autonomously</strong><small>Search, fight the shared robot, and encounter only actual Raiders who cross paths.</small></div></li>
            <li><span>03</span><div><strong>Return &amp; repeat</strong><small>Extract independently. A home interval precedes another eligible admission.</small></div></li>
          </ol>
          <div class="threat-note"><strong>HANDLER ROLE</strong><span>Monitor comms; pause future admissions. Outcomes never wait on a Handler.</span></div>
        </section>
        <section v-else class="panel briefing-panel">
          <p class="eyebrow">02 / ACCOUNT VERIFICATION</p>
          <h2>Sign in, then sign out</h2>
          <p class="panel-note">Complete the draft 16+ gate, verify your own Handler name, then test sign-out and signing back in. Sign out all sessions to revoke account access in every browser.</p>
          <p v-if="gameplayMode === 'AllowList'" class="panel-note">Alpha testing is invite-only right now. Allowed internal account IDs are configured by the operator.</p>
          <p v-else class="panel-note">Production gameplay remains disabled. Persistence is {{ serverPersistence }} in this environment.</p>
        </section>
      </div>
    </section>

    <section v-else-if="!gameplayEnabled" class="panel entry">
      <p class="eyebrow">ACCOUNT IDENTITY / {{ serverEnvironment }}</p>
      <h1>Signed in</h1>
      <p v-if="gameplayMode === 'AllowList'" class="panel-note">Alpha testing is invite-only right now. Your account is signed in but is not on the gameplay allowlist.</p>
      <p v-else class="panel-note">Gameplay is disabled in this server environment. Identity state uses {{ serverPersistence }} persistence.</p>
      <div class="account-id-field">
        <span>My account</span>
        <code>{{ accountId }}</code>
      </div>
      <div class="handler-actions">
        <button class="secondary" @click="endSession('signout')">Sign out</button>
        <button class="secondary" @click="endSession('revoke-all')">Sign out all sessions</button>
        <button class="secondary" @click="endSession('delete')">Delete account</button>
      </div>
      <p v-if="error" class="error" role="alert" data-ui-surface="app-error">{{ error }}</p>
    </section>

    <section v-else class="raid">
      <header class="raid-head ux3-raid-head">
        <div>
          <p class="eyebrow">Handler console</p>
          <h1>Desperanza</h1>
          <p class="subhead" data-ui-surface="shell-raider-name">
            {{ handlerProjection?.displayName }} · {{ primaryTrait }}
          </p>
        </div>
        <div class="handler-actions">
          <span class="live-badge" :class="`is-${connectionTone}`" role="status"
            data-ui-surface="shell-connection">{{ connectionLabel }}</span>
          <details class="account-menu" data-ui-surface="shell-account-controls">
            <summary>Account</summary>
            <div>
              <button class="secondary duty-toggle" @click="toggleDuty">
                {{ handlerProjection?.dutyEnabled ? 'Pause future admissions' : 'Resume autonomous duty' }}
              </button>
              <button class="secondary" @click="endSession('signout')">Sign out</button>
              <button class="secondary" @click="endSession('revoke-all')">Sign out all sessions</button>
              <button class="secondary" @click="endSession('delete')">Delete account</button>
            </div>
          </details>
        </div>
      </header>
      <PinnedTopBar
        :condition="condition"
        :signal="signalCurrent"
        :max-signal="signalMax"
        :next-signal-at="handlerProjection?.nextSignalAt"
        :backpack-count="backpackCount"
        :backpack-value="raidBackpackValue"
        :credits="coins"
        :client-now="now"
        :server-offset="serverOffset"
        :backpack-items="handlerProjection?.isHome ? [] : projection?.myInventory ?? []"
        :motion-revision="motionRevision"
        :motion-enabled="motionEnabled"
      />
      <NowStrip :view="currentNow" :client-now="now" :server-offset="serverOffset"
        :around="aroundMe?.compact ?? null"
        :motion-revision="motionRevision"
        :motion-enabled="motionEnabled" />
      <RaidLoadoutCard v-if="handlerProjection?.loadout"
        :loadout="handlerProjection.loadout"
        :motion-revision="motionRevision"
        :motion-enabled="motionEnabled"
        @open-gear="openGear" />
      <MobileTabNav
        v-if="session && gameplayEnabled"
        :active-tab="activeTab"
        :unread-comms="commsUnread"
        :signal-pending="!!handlerProjection?.pendingEconomyNudge"
        :stash-count="stashCount"
        @select="selectMobileTab"
      />

      <MobileTabPanel tab="handler" :active-tab="activeTab">
        <HandlerActionBoard
          :actions="actionAvailability"
          :at-home="handlerProjection?.isHome ?? true"
          :signal="signalCurrent"
          :max-signal="signalMax"
          :pending-action="readyUpPending ? 'ReadyUp' : supportPendingAction"
          :receipts="actionReceipts"
          @use-action="useHandlerAction"
        />
      </MobileTabPanel>
      <MobileTabPanel tab="diary" :active-tab="activeTab">
        <HandlerCommsPanel
          :entries="journalEntries"
          :activity-entries="handlerProjection?.activityEvents ?? []"
          :shared-state="handlerProjection?.raid ?? null"
          :technical-entries="handlerProjection?.technicalJournal ?? []"
          :transport="transport"
          :visible="activeTab === 'diary'"
          :development="isDevelopment"
          :sync-state="journalSyncState"
          :latest-settlement="handlerProjection?.lastReturnSummary ?? null"
          :motion-revision="motionRevision"
          :motion-enabled="motionEnabled"
          :motion-journal-eligible="motionJournalEligible"
          :knockout-motion-raid-id="knockoutMotionRaidId"
          :retire-raid-entries="handlerProjection?.raid?.lifeEnabled
            === true"
          @unread-change="commsUnread = $event"
          @retry="retryJournalSync"
          @open-records="openRecords"
        />
      </MobileTabPanel>
      <MobileTabPanel tab="raider" :active-tab="activeTab">
        <RaiderTab
          :display-name="handlerProjection?.displayName ?? 'Raider'"
          :trait="primaryTrait"
          :now-sentence="currentNow.sentence"
          :raids="lifetimeStats?.raids ?? 0"
          :extractions="lifetimeStats?.extractions ?? 0"
          :knockouts="lifetimeStats?.knockOuts ?? 0"
          :credits-earned="lifetimeCredits"
          :at-home="handlerProjection?.isHome ?? true"
          :nearby="nearbyRaiders"
          :around="aroundMe"
          :raid-summary="handlerProjection?.raid?.threadSummary ?? null"
          :last-return-summary="handlerProjection?.lastReturnSummary ?? null"
          :motion-revision="motionRevision"
          :motion-enabled="motionEnabled && activeTab === 'raider'"
        />
      </MobileTabPanel>
      <MobileTabPanel tab="gear" :active-tab="activeTab">
        <GearTab
          :raid-active="isRaidActive"
          :loadout="handlerProjection?.loadout"
          :equipped-weapon="equippedWeapon"
          :owned-weapons="ownedWeapons"
          :shop-catalog="handlerProjection?.shopCatalog ?? null"
          :trader-stock="handlerProjection?.traderStock ?? null"
          :supply-stock="handlerProjection?.supplyStock ?? []"
          :staged-supplies="handlerProjection?.stagedSupplies ?? []"
          :preparation-decisions="handlerProjection?.latestPreparationDecisions ?? []"
          :shield-name="ownedShield?.name"
          :shield-condition="ownedShield?.durability"
          :shield="ownedShield"
          :supply-names="isRaidActive
            ? activeSupplyNames
            : stagedSupplies.map(item => `${item.name} ${item.quantity}`).join(' · ')"
          :backpack="projection?.myInventory ?? []"
          :stash-groups="stashGroups"
          :stash-count="stashCount"
          :stash-capacity="stashCapacity"
          :stash-value="stashValue"
          :credits="coins"
          :hidden-pocket-instance-id="myHiddenPocketInstanceId"
          :pocket-pending="pocketActionPending"
          :pocket-feedback="pocketFeedback"
          :appraisal-pending="appraisalPending"
          :appraisal-item-id="appraisalItemId"
          :appraisal-result="appraisalResult"
          :appraisal-error="appraisalError"
          :motion-revision="motionRevision"
          :motion-enabled="motionEnabled && activeTab === 'gear'"
          @designate-pocket="designatePocket"
          @appraise-item="appraiseItem"
          @clear-appraisal="clearAppraisal"
        />
      </MobileTabPanel>
      <MobileTabPanel tab="records" :active-tab="activeTab">
        <RecordsTab
          :latest-settlement="handlerProjection?.lastReturnSummary ?? null"
          :raids="lifetimeStats?.raids ?? 0"
          :extractions="lifetimeStats?.extractions ?? 0"
          :knockouts="lifetimeStats?.knockOuts ?? 0"
          :credits-earned="lifetimeCredits"
          :stats="handlerProjection?.stats ?? null"
        />
      </MobileTabPanel>
      <p v-if="error" class="error console-error" role="alert">{{ error }}</p>
    </section>
  </main>
</template>
