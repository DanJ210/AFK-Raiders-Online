<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { enrichmentExplanation, newestJournalEntries } from '../journal'
import { canClearCommsUnread, shouldMarkCommsUnread } from '../mobileTabs'
import DiaryEntryText from './DiaryEntryText.vue'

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
  itemName?: string | null
  itemValue?: number | null
  itemInstanceId?: string | null
  opportunityId?: string | null
  reason?: string | null
  threadId?: string | null
}

const props = defineProps<{
  entries: JournalEntry[]
  technicalEntries: JournalEntry[]
  transport: string
  visible: boolean
  narratorStatus: { generator: string; available: boolean; mode: string } | null
}>()

const emit = defineEmits<{
  unreadChange: [unread: boolean]
}>()

const detailsVisible = ref(false)
const container = ref<HTMLElement | null>(null)
const userHoldingScroll = ref(false)
const hasUnread = ref(false)
const previousIds = new Set<string>()
let initialized = false

const visibleEntries = computed(() => newestJournalEntries(props.entries, 'all'))
const technicalEntries = computed(() => [...props.technicalEntries]
  .sort((left, right) => Date.parse(right.at) - Date.parse(left.at)))

watch(() => props.entries, async entries => {
  const additions = entries.filter(entry => !previousIds.has(entry.sourceEventId))
  for (const entry of entries) previousIds.add(entry.sourceEventId)
  if (!initialized) {
    initialized = true
    return
  }
  if (additions.length === 0) return
  if (shouldMarkCommsUnread(props.visible, !userHoldingScroll.value)) {
    setUnread(true)
    return
  }
  await nextTick()
  scrollToTop()
}, { immediate: true })

watch(() => props.visible, async visible => {
  if (!visible) return
  await nextTick()
  const element = container.value
  if (element && canClearCommsUnread(visible, element.scrollTop < 40)) scrollToTop()
})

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
</script>

<template>
  <section class="panel diary-feed" aria-labelledby="diary-heading">
    <div class="comms-header">
      <div>
        <p class="eyebrow">FOLLOW THE RAIDER / ONE CHRONOLOGICAL FEED</p>
        <h2 id="diary-heading">Diary</h2>
      </div>
      <button
        type="button"
        class="details-toggle"
        :aria-pressed="detailsVisible"
        @click="detailsVisible = !detailsVisible"
      >
        Details {{ detailsVisible ? 'on' : 'off' }}
      </button>
    </div>

    <div ref="container" class="comms-scroll diary-scroll" @scroll="onScroll">
      <ol class="unified-diary">
        <li v-for="event in visibleEntries" :key="event.sourceEventId">
          <time :datetime="event.at">{{ localTime(event.at) }}</time>
          <div class="diary-entry-body">
            <DiaryEntryText :event="event" />
            <p v-if="detailsVisible && event.flavor" class="diary-generated-aside">
              Accepted narrator output: {{ event.flavor }}
            </p>
          </div>
        </li>
      </ol>
      <p v-if="!visibleEntries.length" class="empty">The diary is quiet. The Raider is not obligated to fill silence.</p>

      <section v-if="detailsVisible" class="technical-log" aria-label="Raw technical event log">
        <div class="technical-log-heading">
          <strong>Raw technical event log</strong>
          <span>{{ technicalEntries.length }} committed records · {{ transport }}</span>
        </div>
        <p v-if="narratorStatus" class="technical-narrator-status">
          Narrator: {{ narratorStatus.mode }} · {{ narratorStatus.generator }} ·
          {{ narratorStatus.available ? 'available' : 'unavailable' }}.
        </p>
        <ol>
          <li v-for="event in technicalEntries" :key="event.sourceEventId">
            <code>{{ new Date(event.at).toLocaleString() }}</code>
            <strong>{{ event.channel }} / {{ event.kind }}</strong>
            <p>{{ event.text }}</p>
            <small v-if="event.narrativeSource || event.enrichmentStatus">
              Narration: {{ event.narrativeSource || 'CanonFallback' }} /
              {{ event.enrichmentStatus || 'NotRequested' }}.
              {{ enrichmentExplanation(event.enrichmentStatus, event.enrichmentReason) }}
            </small>
            <small>Source {{ event.sourceEventId }}</small>
          </li>
        </ol>
      </section>
    </div>

    <div v-if="hasUnread" class="unread-banner">
      <button class="unread-jump" @click="scrollToTop">
        ↑ New diary entry (click to jump to latest)
      </button>
    </div>
  </section>
</template>
