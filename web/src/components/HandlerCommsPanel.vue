<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import {
  diaryFilters,
  isJournalDetails,
  mergeJournal,
  newestJournalEntries,
  visibleJournalEntries,
  type DiaryFilter,
} from '../journal'
import { canClearCommsUnread, shouldMarkCommsUnread } from '../mobileTabs'
import {
  diaryMark,
  diaryDisplayFor,
  type DiaryDisplayView,
  type CombatReceiptView,
  type RaidResultView,
  type ReturnSummaryView,
} from '../ux3'
import DiaryEntryText from './DiaryEntryText.vue'
import ActivitiesEventsPanel from './ActivitiesEventsPanel.vue'
import CombatReceipt from './CombatReceipt.vue'
import RaidResultCard from './RaidResultCard.vue'

type JournalEntry = {
  sequence: number
  sourceEventId: string
  raidId: string | null
  at: string
  kind: string
  channel: string
  text: string
  flavor?: string | null
  narrativeSource?: string
  enrichmentStatus?: string
  enrichmentReason?: string | null
  factsText?: string | null
  location?: string | null
  activity?: string | null
  destination?: string | null
  durationSeconds?: number | null
  healthDelta?: number | null
  robotDamageDealt?: number | null
  robotDamageTaken?: number | null
  robotRemainingHealth?: number | null
  robotAttackName?: string | null
  robotAttackRawDamage?: number | null
  itemName?: string | null
  itemValue?: number | null
  itemInstanceId?: string | null
  opportunityId?: string | null
  reason?: string | null
  choiceOrOutcomeToken?: string | null
  reasonTokens?: string[] | null
  lifeStream?: boolean
  threadId?: string | null
  display?: DiaryDisplayView | null
  raidResult?: RaidResultView | null
  eventPresentation?: {
    eventClass: string
    scope: string
    diarySummaryAllowed: boolean
  } | null
  filterBucket?: string | null
  combatReceipt?: CombatReceiptView | null
  sharedRecipients?: {
    displayName: string
    itemCount: number
  }[] | null
}

type SharedState = {
  opportunities: Array<{
    opportunityId: string
    location: string
    title: string
    status: string
    remainingItems: number
    participantIds: string[]
    recipientResults?: JournalEntry['sharedRecipients']
  }>
  robot: {
    name: string
    status: string
    health: number
    maxHealth: number
    roundsResolved: number
    participantIds: string[]
  }
  robotEncounter: {
    resolution: string
    finalRound?: {
      round: number
      sharedDamageDealt: number
      remainingHealth: number
      retaliationRawDamage: number
      contributions: Array<{ displayName: string; damageDealt: number }>
      attackName?: string | null
      attackRawDamage?: number | null
    } | null
    cargoRecipients?: JournalEntry['sharedRecipients']
  } | null
}

const props = defineProps<{
  entries: JournalEntry[]
  activityEntries: JournalEntry[]
  sharedState: SharedState | null
  technicalEntries: JournalEntry[]
  transport: string
  visible: boolean
  development: boolean
  syncState: 'idle' | 'syncing' | 'error'
  latestSettlement: ReturnSummaryView | null
  motionRevision: number
  motionEnabled: boolean
  motionJournalEligible: boolean
  knockoutMotionRaidId: string | null
  retireRaidEntries: boolean
}>()

const emit = defineEmits<{
  unreadChange: [unread: boolean]
  retry: []
  openRecords: []
}>()

const detailsVisible = ref(false)
const legendVisible = ref(false)
const activeView = ref<'diary' | 'events'>('diary')
const filterStorageKey = 'afk-raiders:diary-filter:v1'
const filterSaveError = ref('')
const activeFilter = ref<DiaryFilter>(readDiaryFilter())
const container = ref<HTMLElement | null>(null)
const userHoldingScroll = ref(false)
const hasUnread = ref(false)
const previousIds = new Set<string>()
const motionEntryIds = ref(new Set<string>())
const knockoutEntryIds = ref(new Set<string>())
const playedMotionEntryIds = ref(new Set<string>())
const playedKnockoutEntryIds = ref(new Set<string>())
const receiptFlashTokens = ref<Record<string, number>>({})
let initialized = false

const diaryEntries = computed(() => visibleJournalEntries(props.entries))
function lifeEventIdentity(entry: JournalEntry) {
  return [
    entry.at,
    entry.kind,
    entry.choiceOrOutcomeToken ?? '',
    entry.location ?? '',
  ].join('\u001f')
}
const diaryLifeEventIds = computed(() =>
  new Set(diaryEntries.value
    .filter(entry => entry.lifeStream === true)
    .map(lifeEventIdentity)))
const factPreservingLifeKinds = new Set([
  'RobotRound',
  'HazardWarning',
  'ConditionImpact',
  'ShieldAbsorbed',
  'UnmitigatedDamage',
])
const unifiedActivityEntries = computed(() =>
  props.activityEntries.filter(entry =>
    entry.lifeStream !== true ||
    factPreservingLifeKinds.has(entry.kind) ||
    (!diaryLifeEventIds.value.has(lifeEventIdentity(entry)) &&
      entry.eventPresentation?.eventClass === 'Outcome')))
const visibleEntries = computed(() => newestJournalEntries(diaryEntries.value, activeFilter.value))
const technicalEntries = computed(() => mergeJournal(
  props.technicalEntries,
  props.entries.filter(isJournalDetails),
).sort((left, right) => Date.parse(right.at) - Date.parse(left.at)))

watch(
  () => [diaryEntries.value, props.motionRevision] as const,
  async ([entries, nextRevision], previousState) => {
    const previousRevision = previousState?.[1] ?? nextRevision
    const additions = entries.filter(entry => !previousIds.has(entry.sourceEventId))
    for (const entry of entries) previousIds.add(entry.sourceEventId)
    if (!initialized) {
      initialized = true
      return
    }
    if (additions.length === 0) return
    if (
      props.visible
      && activeView.value === 'diary'
      && props.motionEnabled
      && props.motionJournalEligible
      && nextRevision >= previousRevision
    ) {
      for (const entry of additions) {
        motionEntryIds.value.add(entry.sourceEventId)
        if (
          entry.raidId === props.knockoutMotionRaidId
          && entry.raidResult?.outcome === 'KnockedOut'
        ) knockoutEntryIds.value.add(entry.sourceEventId)
      }
    }
    if (shouldMarkCommsUnread(props.visible, !userHoldingScroll.value)) {
      setUnread(true)
      return
    }
    await nextTick()
    scrollToTop()
  },
  { immediate: true },
)

watch(() => props.visible, async visible => {
  if (!visible) {
    motionEntryIds.value.clear()
    knockoutEntryIds.value.clear()
    receiptFlashTokens.value = {}
    return
  }
  await nextTick()
  const element = container.value
  if (element && canClearCommsUnread(visible, element.scrollTop < 40)) scrollToTop()
})

watch(() => props.motionEnabled, enabled => {
  if (enabled) return
  motionEntryIds.value.clear()
  knockoutEntryIds.value.clear()
  receiptFlashTokens.value = {}
})

watch(activeView, () => {
  motionEntryIds.value.clear()
  knockoutEntryIds.value.clear()
  receiptFlashTokens.value = {}
})

watch(activeFilter, filter => {
  motionEntryIds.value.clear()
  knockoutEntryIds.value.clear()
  receiptFlashTokens.value = {}
  try {
    window.localStorage.setItem(filterStorageKey, filter)
    filterSaveError.value = ''
  } catch (error) {
    filterSaveError.value = 'Diary filter choice could not be saved on this device.'
    console.warn('Unable to persist Diary filter', error)
  }
})

function readDiaryFilter(): DiaryFilter {
  try {
    const stored = window.localStorage.getItem(filterStorageKey)
    return diaryFilters.includes(stored as DiaryFilter)
      ? stored as DiaryFilter
      : 'all'
  } catch (error) {
    console.warn('Unable to read saved Diary filter', error)
    return 'all'
  }
}

function setUnread(unread: boolean) {
  hasUnread.value = unread
  emit('unreadChange', unread)
}

function onScroll() {
  const element = container.value
  if (!element) return
  const nearTop = element.scrollTop < 40
  userHoldingScroll.value = !nearTop
  if (canClearCommsUnread(props.visible, nearTop)) setUnread(false)
}

function scrollToTop() {
  const element = container.value
  if (!element) return
  element.scrollTop = 0
  userHoldingScroll.value = false
  if (props.visible) setUnread(false)
}

function localTime(at: string) {
  return new Intl.DateTimeFormat(undefined, {
    hour: 'numeric',
    minute: '2-digit',
  }).format(new Date(at))
}

function displayFor(event: JournalEntry) {
  return diaryDisplayFor(event)
}

function settlementFor(event: JournalEntry) {
  return props.latestSettlement?.raidId === event.raidId
    && props.latestSettlement.raidResult
    ? props.latestSettlement
    : null
}

function filterLabel(filter: DiaryFilter) {
  return filter === 'all' ? 'All' : `${filter[0].toUpperCase()}${filter.slice(1)}`
}

function isCombatBeat(event: JournalEntry) {
  return event.kind.startsWith('Robot') ||
    event.threadId?.startsWith('robot:') === true
}

function clearEntryMotion(sourceEventId: string) {
  if (motionEntryIds.value.has(sourceEventId))
    playedMotionEntryIds.value.add(sourceEventId)
  if (knockoutEntryIds.value.has(sourceEventId))
    playedKnockoutEntryIds.value.add(sourceEventId)
  motionEntryIds.value.delete(sourceEventId)
  knockoutEntryIds.value.delete(sourceEventId)
}

function onReceiptToggle(sourceEventId: string, target: EventTarget | null) {
  if (!(target instanceof HTMLDetailsElement)) return
  if (!target.open || !props.visible || !props.motionEnabled) {
    receiptFlashTokens.value[sourceEventId] = 0
    return
  }
  receiptFlashTokens.value[sourceEventId] =
    (receiptFlashTokens.value[sourceEventId] ?? 0) + 1
}

function clearReceiptMotion(sourceEventId: string) {
  receiptFlashTokens.value[sourceEventId] = 0
}
</script>

<template>
  <section class="diary-feed" aria-labelledby="diary-heading"
    data-ui-surface="diary-feed">
    <header class="screen-heading diary-heading">
      <div>
        <span class="eyebrow">Newest first</span>
        <h2 id="diary-heading">
          {{ activeView === 'diary' ? 'Diary' : 'Activities & Events' }}
        </h2>
        <p>
          {{ activeView === 'diary'
            ? 'What the Raider says about committed moments.'
            : 'What is actually happening, and who was involved?' }}
        </p>
      </div>
      <div class="diary-heading-actions">
        <button v-if="activeView === 'diary'" type="button" class="text-button" :aria-expanded="legendVisible"
          @click="legendVisible = !legendVisible">What do the marks mean?</button>
        <button v-if="development && activeView === 'diary'" type="button" class="text-button"
          :aria-pressed="detailsVisible" @click="detailsVisible = !detailsVisible">
          Development diagnostics {{ detailsVisible ? 'on' : 'off' }}
        </button>
      </div>
    </header>

    <nav class="diary-view-switch" aria-label="Diary view">
      <button type="button"
        :class="{ active: activeView === 'diary' }"
        :aria-pressed="activeView === 'diary'"
        @click="activeView = 'diary'">Diary</button>
      <button type="button"
        :class="{ active: activeView === 'events' }"
        :aria-pressed="activeView === 'events'"
        @click="activeView = 'events'">Activities &amp; Events</button>
    </nav>

    <nav v-if="activeView === 'diary'" class="diary-filter-chips"
      aria-label="Diary filters" data-ui-surface="diary-filters">
      <button v-for="filter in diaryFilters" :key="filter" type="button"
        :data-ui-surface="`diary-filter-${filter}`"
        :class="{ active: activeFilter === filter }"
        :aria-pressed="activeFilter === filter"
        @click="activeFilter = filter">
        {{ filterLabel(filter) }}
      </button>
    </nav>
    <p v-if="filterSaveError" class="diary-filter-error" role="status">
      {{ filterSaveError }}
    </p>

    <aside v-if="syncState === 'syncing'" class="sync-notice" role="status"
      data-ui-surface="diary-sync">
      Catching up…
    </aside>
    <aside v-else-if="syncState === 'error'" class="sync-notice is-error" role="alert"
      data-ui-surface="diary-sync">
      <span>Diary could not sync</span>
      <button type="button" class="text-button" @click="emit('retry')">Retry</button>
    </aside>

    <aside v-if="activeView === 'diary' && legendVisible" class="diary-legend"
      data-ui-surface="diary-category-legend">
      <span><b>◆</b> Loot</span>
      <span><b>★</b> Rare</span>
      <span><b>↗</b> Handler</span>
      <span><b>!</b> Danger</span>
      <span><b>→</b> Extraction</span>
      <span><b>×</b> Knocked out</span>
      <span><b>▣</b> Settlement</span>
    </aside>

    <ActivitiesEventsPanel
      v-if="activeView === 'events'"
      :entries="unifiedActivityEntries"
      :shared-state="retireRaidEntries ? null : sharedState"
    />

    <div v-if="activeView === 'diary'" ref="container"
      class="comms-scroll diary-scroll" @scroll="onScroll">
      <ol class="unified-diary">
        <li v-for="event in visibleEntries" :key="event.sourceEventId"
          class="diary-entry"
          data-ui-surface="diary-entry"
          :class="[
            `diary-${displayFor(event).category}`,
            `diary-emphasis-${displayFor(event).emphasis}`,
            {
              'is-new-commit': motionEntryIds.has(event.sourceEventId),
              'is-knockout-after-motion': knockoutEntryIds.has(event.sourceEventId),
            },
          ]"
          :data-motion-replayed="playedMotionEntryIds.has(event.sourceEventId)
            ? 'true' : undefined"
          :data-knockout-motion-replayed="playedKnockoutEntryIds.has(event.sourceEventId)
            ? 'true' : undefined"
          @animationend.self="clearEntryMotion(event.sourceEventId)">
          <time :datetime="event.at">{{ localTime(event.at) }}</time>
          <div class="diary-entry-body">
            <div class="diary-entry-line">
              <span class="diary-mark"
                :aria-label="diaryMark(displayFor(event)).label">
                {{ diaryMark(displayFor(event)).icon }}
              </span>
              <DiaryEntryText :event="event" />
            </div>
            <RaidResultCard v-if="event.raidResult"
              :result="event.raidResult"
              :settlement="settlementFor(event)"
              compact @open-records="emit('openRecords')" />
            <details v-if="isCombatBeat(event) && event.combatReceipt" class="combat-receipt"
              data-ui-surface="combat-receipt-toggle"
              @toggle="onReceiptToggle(event.sourceEventId, $event.target)">
              <summary>
                Fight receipt
              </summary>
              <div class="combat-receipt-motion"
                :class="{ 'is-receipt-expanded': (receiptFlashTokens[event.sourceEventId] ?? 0) > 0 }"
                @animationend="clearReceiptMotion(event.sourceEventId)">
                <CombatReceipt :receipt="event.combatReceipt"
                  :attack-flash-token="receiptFlashTokens[event.sourceEventId] ?? 0" />
              </div>
            </details>
            <aside v-else-if="isCombatBeat(event)" class="combat-receipt-unavailable"
              :data-ui-surface="'combat-receipt-unavailable'" role="note">
              Receipt filed with A.R.C. Records. A.R.C. Records is not hiring.
            </aside>
            <p v-if="development && detailsVisible && event.flavor"
              class="diary-generated-aside">{{ event.flavor }}</p>
          </div>
        </li>
      </ol>
      <p v-if="!visibleEntries.length" class="empty"
        data-ui-surface="diary-empty">
        The diary is quiet. The Raider is not obligated to fill silence.
      </p>

      <section v-if="development && detailsVisible" class="technical-log"
        aria-label="Development diagnostics">
        <div class="technical-log-heading">
          <strong>Development diagnostics</strong>
          <span>{{ technicalEntries.length }} committed records · {{ transport }}</span>
        </div>
        <ol>
          <li v-for="event in technicalEntries" :key="event.sourceEventId">
            <code>{{ new Date(event.at).toLocaleString() }}</code>
            <strong>{{ event.channel }} / {{ event.kind }}</strong>
            <p>{{ event.text }}</p>
            <small>Source {{ event.sourceEventId }}</small>
          </li>
        </ol>
      </section>
    </div>

    <div v-if="activeView === 'diary' && hasUnread" class="unread-banner">
      <button class="unread-jump" @click="scrollToTop">
        New entry — jump to latest
      </button>
    </div>
  </section>
</template>
