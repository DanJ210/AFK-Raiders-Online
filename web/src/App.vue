<script setup lang="ts">
import {
  enrichmentHeaderLabel,
  mergeJournal,
  serverTickProgressPercent,
} from './journal'
import {
  clearLiveWarning,
  liveClosedMessage,
  liveConnectionLabel,
  liveConnectionTone,
  stopOwnedConnection,
  type LiveTransportState,
} from './liveConnection'
import { rarityAttributes, rarityName } from './rarity'
import { computed, onBeforeUnmount, onMounted, ref, shallowRef } from 'vue'
import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr'
import CollapsiblePanel from './components/CollapsiblePanel.vue'
import HandlerCommsPanel from './components/HandlerCommsPanel.vue'
import MobileTabNav from './components/MobileTabNav.vue'
import MobileTabPanel from './components/MobileTabPanel.vue'
import RaiderStatsPanel, { type RaiderStatsView } from './components/RaiderStatsPanel.vue'
import { type MobileTabId, useMobileTabs } from './mobileTabs'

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
}
type RobotEncounterView = {
  encounterId: string; startedAt: string; resolvedAt: string; location: string; resolution: string
  participantIds: string[]; damage: { playerId: string; damageDealt: number; damageTaken: number }[]; reason: string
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
type AarDebriefView = {
  bullets: string[]
  source: string
  generatedAt: string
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
type LootCatalogView = { items: { id: string; rarity: number }[] }
type ItemAppraisalView = {
  catalogId: string; itemName: string; appraisal: string
  strategicClassification: string; source: string; generatedAt: string
}
type HaulPayoffView = {
  settlementId: string; grossSecuredCount: number; grossSecuredValue: number
  securedItems: ItemView[]; unitsRetainedInStash: number; unitsAutoSold: number
  autoSoldItems: ItemView[]; overflowCoinsEarned: number; netStashValueChange: number
  stashUnitsAfter: number; stashValueAfter: number; coinsBalanceAfter: number
}
type ReturnSummaryView = {
  raidId: string; extractedAt: string; securedLootCount: number; totalValue: number
  items: ItemView[]; debriefSummary: string; highlights: string[]
  payoff?: HaulPayoffView | null
  aarDebrief?: AarDebriefView | null
  topItemAppraisal?: ItemAppraisalView | null
  outcome?: string
  causeOfDefeat?: string | null
  lostHaulValue?: number
  pocketSalvagedItem?: ItemView | null
}
type HandlerJournalEntryView = {
  sequence: number; sourceEventId: string; raidId: string | null; at: string
  kind: string; channel: string; text: string; location?: string | null
  activity?: string | null; destination?: string | null; durationSeconds?: number | null
  healthDelta?: number | null; robotDamageDealt?: number | null; robotDamageTaken?: number | null
  robotRemainingHealth?: number | null; itemName?: string | null; itemValue?: number | null
  itemInstanceId?: string | null; opportunityId?: string | null; reason?: string | null
  threadId?: string | null
  factsText?: string | null; flavor?: string | null
  narrativeSource?: string; enrichmentStatus?: string; enrichmentReason?: string | null
}
type Projection = {
  raidId: string; revision: number; rulesVersion: string; serverTime: string; status: string
  departsAt: string; nextActivityAt: string | null; location: string; players: PlayerView[]
  locations: { name: string; neighbors: string[] }[]
  crate: { crateId: string; location: string; status: string; remainingItems: number }
  robot: { robotId: string; name: string; location: string; status: string; health: number; maxHealth: number
    roundsResolved: number; nextRoundAt: string | null; participantIds: string[] }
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
  myGreed?: number; myMood?: number; myResilience?: number; myExtractChance?: number
  myAppetite?: number; exposure?: number
  hazardWarnings?: { location: string; resolvesAt: string; rawDamage: number }[]
  opportunities: { opportunityId: string; location: string; activity: string; title: string
    status: string; closesAt: string | null; remainingItems: number; participantIds: string[] }[]
  myInventory: ItemView[]; myExtractedLoot: ItemView[]; encounters: EncounterView[]
  robotEncounter: RobotEncounterView | null
  events: { sequence: number; at: string; kind: string; text: string }[]
  currentThread: ActivityThreadView | null
  recentThreads: ActivityThreadView[]
}
type HandlerAccess = { slot: string; playerId: string; sessionKey: string }
type HandlerProjection = {
  slot: string; playerId: string; displayName: string; dutyEnabled: boolean; status: string
  homeAvailableAt: string | null; currentRaidId: string | null; raid: Projection | null
  isHome: boolean; canReadyUp: boolean
  readyUpSignalCost: number
  hubResidents?: { slot: string; displayName: string; status: string; homeAvailableAt: string | null }[] | null
  myLastExtractedLoot: ItemView[]; comms: { sequence: number; at: string; kind: string; text: string }[]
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
  journalCursor?: { raiderId: string; lastSequence: number; retentionFloorSequence: number } | null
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

const expectedRulesVersion = 'desperanza-bal-4-arm3-econ3b-v1'
const requestedIdentity = new URLSearchParams(window.location.search).get('handler')
const slot = ref<'raider-one' | 'raider-two'>(requestedIdentity === 'two' ? 'raider-two' : 'raider-one')
const session = shallowRef<HandlerAccess | null>(null)
const handlerProjection = ref<HandlerProjection | null>(null)
const projection = ref<Projection | null>(null)
const error = ref('')
const connecting = ref(false)
const readyUpPending = ref(false)
let readyUpIntent: { sessionKey: string; commandId: string } | null = null
const authState = ref<AuthSession['state']>('anonymous')
const providers = ref({ microsoft: false, google: false, development: false })
const ageConfirmed = ref(false)
const serverReady = ref(false)
const serverEnvironment = ref('UNKNOWN')
const serverPersistence = ref('Unknown')
const liveRaiderCap = ref(200)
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
const enrichmentDebugLabel = computed(() => enrichmentHeaderLabel(serverEnvironment.value, aiStatus.value))
const connectionLabel = computed(() => liveConnectionLabel(transport.value))
const connectionTone = computed(() => liveConnectionTone(transport.value))
const now = ref(Date.now())
const journalEntries = ref<HandlerJournalEntryView[]>([])
const commsUnread = ref(false)
const { activeTab, isMobileViewport, selectTab } = useMobileTabs()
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
const currentThread = computed(() => handlerProjection.value?.currentThread
  ?? projection.value?.currentThread
  ?? null)
const recentThreads = computed(() => projection.value?.recentThreads ?? [])
const hubResidents = computed(() => handlerProjection.value?.hubResidents ?? [])
const recentHubComms = computed(() => journalEntries.value
  .filter(event => event.channel === 'Hub')
  .slice(-4)
  .reverse())
const loot = computed(() => me.value?.activity === 'Extracted'
  ? projection.value?.myExtractedLoot ?? handlerProjection.value?.myLastExtractedLoot ?? []
  : projection.value?.myInventory ?? handlerProjection.value?.myLastExtractedLoot ?? [])
const lootValue = computed(() => loot.value.reduce((sum, item) => sum + item.value, 0))

const stashGroups = computed(() => handlerProjection.value?.stashGroups ?? [])
const coins = computed(() => handlerProjection.value?.coins ?? 0)
const stashCount = computed(() => handlerProjection.value?.stashCount ?? 0)
const stashCapacity = computed(() => handlerProjection.value?.stashCapacity ?? 120)
const stashValue = computed(() => handlerProjection.value?.stashValue ?? 0)
const stashCapacityPercent = computed(() => Math.min(100, Math.round((stashCount.value / stashCapacity.value) * 100)))

// G5 Survival & Handler Support state
const supportActionPending = ref(false)
const supportActionFeedback = ref('')
const supportActionError = ref(false)
const pocketActionPending = ref(false)
const pocketFeedback = ref('')

const isRaidActive = computed(() => !!projection.value && me.value?.activity !== 'Extracted' && me.value?.activity !== 'KnockedOut')
const signalCurrent = computed(() => handlerProjection.value?.signalCurrent ?? 3)
const signalMax = computed(() => handlerProjection.value?.signalMax ?? 9)

const myHealth = computed(() => projection.value?.myHealth ?? 40)
const myMaxHealth = computed(() => projection.value?.myMaxHealth ?? 40)
const hpPercent = computed(() => Math.max(0, Math.min(100, Math.round((myHealth.value / myMaxHealth.value) * 100))))
const shieldCharge = computed(() => projection.value?.myShieldCharge ?? 0)
const shieldMaxCharge = computed(() => projection.value?.myShieldMaxCharge ?? 0)
const shieldPercent = computed(() => shieldMaxCharge.value <= 0 ? 0 : Math.max(0, Math.min(100, Math.round((shieldCharge.value / shieldMaxCharge.value) * 100))))
const shieldDurability = computed(() => projection.value?.myShieldDurability ?? 0)
const raidShieldTier = computed(() => projection.value?.myShieldTier ?? 'None')
const raidShieldMitigation = computed(() => ((projection.value?.myShieldMitigationPermille ?? 0) / 10).toFixed(1))
const ownedShield = computed(() => handlerProjection.value?.shield ?? null)
const ownedShieldSummary = computed(() => {
  const shield = ownedShield.value
  if (!shield || shield.tier === 'None' || !shield.name) return 'Unshielded'
  return `${shield.name} (${shield.durability}/${shield.maxDurability})`
})
const myHiddenPocketInstanceId = computed(() => projection.value?.myHiddenPocketInstanceId ?? handlerProjection.value?.secretHiddenPocketInstanceId ?? null)
const pocketedItem = computed(() => loot.value.find(item => item.instanceId === myHiddenPocketInstanceId.value) ?? null)
const activeFieldSupplies = computed(() => projection.value?.myFieldSupplies ?? [])

async function triggerSupportAction(actionType: 'CallExtract' | 'DepartExtraction' | 'Calm' | 'Pressure' | 'Spend' | 'Save') {
  const access = session.value
  if (!access || supportActionPending.value) return
  supportActionPending.value = true
  supportActionFeedback.value = ''
  supportActionError.value = false
  try {
    const commandId = `support:${crypto.randomUUID()}`
    const res = await request<HandlerSupportActionResponse>('/api/dev/handler/support/action', access, {
      method: 'POST',
      body: JSON.stringify({ commandId, actionType })
    })
    supportActionFeedback.value = res.message
    supportActionError.value = !res.success
    await refreshProjection()
    setTimeout(() => {
      if (supportActionFeedback.value === res.message) {
        supportActionFeedback.value = ''
      }
    }, 6000)
  } catch (cause) {
    supportActionError.value = true
    supportActionFeedback.value = cause instanceof Error ? cause.message : 'Support action failed'
  } finally {
    supportActionPending.value = false
  }
}

async function designatePocket(itemInstanceId: string | null) {
  const access = session.value
  if (!access || pocketActionPending.value) return
  pocketActionPending.value = true
  pocketFeedback.value = ''
  try {
    const commandId = `pocket:${crypto.randomUUID()}`
    const res = await request<DesignateHiddenPocketResponse>('/api/dev/handler/pocket/designate', access, {
      method: 'POST',
      body: JSON.stringify({ commandId, itemInstanceId })
    })
    pocketFeedback.value = res.message
    await refreshProjection()
    setTimeout(() => {
      if (pocketFeedback.value === res.message) {
        pocketFeedback.value = ''
      }
    }, 4000)
  } catch (cause) {
    pocketFeedback.value = cause instanceof Error ? cause.message : 'Pocket designation failed'
  } finally {
    pocketActionPending.value = false
  }
}

function clearSession(_targetSlot?: string, message?: string) {
  sessionRefreshSequence++
  gameplayEpoch++
  liveGeneration++
  session.value = null
  accountId.value = ''
  gameplayAccessEnabled.value = false
  handlerProjection.value = null
  projection.value = null
  journalEntries.value = []
  journalConsumerKey = null
  journalCursor = null
  readyUpIntent = null
  void stopOwnedConnection(connection, () => {
    connection = null
    liveRaidId = null
  }).catch(cause => console.error('Unable to stop the released live connection', cause))
  transport.value = 'Disconnected'
  if (message !== undefined) {
    error.value = message
  }
}

// Read-only committed equipment, inventory, and preparation decisions.
const shopCatalog = computed(() => handlerProjection.value?.shopCatalog ?? null)
const lootCatalog = ref<LootCatalogView | null>(null)
const catalogError = ref('')
const catalogLoading = ref(false)
const catalogRarities = computed(() => new Map([
  ...(lootCatalog.value?.items ?? []),
  ...(shopCatalog.value?.weapons ?? []),
  ...(shopCatalog.value?.supplies ?? []),
].map(item => [item.id, item.rarity])))

function itemRarity(catalogId: string) {
  return rarityAttributes(catalogRarities.value.get(catalogId))
}
const appraising = ref(false)
const appraisalModal = ref<(ItemAppraisalView & { estimatedValue: number }) | null>(null)

const equippedWeapon = computed(() => handlerProjection.value?.equippedWeapon ?? null)
const ownedWeapons = computed(() => handlerProjection.value?.ownedWeapons ?? [])
const primaryTrait = computed(() => handlerProjection.value?.primaryTrait ?? 'Unknown')
const latestPreparationDecisions = computed(() => handlerProjection.value?.latestPreparationDecisions ?? [])

function weaponDamage(catalogId: string): string {
  const definition = shopCatalog.value?.weapons.find(weapon => weapon.id === catalogId)
  return definition
    ? `${definition.damageMin}–${definition.damageMax} (x${definition.damageMultiplier})`
    : 'Unavailable (weapon catalog entry missing)'
}

const ownedSupplies = computed(() => handlerProjection.value?.supplyStock ?? [])
const stagedSupplies = computed(() => handlerProjection.value?.stagedSupplies ?? [])
const topAppraisedItem = computed(() => {
  const summary = handlerProjection.value?.lastReturnSummary
  return summary?.items.find(item => item.catalogId === summary.topItemAppraisal?.catalogId)
})

async function fetchItemCatalogs() {
  if (catalogLoading.value) return
  catalogLoading.value = true
  catalogError.value = ''
  try {
    lootCatalog.value = await request<LootCatalogView>('/api/dev/catalog', session.value)
  } catch (cause) {
    catalogError.value = `Loot catalog could not be loaded. Loot rarity may be unavailable. ${cause instanceof Error ? cause.message : 'Unable to contact the local server'}`
  } finally {
    catalogLoading.value = false
  }
}

async function requestAppraisal(catalogId: string, itemName: string, estimatedValue: number) {
  const access = session.value
  if (!access || appraising.value) return
  appraising.value = true
  error.value = ''
  try {
    const appraisal = await request<ItemAppraisalView>('/api/dev/handler/item/appraise', access, {
      method: 'POST',
      body: JSON.stringify({ catalogId, itemName })
    })
    appraisalModal.value = { ...appraisal, estimatedValue }
  } catch (cause) {
    error.value = cause instanceof Error ? `Appraisal failed: ${cause.message}` : 'Appraisal failed'
  } finally {
    appraising.value = false
  }
}

function closeAppraisalModal() {
  appraisalModal.value = null
}

function threadProgressPercent(thread: ActivityThreadView) {
  const serverTicks = serverTickProgressPercent(thread)
  if (serverTicks !== null) return serverTicks
  if (!thread.endsAt) return 100
  const total = thread.totalSeconds || 1
  const remaining = secondsRemaining(thread.endsAt)
  const elapsed = Math.max(0, total - remaining)
  return Math.min(100, Math.max(0, Math.round((elapsed / total) * 100)))
}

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

function secondsRemaining(deadline: string) {
  return Math.max(0, Math.ceil((Date.parse(deadline) - now.value - serverOffset) / 1000))
}

function participantNames(ids: string[]) {
  return ids.map(id => projection.value?.players.find(player => player.playerId === id)?.displayName ?? id).join(' / ')
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function assertCurrentProjection(value: unknown): asserts value is Projection {
  if (!isRecord(value) || value.rulesVersion !== expectedRulesVersion
    || !isRecord(value.robot) || !Array.isArray(value.opportunities)
    || typeof value.myHealth !== 'number' || typeof value.myMaxHealth !== 'number'
    || !Array.isArray(value.players) || !Array.isArray(value.locations)
    || !Array.isArray(value.events) || !Array.isArray(value.encounters)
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
  if (!isRecord(status) || status.rulesVersion !== expectedRulesVersion) {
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
  gameplayEndpointsEnabled.value = status.gameplayEndpointsEnabled
  gameplayMode.value = status.gameplayMode as 'Off' | 'AllowList' | 'Everyone'
}

async function verifyGameplayRuntime() {
  const runtime = await request<unknown>('/api/dev/status', session.value)
  if (!isRecord(runtime) || runtime.rulesVersion !== expectedRulesVersion) {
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
  const headers = new Headers(init.headers)
  if (init.method && !['GET', 'HEAD', 'OPTIONS'].includes(init.method.toUpperCase()))
    headers.set('X-CSRF-TOKEN', await csrfToken())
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
  if (gameplayRequest && (epoch !== gameplayEpoch || session.value?.sessionKey !== access?.sessionKey))
    throw new Error('Gameplay access changed while the request was in progress.')
  return value
}

async function syncPrivateJournal(access: HandlerAccess) {
  if (journalSyncInFlight || !gameplayEnabled.value
    || !session.value || session.value.sessionKey !== access.sessionKey
    || !accountId.value) return
  journalSyncInFlight = true
  try {
    const consumerKey = `${accountId.value}:${access.sessionKey}`
    if (journalConsumerKey !== consumerKey) {
      journalConsumerKey = consumerKey
      journalCursor = null
      journalEntries.value = []
    }
    let cursor = journalCursor
    while (session.value?.sessionKey === access.sessionKey && gameplayEnabled.value) {
      const query = cursor === null ? '' : `?sinceSequence=${encodeURIComponent(cursor)}&limit=200`
      const page = await request<PagedCommsResponse>(
        `/api/dev/handler/comms${query}`, access)
      if (page.snapshotReset) {
        if (page.snapshot) acceptProjection(page.snapshot, access, false)
        journalEntries.value = mergeJournal(
          [],
          page.snapshot?.fullJournal ?? page.entries,
        )
        cursor = page.nextSequence
      } else {
        journalEntries.value = mergeJournal(journalEntries.value, page.entries)
        cursor = page.nextSequence
      }
      journalCursor = cursor
      if (!page.hasMore) break
    }
  } catch (cause) {
    if (session.value?.sessionKey === access.sessionKey)
      error.value = cause instanceof Error
        ? `Private journal sync failed: ${cause.message}`
        : 'Private journal sync failed.'
  } finally {
    journalSyncInFlight = false
  }
}

function acceptProjection(
  value: HandlerProjection,
  access: HandlerAccess,
  syncJournal = true,
) {
  if (!gameplayAccessEnabled.value || !session.value || session.value.sessionKey !== access.sessionKey || (projection.value && value.raid
    && value.raid.raidId === projection.value.raidId && value.raid.revision < projection.value.revision)) return
  if (value.raid) assertCurrentProjection(value.raid)
  now.value = Date.now()
  serverOffset = Date.parse(value.serverTime) - now.value
  handlerProjection.value = value
  projection.value = value.raid

  if (value.fullJournal && value.fullJournal.length > 0) {
    journalEntries.value = mergeJournal(journalEntries.value, value.fullJournal)
  } else if (journalEntries.value.length === 0) {
    const fallbackEvents = [
      ...(value.comms ?? []).map((e, idx) => ({
        sequence: idx + 1,
        sourceEventId: `comms:${e.sequence}`,
        raidId: null,
        at: e.at,
        kind: e.kind,
        channel: 'Hub',
        text: e.text
      })),
      ...(value.raid?.events ?? []).map(e => ({
        sequence: e.sequence,
        sourceEventId: `raid:${value.raid?.raidId}:${e.sequence}`,
        raidId: value.raid?.raidId ?? null,
        at: e.at,
        kind: e.kind,
        channel: 'Diary',
        text: e.text
      }))
    ].sort((a, b) => Date.parse(a.at) - Date.parse(b.at))
    journalEntries.value = mergeJournal(journalEntries.value, fallbackEvents)
  }
  if (syncJournal && typeof syncPrivateJournal === 'function')
    void syncPrivateJournal(access)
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
  accountId.value = state.accountId ?? ''
  if (state.gameplayMode) gameplayMode.value = state.gameplayMode
  if (!allowed) {
    gameplayEpoch++
    liveGeneration++
    gameplayAccessEnabled.value = false
    handlerProjection.value = null
    projection.value = null
    journalEntries.value = []
    journalConsumerKey = null
    journalCursor = null
    readyUpIntent = null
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
    if (!state.projection.raid && !connection) transport.value = 'At home - polling'
    if (gameplayEnabled.value && refreshMetadata) {
      await verifyGameplayRuntime()
      if (!isCurrent() || !gameplayEnabled.value) return
      void fetchItemCatalogs()
      if (state.projection.raid) void connectLive()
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
      && cause instanceof Error && 'status' in cause && cause.status === 401) {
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
    acceptProjection(value, access)
    if (value.raid && liveRaidId !== value.raid.raidId) void connectLive()
    if (!value.raid) {
      liveGeneration++
      await stopOwnedConnection(connection, () => {
        connection = null
        liveRaidId = null
        transport.value = 'At home - polling'
        error.value = clearLiveWarning(error.value)
      })
    }
  } catch (cause) {
    if (session.value?.sessionKey === access.sessionKey) {
      if (cause instanceof Error && cause.message.includes('401')) {
        clearSession(access.slot, 'Your session expired. Please sign in again.')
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
    if (connection === live && session.value?.sessionKey === access.sessionKey) transport.value = 'Reconnecting - polling'
  })
  live.onreconnected(() => {
    if (connection === live && session.value?.sessionKey === access.sessionKey) {
      transport.value = 'Connected live'
      error.value = clearLiveWarning(error.value)
      void refreshProjection()
    }
  })
  live.onclose(() => {
    if (session.value?.sessionKey === access.sessionKey && connection === live) {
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
  const path = action === 'delete' ? '/api/auth/account'
    : action === 'revoke-all' ? '/api/auth/sessions/revoke-all' : '/api/auth/signout'
  try {
    await request(path, session.value, { method: action === 'delete' ? 'DELETE' : 'POST' })
    clearSession()
    authState.value = 'anonymous'
  } catch (cause) {
    error.value = cause instanceof Error ? cause.message : 'Unable to update account'
  }
}

async function toggleDuty() {
  const access = session.value
  const home = handlerProjection.value
  if (!access || !home) return
  error.value = ''
  try {
    const value = await request<HandlerProjection>('/api/dev/handler/duty', access, {
      method: 'PUT',
      body: JSON.stringify({ enabled: !home.dutyEnabled }),
    })
    acceptProjection(value, access)
  } catch (cause) {
    if (cause instanceof Error && cause.message.includes('401')) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
    } else {
      error.value = cause instanceof Error ? cause.message : 'Unable to update autonomous duty'
    }
  }
}

async function readyUp() {
  const access = session.value
  if (!access || !handlerProjection.value?.canReadyUp || readyUpPending.value
    || signalCurrent.value < handlerProjection.value.readyUpSignalCost) return
  readyUpPending.value = true
  error.value = ''
  if (readyUpIntent?.sessionKey !== access.sessionKey) {
    readyUpIntent = { sessionKey: access.sessionKey, commandId: crypto.randomUUID() }
  }
  try {
    const value = await request<HandlerProjection>('/api/dev/handler/ready-up', access, {
      method: 'POST',
      body: JSON.stringify({ commandId: readyUpIntent.commandId }),
    })
    acceptProjection(value, access)
    readyUpIntent = null
  } catch (cause) {
    if (cause instanceof Error && cause.message.includes('401')) {
      clearSession(access.slot, 'Your session expired. Please sign in again.')
    } else {
      error.value = cause instanceof Error ? cause.message : 'Unable to ready up'
    }
  } finally {
    readyUpPending.value = false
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

function resumeView() {
  if (document.visibilityState === 'visible') {
    now.value = Date.now()
    void refreshProjection()
  }
}

onMounted(async () => {
  for (const oldSlot of ['raider-one', 'raider-two']) {
    localStorage.removeItem(`afk-raiders-handler-session:${oldSlot}`)
    sessionStorage.removeItem(`afk-raiders-handler-enrollment-request:${oldSlot}`)
  }
  document.addEventListener('visibilitychange', resumeView)
  window.addEventListener('focus', resumeView)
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
  serverStatus.value = `SERVER READY / ${expectedRulesVersion}`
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
  clearInterval(refreshTimer)
  clearInterval(displayTimer)
  clearSession()
})
</script>

<template>
  <main class="shell">
    <header class="topbar">
      <a class="brand" href="#" aria-label="AFK Raiders home"><span class="brand-mark">AR</span><span>AFK <strong>RAIDERS</strong></span></a>
      <div class="header-status">
        <span v-if="enrichmentDebugLabel" class="ai-badge" :class="{ live: aiStatus?.available }" :title="enrichmentDebugLabel">
          {{ enrichmentDebugLabel }}
        </span>
        <span class="environment">DESPERANZA / {{ gameplayEnabled ? 'AUTONOMOUS DUTY' : 'IDENTITY ONLY' }} / {{ serverEnvironment }}</span>
      </div>
    </header>

    <section v-if="!session" class="entry">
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
        <section class="panel deploy-panel">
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
                <option value="raider-one">Mira "Refund" Malone</option>
                <option value="raider-two">Dev "Wet Socks" Kowalski</option>
              </select>
              <button class="primary" :disabled="connecting || !serverReady" @click="startDuty">Development sign-in</button>
            </template>
            <p v-if="gameplayEnabled" class="panel-note">Closing this page does not withdraw your Raider. The alpha live-Raider cap is {{ liveRaiderCap }}; raid worlds retain the frozen two-Raider gameplay limit.</p>
            <p v-else-if="gameplayMode === 'AllowList'" class="panel-note">Alpha testing is invite-only right now. The server will show whether this signed-in account is allowed.</p>
            <p v-else class="panel-note">The alpha live-Raider cap is {{ liveRaiderCap }}. Sign in to verify your own account and session controls.</p>
          </template>
          <p v-if="error" class="error" role="alert">{{ error }}</p>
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
      <p class="warning">{{ serverEnvironment }} / {{ serverPersistence.toUpperCase() }} STATE<span v-if="serverPersistence === 'InMemory'"> / SERVER RESTARTS ERASE STATE</span><span v-if="gameplayMode === 'Off'"> / GAMEPLAY DISABLED</span><span v-else-if="gameplayMode === 'AllowList'"> / INVITE-ONLY ALPHA</span></p>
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
      <p v-if="error" class="error" role="alert">{{ error }}</p>
    </section>

    <section v-else class="raid">
      <div class="raid-head">
        <div>
          <p class="eyebrow">HANDLER CONSOLE / {{ handlerProjection?.status }}</p>
          <h1>Desperanza</h1>
          <p class="account-id-inline">My account: <code>{{ accountId }}</code></p>
          <p class="subhead">{{ handlerProjection?.displayName }} / {{ handlerProjection?.dutyEnabled ? 'AUTONOMOUS DUTY ON' : 'FUTURE ADMISSIONS PAUSED' }}
            <span v-if="handlerProjection?.isHome && handlerProjection.homeAvailableAt && secondsRemaining(handlerProjection.homeAvailableAt) > 0">
              / Hub stay: {{ secondsRemaining(handlerProjection.homeAvailableAt) }}s remaining</span>
            <span v-else-if="me && !handlerProjection?.isHome"> / {{ me.activity }} at {{ me.location }}<span v-if="me.destination"> to {{ me.destination }}</span>
              <span v-if="me.activityEndsAt"> / next activity in {{ secondsRemaining(me.activityEndsAt) }}s</span></span>
          </p>
        </div>
        <div class="handler-actions">
          <span class="live-badge" :class="`is-${connectionTone}`" role="status">{{ connectionLabel }}</span>
          <button class="secondary duty-toggle" @click="toggleDuty">
            {{ handlerProjection?.dutyEnabled ? 'Pause future admissions' : 'Resume autonomous duty' }}
          </button>
          <button class="secondary" @click="endSession('signout')">Sign out</button>
          <button class="secondary" @click="endSession('revoke-all')">Sign out all sessions</button>
          <button class="secondary" @click="endSession('delete')">Delete account</button>
        </div>
      </div>
      <div class="session-bar">
        <div><span class="label">RAIDER STATUS</span><strong>{{ handlerProjection?.status }}</strong></div>
        <div><span class="label">RAID WORLD</span><code>{{ handlerProjection?.currentRaidId ?? 'At home / waiting for admission' }}</code></div>
        <div><span class="label">SIGNAL BUDGET</span><strong class="highlight-signal">{{ signalCurrent }} / {{ signalMax }} ⚡</strong></div>
        <div><span class="label">SPENDABLE COINS</span><strong class="highlight-coins">{{ coins }} ¢</strong></div>
        <div><span class="label">ARMED WEAPON</span><strong>{{ equippedWeapon ? `${equippedWeapon.name} (${equippedWeapon.currentDurability}/${equippedWeapon.maxDurability})` : 'Unarmed' }}</strong></div>
        <div><span class="label">SHIELD</span><strong>{{ ownedShieldSummary }}</strong></div>
        <div><span class="label">FIELD STAGED</span><strong>{{ stagedSupplies.reduce((acc, s) => acc + s.quantity, 0) }} items</strong></div>
        <div><span class="label">HOME STASH</span><strong>{{ stashCount }} / {{ stashCapacity }} ({{ stashCapacityPercent }}%)</strong></div>
        <div><span class="label">CAPACITY / PULSE</span><strong>{{ liveRaiderCap }} live / 2 per world / 30s</strong></div>
      </div>
      <p class="notice">Pausing affects future admissions only. A Raider already in a raid continues, resolves encounters without Handler input, and returns to Desperanza independently.</p>

      <div v-if="!isRaidActive" class="home-dashboard">
        <MobileTabPanel tab="hub" :active-tab="activeTab">
          <CollapsiblePanel class="panel" label="Desperanza duty board">
          <p class="eyebrow">DESPERANZA / DUTY BOARD</p>
          <h2>{{ handlerProjection?.status }}</h2>
          <p class="panel-note">Your Raider hangs out in Desperanza for 10 minutes on enrollment and after every raid, with regular parody Comms. Duty then queues them automatically for free. Ready Up costs {{ handlerProjection?.readyUpSignalCost }} Signal to skip the rest of the stay and resume paused duty; admission still waits for the next eligible 30-second pulse. Surface pod travel takes 60 seconds.</p>
          <button v-if="handlerProjection?.isHome" :disabled="readyUpPending || !handlerProjection.canReadyUp || signalCurrent < handlerProjection.readyUpSignalCost" @click="readyUp">
            {{ readyUpPending ? 'Readying up...' : handlerProjection.canReadyUp ? `Ready Up (${handlerProjection.readyUpSignalCost} Signal)` : 'Queued for raid' }}
          </button>
          <p v-if="handlerProjection?.canReadyUp && signalCurrent < handlerProjection.readyUpSignalCost" class="privacy-note">Not enough Signal. Wait for Signal to regenerate, or let enabled duty queue automatically when the Hub stay ends.</p>
          <p v-if="handlerProjection?.homeAvailableAt" class="privacy-note">Next re-entry eligibility: {{ new Date(handlerProjection.homeAvailableAt).toLocaleTimeString() }} server time.</p>
          <p class="privacy-note">A world stays open while any admitted Raider is active, then closes when the last returns.</p>
          <div class="hub-residents">
            <p class="eyebrow">CURRENT HUB RESIDENTS</p>
            <div v-if="hubResidents.length" class="hub-resident-list">
              <div v-for="resident in hubResidents" :key="resident.slot" class="hub-resident-row">
                <span class="avatar">{{ resident.slot === 'raider-one' ? 'MR' : 'DW' }}</span>
                <span class="hub-resident-copy">
                  <strong>{{ resident.displayName }}</strong>
                  <small>{{ resident.status }}</small>
                  <small v-if="resident.homeAvailableAt && Date.parse(resident.homeAvailableAt) > now">
                    Next deployment eligibility: {{ new Date(resident.homeAvailableAt).toLocaleTimeString() }}
                  </small>
                </span>
              </div>
            </div>
            <p v-else class="empty">No enrolled development Raiders are currently in Desperanza.</p>
          </div>
          <div class="hub-comms">
            <p class="eyebrow">RECENT HUB COMMS</p>
            <p v-for="event in recentHubComms" :key="event.sourceEventId" class="hub-comms-entry">
              <time>{{ new Date(event.at).toLocaleTimeString() }}</time> {{ event.text }}
            </p>
            <p v-if="!recentHubComms.length" class="empty">Hub Comms arrive every minute while your Raider hangs out, even with the Handler offline.</p>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>

        <MobileTabPanel tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel preparation-panel" label="Raider loadout and inventory">
          <div class="preparation-header">
            <div>
              <p class="eyebrow">AUTONOMOUS PREPARATION / DESPERANZA</p>
              <h2>Raider Loadout &amp; Inventory</h2>
              <span class="dev-stash-badge">RAIDER-OWNED / READ ONLY</span>
            </div>
            <div class="preparation-balance">
              <span class="label">SPENDABLE COINS</span>
              <strong class="coin-display">{{ coins }} ¢</strong>
            </div>
          </div>
          <p class="panel-note">The Raider prepares on each Desperanza arrival. Handler presence does not affect purchases, repairs, equipment, or field staging.</p>
          <p class="privacy-note">Primary trait: <strong>{{ primaryTrait }}</strong></p>

          <div class="preparation-content">
            <div>
              <p class="eyebrow">EQUIPPED WEAPON</p>
              <div v-if="equippedWeapon" class="weapon-card equipped-weapon-card" v-bind="rarityAttributes(equippedWeapon.rarity)">
                <div class="weapon-main-info">
                  <div class="weapon-title-row">
                    <span class="equipped-tag">ACTIVE</span>
                    <strong>{{ equippedWeapon.name }}</strong>
                    <span class="rarity-badge">{{ rarityName(equippedWeapon.rarity) }}</span>
                  </div>
                  <small class="weapon-flavor">{{ equippedWeapon.flavor }}</small>
                  <div class="weapon-stats-row">
                    <span>Damage: {{ weaponDamage(equippedWeapon.catalogId) }}</span>
                    <span>Durability: {{ equippedWeapon.currentDurability }} / {{ equippedWeapon.maxDurability }}</span>
                  </div>
                </div>
              </div>
              <p v-else class="empty">No committed weapon is currently projected.</p>
            </div>

            <div>
              <p class="eyebrow">EQUIPPED SHIELD</p>
              <div v-if="ownedShield && ownedShield.tier !== 'None' && ownedShield.name" class="weapon-card equipped-weapon-card shield-card" :data-shield-color="ownedShield.color?.toLowerCase()">
                <div class="weapon-main-info">
                  <div class="weapon-title-row">
                    <span class="equipped-tag">ACTIVE</span>
                    <strong>{{ ownedShield.name }}</strong>
                    <span class="rarity-badge">{{ ownedShield.tier }} / {{ ownedShield.color }}</span>
                  </div>
                  <div class="weapon-stats-row">
                    <span>Charge: {{ ownedShield.maxCharge }}</span>
                    <span>Mitigation: {{ ownedShield.mitigationPercent.toFixed(1) }}%</span>
                    <span>Durability: {{ ownedShield.durability }} / {{ ownedShield.maxDurability }}</span>
                  </div>
                </div>
              </div>
              <p v-else class="empty">Unshielded. The Raider buys a replacement on its own when it can afford one.</p>
            </div>

            <div>
              <p class="eyebrow">OWNED WEAPONS ({{ ownedWeapons.length }})</p>
              <div v-if="ownedWeapons.length" class="weapons-grid">
                <div v-for="weapon in ownedWeapons" :key="weapon.instanceId" class="weapon-card" v-bind="rarityAttributes(weapon.rarity)">
                  <div class="weapon-title-row">
                    <span v-if="equippedWeapon?.instanceId === weapon.instanceId" class="equipped-tag">EQUIPPED</span>
                    <strong>{{ weapon.name }}</strong>
                    <span class="rarity-badge">{{ rarityName(weapon.rarity) }}</span>
                  </div>
                  <div class="weapon-stats-row">
                    <span>Damage: {{ weaponDamage(weapon.catalogId) }}</span>
                    <span>Durability: {{ weapon.currentDurability }} / {{ weapon.maxDurability }}</span>
                  </div>
                </div>
              </div>
              <p v-else class="empty">No owned weapons are currently projected.</p>
            </div>

            <div class="staging-banner">
              <div>
                <p class="eyebrow">RAIDER-OWNED SUPPLIES</p>
                <h3>Field stock and staged loadout</h3>
              </div>
              <div class="staging-limits-summary">
                <div>
                  <span class="label">MEDICAL STAGED</span>
                  <strong>{{ stagedSupplies.filter(item => item.category === 'Medical').reduce((count, item) => count + item.quantity, 0) }} / 4</strong>
                </div>
                <div>
                  <span class="label">RECHARGERS STAGED</span>
                  <strong>{{ stagedSupplies.filter(item => item.category === 'ShieldRecharger').reduce((count, item) => count + item.quantity, 0) }} / 2</strong>
                </div>
              </div>
            </div>
            <div v-if="ownedSupplies.length" class="staging-items-list">
              <div v-for="supply in ownedSupplies" :key="supply.catalogId" class="staging-row" v-bind="rarityAttributes(supply.rarity)">
                <div class="staging-row-info">
                  <strong>{{ supply.name }}</strong>
                  <span class="supply-cat-tag" :class="supply.category.toLowerCase()">{{ supply.category === 'Medical' ? 'MED' : 'SHIELD' }}</span>
                  <small>Owned: {{ supply.quantity }}</small>
                  <small>Staged: {{ stagedSupplies.find(item => item.catalogId === supply.catalogId)?.quantity ?? 0 }}</small>
                </div>
              </div>
            </div>
            <p v-else class="empty">No medical or shield stock is currently owned.</p>

            <div>
              <p class="eyebrow">SHARED DESPERANZA TRADER STOCK / CYCLE {{ handlerProjection?.traderStock?.cycleIndex ?? '—' }}</p>
              <div v-if="handlerProjection?.traderStock?.items.length" class="staging-items-list">
                <div v-for="item in handlerProjection.traderStock.items" :key="item.catalogId" class="staging-row">
                  <div class="staging-row-info">
                    <strong>{{ item.name }}</strong>
                    <span class="supply-cat-tag">{{ item.category }}</span>
                    <small>{{ item.quantity === null ? 'Always available' : item.quantity > 0 ? `Remaining: ${item.quantity}` : 'Sold out this cycle' }}</small>
                    <small>Catalog price: {{ item.unitPrice }} ¢</small>
                  </div>
                </div>
              </div>
              <p v-else class="empty">Trader stock is not currently projected.</p>
            </div>

            <div>
              <p class="eyebrow">LATEST COMMITTED PREPARATION DECISIONS</p>
              <p v-if="handlerProjection?.hubErrand" class="current-errand">Now: {{ handlerProjection.hubErrand }}</p>
              <ol v-if="latestPreparationDecisions.length" class="preparation-decisions">
                <li v-for="decision in latestPreparationDecisions" :key="`${decision.at}-${decision.kind}-${decision.text}`">
                  <time>{{ new Date(decision.at).toLocaleTimeString() }}</time> {{ decision.text }}
                </li>
              </ol>
              <p v-else class="empty">No preparation pass has been committed for this Desperanza stay yet.</p>
            </div>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>

        <!-- HOME STASH & VAULT PANEL -->
        <MobileTabPanel tab="stash" :active-tab="activeTab">
          <CollapsiblePanel class="panel stash-panel" label="Home stash">
          <div class="stash-header">
            <div>
              <p class="eyebrow">PERSISTENT REPOSITORY / DESPERANZA VAULT</p>
              <h2>Home Stash ({{ stashCount }} / {{ stashCapacity }} units)</h2>
              <span class="dev-stash-badge">IN-MEMORY SESSION (DURABILITY PLANNED FOR S6)</span>
            </div>
            <div class="stash-balance">
              <span class="label">COIN BALANCE</span>
              <strong class="coin-display">{{ coins }} ¢</strong>
            </div>
          </div>

          <div class="capacity-meter">
            <div class="capacity-bar" :style="{ width: `${stashCapacityPercent}%`, backgroundColor: stashCapacityPercent >= 90 ? 'var(--color-danger, #e63946)' : 'var(--color-accent, #4cc9f0)' }"></div>
          </div>
          <p class="stash-subtext">Total Stash Value: <strong>{{ stashValue }} scrap</strong> / Stored items are conserved across raids up to 120 units. Excess units auto-sell for face value; the Raider also sells eligible loot during autonomous preparation. The Handler cannot liquidate stash items.</p>

          <div v-if="stashGroups.length" class="stash-groups-list">
            <div v-for="group in stashGroups" :key="group.catalogId" class="stash-group-row" v-bind="itemRarity(group.catalogId)">
              <div class="group-info">
                <strong>{{ group.name }}</strong>
                <span class="group-qty-badge">x{{ group.quantity }}</span>
                <small class="group-flavor">{{ group.flavor }}</small>
              </div>
              <div class="group-values">
                <span class="unit-price">{{ group.unitValue }} ¢/ea</span>
                <span class="total-price">{{ group.totalValue }} ¢ total</span>
                <button class="secondary mini-btn appraise-btn" :disabled="appraising" @click="requestAppraisal(group.catalogId, group.name, group.unitValue)">Appraise</button>
              </div>
            </div>
          </div>
          <p v-else class="empty">Home stash is currently empty. Complete raids to accumulate salvage.</p>
          </CollapsiblePanel>
        </MobileTabPanel>

        <MobileTabPanel v-if="projection" tab="hub" :active-tab="activeTab">
          <CollapsiblePanel class="panel" label="Ongoing world monitor">
          <p class="eyebrow">ONGOING WORLD / HANDLER MONITOR</p>
          <h2>{{ projection.status }} / {{ projection.players.length }} actual Raiders</h2>
          <div v-for="player in projection.players" :key="player.playerId" class="player-row">
            <span><strong>{{ player.displayName }}</strong>
              <small>{{ player.playerId === session?.playerId ? 'Your Raider / returned home' : 'Another actual Raider' }}</small>
              <small>{{ player.location }} / {{ player.activity }}<span v-if="player.destination"> to {{ player.destination }}</span></small></span>
          </div>
          <p class="privacy-note">Your Raider has returned. The shared world remains monitored until every admitted Raider returns.</p>
          </CollapsiblePanel>
        </MobileTabPanel>
        <MobileTabPanel v-if="handlerProjection?.lastReturnSummary" tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel debrief-panel" :class="{ 'ko-debrief': handlerProjection.lastReturnSummary.outcome === 'KnockedOut' }" label="Mission debrief">
          <!-- G5 TERMINAL KNOCKED OUT DEBRIEF -->
          <div v-if="handlerProjection.lastReturnSummary.outcome === 'KnockedOut'" class="ko-debrief-card">
            <div class="ko-header">
              <div>
                <p class="eyebrow danger-eyebrow">TERMINAL DISPATCH // MISSION DEFEAT</p>
                <h2>KNOCKED OUT / RETURNED MOSTLY</h2>
                <p class="ko-cause">Cause of Defeat: <strong>{{ handlerProjection.lastReturnSummary.causeOfDefeat ?? 'Critical trauma' }}</strong></p>
              </div>
              <div class="medbay-badge">
                <span class="label">MEDBAY PROTOCOL</span>
                <strong>Chassis Recovered</strong>
              </div>
            </div>
            <div class="ko-stats-grid">
              <div class="ko-stat-card lost">
                <span class="label">LOST IN FIELD</span>
                <strong class="highlight-loss">-{{ handlerProjection.lastReturnSummary.lostHaulValue }} scrap</strong>
                <small>Unshielded backpack items destroyed/scavenged</small>
              </div>
              <div class="ko-stat-card preserved" v-bind="handlerProjection.lastReturnSummary.pocketSalvagedItem ? itemRarity(handlerProjection.lastReturnSummary.pocketSalvagedItem.catalogId) : {}">
                <span class="label">SECRET HIDDEN POCKET SALVAGE</span>
                <template v-if="handlerProjection.lastReturnSummary.pocketSalvagedItem">
                  <strong class="highlight-salvage">+{{ handlerProjection.lastReturnSummary.pocketSalvagedItem.value }} scrap</strong>
                  <small>Salvaged: <strong>{{ handlerProjection.lastReturnSummary.pocketSalvagedItem.name }}</strong></small>
                </template>
                <template v-else>
                  <span class="empty-pocket-val">0 scrap</span>
                  <small>No item designated in safe pocket</small>
                </template>
              </div>
              <div class="ko-stat-card mission-id">
                <span class="label">MISSION ID</span>
                <code>{{ handlerProjection.lastReturnSummary.raidId.slice(0, 8) }}</code>
                <small>Desperanza Medbay auto-rebuilt chassis (0¢ copay)</small>
              </div>
            </div>
          </div>
          <!-- STANDARD SUCCESSFUL EXTRACTION DEBRIEF -->
          <div v-else>
            <p class="eyebrow">MISSION DEBRIEF / OFFICIAL RECEIPT</p>
            <h2>{{ handlerProjection.lastReturnSummary.debriefSummary }}</h2>
            <div class="debrief-stats">
              <div><span class="label">SECURED LOOT</span><strong>{{ handlerProjection.lastReturnSummary.securedLootCount }} items</strong></div>
              <div><span class="label">TOTAL VALUE</span><strong>{{ handlerProjection.lastReturnSummary.totalValue }} scrap</strong></div>
              <div><span class="label">MISSION ID</span><code>{{ handlerProjection.lastReturnSummary.raidId.slice(0, 8) }}</code></div>
            </div>
          </div>

          <!-- AAR 3-BULLET DEBRIEF (AI SYSTEMS DESIGN PIPELINE C) -->
          <div v-if="handlerProjection.lastReturnSummary.aarDebrief" class="aar-debrief-card">
            <div class="aar-debrief-header">
              <p class="eyebrow">AFTER-ACTION REPORT (AAR) // DESPERANZA ARCHIVES</p>
              <span class="aar-source-badge" :class="handlerProjection.lastReturnSummary.aarDebrief.source.toLowerCase()">
                {{ handlerProjection.lastReturnSummary.aarDebrief.source === 'Generated' ? 'SLM GENERATED' : 'ARCHIVAL LOG' }}
              </span>
            </div>
            <ul class="aar-bullets">
              <li v-for="(bullet, idx) in handlerProjection.lastReturnSummary.aarDebrief.bullets" :key="idx">
                <span class="aar-bullet-marker">▸</span>
                <span class="aar-bullet-text">{{ bullet }}</span>
              </li>
            </ul>
          </div>

          <!-- TOP ITEM APPRAISAL (AI SYSTEMS DESIGN STEP 3) -->
          <div v-if="handlerProjection.lastReturnSummary.topItemAppraisal" class="appraisal-card-highlight" v-bind="itemRarity(handlerProjection.lastReturnSummary.topItemAppraisal.catalogId)">
            <div class="appraisal-card-header">
              <p class="eyebrow">OBJECT OVERVALUATION // AI STRATEGIC APPRAISAL</p>
              <span class="aar-source-badge" :class="handlerProjection.lastReturnSummary.topItemAppraisal.source.toLowerCase()">
                {{ handlerProjection.lastReturnSummary.topItemAppraisal.source === 'Generated' ? 'SLM GENERATED' : 'ARCHIVAL TEMPLATE' }}
              </span>
            </div>
            <div class="appraisal-body">
              <div class="appraisal-title-row">
                <h3>{{ handlerProjection.lastReturnSummary.topItemAppraisal.itemName }}</h3>
                <span v-if="topAppraisedItem" class="appraisal-cost">{{ topAppraisedItem.value }} scrap</span>
              </div>
              <div class="appraisal-classification">
                <span class="label">CORPORATE CLASSIFICATION:</span>
                <strong>{{ handlerProjection.lastReturnSummary.topItemAppraisal.strategicClassification }}</strong>
              </div>
              <p class="appraisal-quote">"{{ handlerProjection.lastReturnSummary.topItemAppraisal.appraisal }}"</p>
            </div>
          </div>

          <!-- G3 HAUL PAYOFF & AUTO-SELL BREAKDOWN -->
          <div v-if="handlerProjection.lastReturnSummary.payoff" class="payoff-card">
            <p class="eyebrow">STASH SETTLEMENT &amp; PAYOFF</p>
            <div class="payoff-grid">
              <div><span class="label">HAUL VALUE</span><strong>+{{ handlerProjection.lastReturnSummary.payoff.grossSecuredValue }} scrap</strong></div>
              <div><span class="label">RETAINED IN STASH</span><strong>{{ handlerProjection.lastReturnSummary.payoff.unitsRetainedInStash }} items</strong></div>
              <div><span class="label">AUTO-SOLD OVERFLOW</span><strong>{{ handlerProjection.lastReturnSummary.payoff.unitsAutoSold }} items</strong></div>
              <div><span class="label">COINS EARNED</span><strong class="highlight-coins">+{{ handlerProjection.lastReturnSummary.payoff.overflowCoinsEarned }} ¢</strong></div>
              <div><span class="label">STASH SIZE</span><strong>{{ handlerProjection.lastReturnSummary.payoff.stashUnitsAfter }} / 120</strong></div>
              <div><span class="label">TOTAL BALANCE</span><strong>{{ handlerProjection.lastReturnSummary.payoff.coinsBalanceAfter }} ¢</strong></div>
            </div>
            <p v-if="handlerProjection.lastReturnSummary.payoff.unitsAutoSold > 0" class="overflow-notice">
              ⚠️ Stash limit reached (120 units max). {{ handlerProjection.lastReturnSummary.payoff.unitsAutoSold }} lowest-value item(s) were automatically liquidated for full face value (+{{ handlerProjection.lastReturnSummary.payoff.overflowCoinsEarned }} coins).
            </p>
          </div>

          <div v-if="handlerProjection.lastReturnSummary.highlights.length" class="debrief-highlights">
            <p class="eyebrow">MISSION HIGHLIGHTS</p>
            <ul>
              <li v-for="(highlight, idx) in handlerProjection.lastReturnSummary.highlights" :key="idx">
                {{ highlight }}
              </li>
            </ul>
          </div>
          <div class="debrief-items">
            <p class="eyebrow">SECURED MANIFEST</p>
            <div v-for="item in handlerProjection.lastReturnSummary.items" :key="item.instanceId" class="item-row" v-bind="itemRarity(item.catalogId)">
              <span><strong>{{ item.name }} / {{ item.value }}</strong><small>{{ item.flavor }}</small></span>
              <button class="secondary mini-btn appraise-btn" :disabled="appraising" @click="requestAppraisal(item.catalogId, item.name, item.value)">Appraise</button>
            </div>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>
        <MobileTabPanel v-else tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel" label="Last secured result">
          <p class="eyebrow">LAST SECURED RESULT / PRIVATE</p>
          <h2>{{ handlerProjection?.myLastExtractedLoot.length ?? 0 }} items / {{ handlerProjection?.myLastExtractedLoot.reduce((sum, item) => sum + item.value, 0) ?? 0 }} value</h2>
          <div v-for="item in handlerProjection?.myLastExtractedLoot ?? []" :key="item.instanceId" class="item-row" v-bind="itemRarity(item.catalogId)">
            <span><strong>{{ item.name }} / {{ item.value }}</strong><small>{{ item.flavor }}</small></span>
          </div>
          <p v-if="!handlerProjection?.myLastExtractedLoot.length" class="empty">No secured raid result yet.</p>
          </CollapsiblePanel>
        </MobileTabPanel>
        <MobileTabPanel tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel stats-panel" label="Raider stats">
            <RaiderStatsPanel :stats="handlerProjection?.stats" />
          </CollapsiblePanel>
        </MobileTabPanel>
      </div>
      <MobileTabPanel v-if="currentThread" tab="comms" :active-tab="activeTab">
        <CollapsiblePanel class="panel thread-panel" :label="`Active thread: ${currentThread.title}`">
          <div class="thread-header">
          <div>
            <p class="eyebrow">ACTIVE THREAD / {{ currentThread.kind.toUpperCase() }}</p>
            <h2>{{ currentThread.title }}</h2>
            <p class="subhead">{{ currentThread.summary }}</p>
            <small class="thread-meta">Location: {{ currentThread.location }}<span v-if="currentThread.endsAt"> / Ends in {{ secondsRemaining(currentThread.endsAt) }}s</span></small>
          </div>
          <div v-if="currentThread.endsAt" class="thread-countdown">
            <span class="countdown-number">{{ secondsRemaining(currentThread.endsAt) }}s</span>
            <span class="label">REMAINING</span>
          </div>
          </div>
          <div class="progress-container">
            <div class="progress-bar" :style="{ width: `${threadProgressPercent(currentThread)}%` }"></div>
          </div>
          <p v-if="currentThread.progressTicks != null && currentThread.totalTicks != null" class="thread-tick-label">
            {{ currentThread.progressTicks }} / {{ currentThread.totalTicks }} server ticks
          </p>
          <div v-if="currentThread.logs.length" class="thread-logs">
            <p class="eyebrow">THREAD PROGRESSION</p>
            <div v-for="(log, idx) in currentThread.logs" :key="idx" class="thread-log-entry">
              <span>{{ log }}</span>
            </div>
          </div>
          <details v-if="currentThread.endingLine || currentThread.interruptedLine" class="thread-boundaries">
            <summary>Thread boundary lines</summary>
            <p v-if="currentThread.endingLine">{{ currentThread.endingLine }}</p>
            <p v-if="currentThread.interruptedLine">{{ currentThread.interruptedLine }}</p>
          </details>
        </CollapsiblePanel>
      </MobileTabPanel>

      <MobileTabPanel tab="comms" :active-tab="activeTab">
        <HandlerCommsPanel
          :entries="journalEntries"
          :transport="transport"
          :visible="!isMobileViewport || activeTab === 'comms'"
          @unread-change="commsUnread = $event"
        />
      </MobileTabPanel>

      <MobileTabPanel v-if="!isRaidActive" tab="signal" :active-tab="activeTab" mobile-only>
        <section class="panel mobile-tab-summary">
          <p class="eyebrow">HANDLER SIGNAL / BETWEEN RAIDS</p>
          <h2>{{ signalCurrent }} / {{ signalMax }} Signal available</h2>
          <p class="panel-note">Field directives unlock when the Raider is admitted. Pending economy nudges and Signal regeneration remain visible here.</p>
          <p v-if="handlerProjection?.pendingEconomyNudge" class="support-feedback">
            {{ handlerProjection.pendingEconomyNudge }} nudge pending for the next Hub economy decision.
          </p>
        </section>
      </MobileTabPanel>

      <MobileTabPanel v-if="isRaidActive" tab="stash" :active-tab="activeTab" mobile-only>
        <section class="panel mobile-tab-summary">
          <p class="eyebrow">HOME STASH / DESPERANZA</p>
          <h2>{{ stashCount }} / {{ stashCapacity }} stored</h2>
          <p class="panel-note">The Home Stash stays in Desperanza while the Raider is in the field. Its current contents and coins become visible again on return.</p>
          <p class="privacy-note">Current value: {{ stashValue }} scrap. Spendable coins: {{ coins }} ¢.</p>
        </section>
      </MobileTabPanel>

      <MobileTabPanel v-if="isRaidActive" tab="hub" :active-tab="activeTab" mobile-only>
        <section class="panel mobile-tab-summary">
          <p class="eyebrow">DESPERANZA / AUTONOMOUS DUTY</p>
          <h2>Your Raider is in the field</h2>
          <p class="panel-note">Hub residency controls return after settlement. Pausing duty affects the next admission only; this raid continues independently.</p>
        </section>
      </MobileTabPanel>

      <div v-if="projection && isRaidActive" class="active-raid">
        <div class="raid-world-heading">
          <div>
            <p class="eyebrow">{{ projection.status }} / {{ projection.rulesVersion }} / REVISION {{ projection.revision }}</p>
            <h2>{{ me?.location }}<span v-if="me"> / {{ me.activity }}<span v-if="me.destination"> to {{ me.destination }}</span></span></h2>
            <p v-if="me?.activityEndsAt" class="subhead">Your next activity in {{ secondsRemaining(me.activityEndsAt) }}s</p>
          </div>
        </div>

        <!-- G5 RAIDER SURVIVAL & SHIELD HUD -->
        <MobileTabPanel tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel survival-hud-panel" label="Raider vitals and shield telemetry">
          <div class="hud-header">
            <div>
              <p class="eyebrow">RAIDER VITALS &amp; SHIELD TELEMETRY // MAKESHIFT CONFIDENCE SHIELD</p>
              <h2>{{ me?.displayName }} — {{ me?.activity }} <span v-if="me?.location">({{ me.location }})</span></h2>
            </div>
            <div class="hud-signal-tag">
              <span class="label">HANDLER SIGNAL</span>
              <strong class="highlight-signal">{{ signalCurrent }} / {{ signalMax }} ⚡</strong>
            </div>
          </div>

          <div class="vital-meters-grid">
            <div class="meter-card hp-meter">
              <div class="meter-info">
                <span class="meter-label">CORE HEALTH (HP)</span>
                <strong class="meter-value" :class="{ 'hp-low': myHealth <= 15 }">{{ myHealth }} / {{ myMaxHealth }}</strong>
              </div>
              <div class="progress-bar-bg">
                <div class="progress-bar-fill hp-fill" :style="{ width: `${hpPercent}%` }"></div>
              </div>
              <small v-if="myHealth <= 15" class="meter-note hp-warn">⚠️ CRITICAL: Autonomous medical triage active</small>
            </div>

            <div class="meter-card shield-meter">
              <div class="meter-info">
                <span class="meter-label">{{ raidShieldTier === 'None' ? 'NO SHIELD EQUIPPED' : `${raidShieldTier.toUpperCase()} SHIELD CHARGE (${raidShieldMitigation}% MITIGATION)` }}</span>
                <strong class="meter-value" :class="{ 'shield-depleted': shieldCharge <= 0 }">{{ shieldCharge }} / {{ shieldMaxCharge }} pts</strong>
              </div>
              <div class="progress-bar-bg">
                <div class="progress-bar-fill shield-fill" :style="{ width: `${shieldPercent}%` }"></div>
              </div>
              <div class="shield-meta-row">
                <small class="shield-durability-note">Durability: {{ shieldDurability }}% integrity</small>
                <small v-if="raidShieldTier !== 'None' && shieldCharge <= 0" class="shield-down-warn">⚠️ SHIELD DOWN — Breakthrough damage unmitigated</small>
                <small v-else-if="raidShieldTier !== 'None' && shieldDurability <= 0" class="shield-down-warn">⚠️ SHIELD BROKEN — No mitigation until repaired</small>
              </div>
            </div>
          </div>

          <div v-if="projection?.condition" class="field-supplies-banner">
            <span class="label">{{ projection.location }} / {{ projection.condition.name }} / {{ projection.condition.danger }} danger</span>
            <p>{{ projection.condition.description }}</p>
            <p v-if="projection.deadlineAt">World closes in {{ secondsRemaining(projection.deadlineAt) }}s.
              Exposure {{ Math.round((projection.exposure ?? 0) * 100) }}%.
              Greed {{ projection.myGreed }} / Mood {{ projection.myMood }} /
              Resilience {{ projection.myResilience }} raw damage trim.</p>
            <p>Next eligible exit check: {{ Math.round((projection.myExtractChance ?? 0) * 100) }}%.
              Valuable-item appetite: {{ (projection.myAppetite ?? 0).toFixed(2) }} (not a guaranteed find).
              Zero exit chance can mean the ordinary residence guard is active.</p>
            <p v-for="warning in projection.hazardWarnings ?? []" :key="warning.location">
              Hazard forecast: {{ warning.location }} in {{ secondsRemaining(warning.resolvesAt) }}s;
              {{ warning.rawDamage }} raw damage before resilience/shields. Actual occupancy determines impact.
            </p>
          </div>
          <div v-if="activeFieldSupplies.length" class="field-supplies-banner">
            <span class="label">DEPLOYED FIELD SUPPLIES:</span>
            <div class="supply-chips-list">
              <span v-for="s in activeFieldSupplies" :key="s.catalogId" class="supply-chip" :class="s.category.toLowerCase()" v-bind="itemRarity(s.catalogId)">
                {{ s.name }} (x{{ s.quantity }})
              </span>
            </div>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>

        <!-- G5 HANDLER SUPPORT DIRECTIVES PANEL -->
        <MobileTabPanel tab="signal" :active-tab="activeTab">
          <CollapsiblePanel class="panel handler-support-panel" label="Handler support directives">
          <div class="support-header">
            <div>
              <p class="eyebrow">EMERGENCY INTERVENTION // HANDLER SUPPORT</p>
              <h3>Remote Tactical Directives</h3>
              <p class="panel-note">Directives cost spendable Signal (+1 per 60m elapsed, max 9). Server-authoritative and non-blocking.</p>
            </div>
            <div class="signal-budget-box">
              <span class="label">SIGNAL BUDGET</span>
              <strong class="signal-large">{{ signalCurrent }} / {{ signalMax }} ⚡</strong>
              <small>Max 9 / Regen: +1/60m</small>
            </div>
          </div>

          <p v-if="supportActionFeedback" class="support-feedback" :class="{ error: supportActionError }">
            {{ supportActionFeedback }}
          </p>
          <p v-if="handlerProjection?.pendingEconomyNudge" class="support-feedback">
            {{ handlerProjection.pendingEconomyNudge }} nudge pending for the next Hub economy decision.
          </p>

          <div class="support-buttons-grid">
            <button
              type="button"
              class="support-btn extract-btn"
              :disabled="supportActionPending || signalCurrent < 3 || me?.activity === 'Extracted' || me?.activity === 'KnockedOut' || me?.activity === 'CallingExtraction' || me?.activity === 'WaitingToDepart' || me?.activity === 'Extracting'"
              @click="triggerSupportAction('CallExtract')"
            >
              <div class="btn-top">
                <strong>CALL EXTRACT</strong>
                <span class="cost-tag">3 ⚡</span>
              </div>
              <p>Call a train or service elevator. It arrives after 60 seconds; if you do not confirm departure, your Raider leaves after a 30-second boarding window.</p>
            </button>

            <button
              v-if="me?.activity === 'WaitingToDepart'"
              type="button"
              class="support-btn extract-btn"
              :disabled="supportActionPending"
              @click="triggerSupportAction('DepartExtraction')"
            >
              <div class="btn-top">
                <strong>BOARD &amp; LEAVE NOW</strong>
                <span class="cost-tag">0 ⚡</span>
              </div>
              <p>The vehicle is here. Board and return to Desperanza now, or let your Raider leave automatically when the 30-second window ends.</p>
            </button>

            <button
              type="button"
              class="support-btn calm-btn"
              :disabled="supportActionPending || signalCurrent < 1 || me?.activity === 'Extracted' || me?.activity === 'KnockedOut'"
              @click="triggerSupportAction('Calm')"
            >
              <div class="btn-top">
                <strong>CALM</strong>
                <span class="cost-tag">1 ⚡</span>
              </div>
              <p>Greed -12, Mood +3: more exit willingness, less valuable-item appetite, stronger positive-mood resilience. Not a guaranteed rescue.</p>
            </button>

            <button
              type="button"
              class="support-btn pressure-btn"
              :disabled="supportActionPending || signalCurrent < 1 || me?.activity === 'Extracted' || me?.activity === 'KnockedOut'"
              @click="triggerSupportAction('Pressure')"
            >
              <div class="btn-top">
                <strong>PRESSURE</strong>
                <span class="cost-tag">1 ⚡</span>
              </div>
              <p>Greed +10, Mood -2: more valuable-item appetite, less exit willingness and resilience. Existing shared loot stays finite.</p>
            </button>

            <button
              type="button"
              class="support-btn calm-btn"
              :disabled="supportActionPending || signalCurrent < 3 || !!handlerProjection?.pendingEconomyNudge || me?.activity === 'Extracted' || me?.activity === 'KnockedOut'"
              @click="triggerSupportAction('Spend')"
            >
              <div class="btn-top">
                <strong>SPEND</strong>
                <span class="cost-tag">3 ⚡</span>
              </div>
              <p>Lower the Raider's cash reserve by 20 percentage points for the next Hub economy decision only.</p>
            </button>

            <button
              type="button"
              class="support-btn pressure-btn"
              :disabled="supportActionPending || signalCurrent < 3 || !!handlerProjection?.pendingEconomyNudge || me?.activity === 'Extracted' || me?.activity === 'KnockedOut'"
              @click="triggerSupportAction('Save')"
            >
              <div class="btn-top">
                <strong>SAVE</strong>
                <span class="cost-tag">3 ⚡</span>
              </div>
              <p>Raise the Raider's cash reserve by 20 percentage points for the next Hub economy decision only.</p>
            </button>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>

        <MobileTabPanel v-if="recentThreads.length" tab="comms" :active-tab="activeTab">
          <div class="recent-threads-summary">
            <span class="label">RECENT COMPLETED THREADS:</span>
            <span v-for="t in recentThreads.slice(-3)" :key="t.threadId" class="recent-thread-chip">
              ✓ {{ t.kind }}: {{ t.summary }}
            </span>
          </div>
        </MobileTabPanel>

      <div class="raid-grid">
        <MobileTabPanel tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel people" label="Raiders in this world">
          <p class="eyebrow">ACTUAL RAIDERS / SHARED SESSION</p>
          <h2>Who's in the scrapyard?</h2>
          <div v-for="player in projection.players" :key="player.playerId" class="player-row">
            <span><strong>{{ player.displayName }}</strong>
              <small>{{ player.playerId === session?.playerId ? 'Your Raider' : 'Another actual Raider' }} / {{ player.primaryTrait }}</small>
              <small>{{ player.location }} / {{ player.activity }}<span v-if="player.destination"> to {{ player.destination }}</span></small></span>
              <small v-if="player.activityEndsAt">{{ secondsRemaining(player.activityEndsAt) }}s</small>
          </div>
          <p class="privacy-note">Only actual Raiders in this authoritative world participate. Handler connection is not Raider participation.</p>
          </CollapsiblePanel>
        </MobileTabPanel>
        <MobileTabPanel tab="raider" :active-tab="activeTab">
          <CollapsiblePanel class="panel" label="Shared map and independent journeys">
          <p class="eyebrow">SHARED MAP / INDEPENDENT JOURNEYS</p>
          <h2>The scenic route to regret</h2>
          <ol class="route">
            <li v-for="location in projection.locations" :key="location.name" :class="{ current: location.name === me?.location }">
              <strong>{{ location.name }}</strong><small>Connected to {{ location.neighbors.join(' / ') }}</small>
              <small>{{ projection.players.filter(player => player.location === location.name && player.activity !== 'Traveling').map(player => player.displayName).join(' / ') || 'No Raiders currently present' }}</small>
            </li>
          </ol>
          <div v-for="opportunity in projection.opportunities" :key="opportunity.opportunityId" class="privacy-note">
            <strong>{{ opportunity.location }} / {{ opportunity.title }}</strong>
            <small>{{ opportunity.activity }} / {{ opportunity.opportunityId }}</small>
            <div>{{ opportunity.status }} / {{ opportunity.remainingItems }} items remain
              <span v-if="opportunity.status === 'Searching' && opportunity.closesAt"> / closes in {{ secondsRemaining(opportunity.closesAt) }}s</span></div>
            <div v-if="opportunity.participantIds.length">Participants: {{ participantNames(opportunity.participantIds) }}</div>
          </div>
          <div class="privacy-note">
            <strong>{{ projection.robot.name }} / {{ projection.robot.location }}</strong>
            <div>{{ projection.robot.status }} / {{ projection.robot.health }} of {{ projection.robot.maxHealth }} HP
              <span v-if="projection.robot.status === 'Active' && projection.robot.nextRoundAt">
                / round {{ projection.robot.roundsResolved + 1 }} in {{ secondsRemaining(projection.robot.nextRoundAt) }}s
              </span>
            </div>
            <div v-if="projection.robot.participantIds.length">
              Actual combat participants: {{ participantNames(projection.robot.participantIds) }}
            </div>
          </div>
          </CollapsiblePanel>
        </MobileTabPanel>
        <MobileTabPanel tab="signal" :active-tab="activeTab">
          <CollapsiblePanel class="panel backpack-panel" label="Your backpack">
          <p class="eyebrow">{{ me?.activity === 'Extracted' ? 'EXTRACTED THIS RAID' : 'YOUR BACKPACK / PRIVATE' }}</p>
          <h2>{{ loot.length }} items / {{ lootValue }} value</h2>

          <!-- G5 SECRET HIDDEN POCKET -->
          <div class="hidden-pocket-box" v-bind="pocketedItem ? itemRarity(pocketedItem.catalogId) : {}">
            <div class="pocket-top">
              <div>
                <span class="pocket-badge">SECRET HIDDEN POCKET</span>
                <strong>Parody Safe Pocket (1 item cap)</strong>
              </div>
              <button
                v-if="myHiddenPocketInstanceId"
                type="button"
                class="secondary mini-btn clear-pocket-btn"
                :disabled="pocketActionPending"
                @click="designatePocket(null)"
              >
                Clear Pocket
              </button>
            </div>
            <p class="pocket-desc">Exactly one designated item safely extracts to Home Stash even if your Raider is <strong>KNOCKED OUT</strong>.</p>
            <div v-if="pocketedItem" class="pocket-protected-item" v-bind="itemRarity(pocketedItem.catalogId)">
              <span class="pocket-icon">🛡️</span>
              <div class="pocket-item-details">
                <strong>{{ pocketedItem.name }} ({{ pocketedItem.value }} scrap)</strong>
                <small class="pocket-protected-tag">PROTECTED AGAINST TERMINAL FAILURE</small>
              </div>
            </div>
            <div v-else class="pocket-empty-note">
              <em>No item currently protected. Click "Pocket" on any backpack item below.</em>
            </div>
            <p v-if="pocketFeedback" class="pocket-feedback-note">{{ pocketFeedback }}</p>
          </div>

          <div v-for="item in loot" :key="item.instanceId" class="item-row" :class="{ 'pocket-selected-row': item.instanceId === myHiddenPocketInstanceId }" v-bind="itemRarity(item.catalogId)">
            <span>
              <strong>{{ item.name }} / {{ item.value }}</strong>
              <span v-if="item.instanceId === myHiddenPocketInstanceId" class="pocket-item-tag">🛡️ IN SAFE POCKET</span>
              <small>{{ item.flavor }}</small>
              <small>{{ item.instanceId }}</small>
            </span>
            <div class="item-row-actions">
              <button
                v-if="item.instanceId !== myHiddenPocketInstanceId && me?.activity !== 'Extracted' && me?.activity !== 'KnockedOut'"
                type="button"
                class="secondary mini-btn pocket-btn"
                :disabled="pocketActionPending"
                @click="designatePocket(item.instanceId)"
              >
                Pocket
              </button>
              <button class="secondary mini-btn appraise-btn" :disabled="appraising" @click="requestAppraisal(item.catalogId, item.name, item.value)">Appraise</button>
            </div>
          </div>
          <p v-if="!loot.length" class="empty">Nothing yet. The Raider is handling that. Allegedly.</p>
          <p class="privacy-note">Extracted loot is a session result, not persistent account inventory. Server restarts erase this local slice.</p>
          <p v-if="me?.activity === 'Extracted' && projection.status !== 'Completed'" class="privacy-note">Your Raider returned to Desperanza. Other actual Raiders are still completing this world.</p>
          </CollapsiblePanel>
        </MobileTabPanel>
      </div>

      <MobileTabPanel
        v-for="encounter in projection.encounters"
        :key="encounter.encounterId"
        tab="comms"
        :active-tab="activeTab"
      >
        <CollapsiblePanel class="panel receipt" :label="`Shared encounter receipt at ${encounter.location}`">
          <p class="eyebrow">SHARED ENCOUNTER RECEIPT</p>
          <h2>{{ encounter.location }} / {{ encounter.resolution }}</h2>
          <p class="privacy-note">Actual participants: {{ participantNames(encounter.participantIds) }}</p>
          <p class="subhead">{{ encounter.reason }}</p>
          <div class="table-scroll">
            <table>
              <thead><tr><th>Raider</th><th>Primary trait</th><th>Greed</th><th>Aptitude</th><th>Bag value</th><th>Initiative</th><th>Score</th></tr></thead>
              <tbody><tr v-for="factor in encounter.factors" :key="factor.playerId">
                <td>{{ factor.displayName }}</td><td>{{ factor.primaryTrait }}</td><td>{{ factor.greed }}</td><td>{{ factor.aptitude }}</td>
                <td>{{ factor.backpackValue }}</td><td>{{ factor.initiative }}</td><td>{{ factor.score }}</td>
              </tr></tbody>
            </table>
          </div>
          <p v-for="award in encounter.awards" :key="award.instanceId" class="award">{{ award.recipientName }} recovered {{ award.itemName }}</p>
          <p class="privacy-note">Experimental salvage rules. Contesting costs eight seconds of recovery; cooperation takes two. No combat or theft yet.</p>
        </CollapsiblePanel>
      </MobileTabPanel>
      <MobileTabPanel v-if="projection.robotEncounter" tab="comms" :active-tab="activeTab">
        <CollapsiblePanel class="panel receipt" :label="`Robot encounter receipt at ${projection.robotEncounter.location}`">
          <p class="eyebrow">SHARED ROBOT ENCOUNTER / PARTICIPANTS ONLY</p>
          <h2>{{ projection.robotEncounter.location }} / {{ projection.robotEncounter.resolution }}</h2>
          <p class="privacy-note">Actual participants: {{ participantNames(projection.robotEncounter.participantIds) }}</p>
          <p class="subhead">{{ projection.robotEncounter.reason }}</p>
          <div class="table-scroll">
            <table>
              <thead><tr><th>Raider</th><th>Damage to robot</th><th>Damage received</th></tr></thead>
              <tbody><tr v-for="damage in projection.robotEncounter.damage" :key="damage.playerId">
                <td>{{ participantNames([damage.playerId]) }}</td><td>{{ damage.damageDealt }}</td><td>{{ damage.damageTaken }}</td>
              </tr></tbody>
            </table>
          </div>
        </CollapsiblePanel>
      </MobileTabPanel>
      </div>

      <!-- ITEM APPRAISAL MODAL DIALOG (AI SYSTEMS DESIGN STEP 3) -->
      <div v-if="appraisalModal" class="modal-backdrop" @click.self="closeAppraisalModal">
        <div class="modal-card appraisal-modal-card" v-bind="itemRarity(appraisalModal.catalogId)">
          <div class="appraisal-modal-header">
            <p class="eyebrow">DESPERANZA APPRAISAL DESK // OVERVALUATION AUDIT</p>
            <span class="aar-source-badge" :class="appraisalModal.source.toLowerCase()">
              {{ appraisalModal.source === 'Generated' ? 'SLM GENERATED' : 'ARCHIVAL TEMPLATE' }}
            </span>
          </div>
          <div class="appraisal-title-row">
            <h3>{{ appraisalModal.itemName }}</h3>
            <span class="appraisal-cost">{{ appraisalModal.estimatedValue }} scrap</span>
          </div>
          <div class="appraisal-classification">
            <span class="label">CORPORATE CLASSIFICATION:</span>
            <strong>{{ appraisalModal.strategicClassification }}</strong>
          </div>
          <div class="appraisal-quote-box">
            <p class="appraisal-text">"{{ appraisalModal.appraisal }}"</p>
          </div>
          <div class="appraisal-footer-meta">
            <small>Source: {{ appraisalModal.source }} | Generated: {{ new Date(appraisalModal.generatedAt).toLocaleString() }}</small>
          </div>
          <div class="modal-actions" style="margin-top: 18px;">
            <button type="button" class="primary" @click="closeAppraisalModal">Dismiss Appraisal</button>
          </div>
        </div>
      </div>
    </section>
    <MobileTabNav
      v-if="session && gameplayEnabled"
      :active-tab="activeTab"
      :unread-comms="commsUnread"
      :signal-pending="!!handlerProjection?.pendingEconomyNudge"
      :stash-count="stashCount"
      @select="selectMobileTab"
    />
    <div v-if="catalogError" class="error" role="alert">
      {{ catalogError }}
      <button class="secondary mini-btn" :disabled="catalogLoading" @click="fetchItemCatalogs">Retry item catalogs</button>
    </div>
    <p v-if="error" class="error" role="alert">{{ error }}</p>
  </main>
</template>
