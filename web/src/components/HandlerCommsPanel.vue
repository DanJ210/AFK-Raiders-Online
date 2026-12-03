<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { enrichmentExplanation, journalCategories, narrationLabel, newestJournalEntries } from '../journal'
import { canClearCommsUnread, shouldMarkCommsUnread } from '../mobileTabs'
import CollapsiblePanel from './CollapsiblePanel.vue'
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
  transport: string
  visible: boolean
}>()

const emit = defineEmits<{
  unreadChange: [unread: boolean]
}>()

const filter = ref<'all' | 'diary' | 'hub' | 'encounters'>('all')
const container = ref<HTMLElement | null>(null)
const userHoldingScroll = ref(false)
const hasUnread = ref(false)
const previousIds = new Set<string>()
let initialized = false

const filteredEntries = computed(
  () => newestJournalEntries(props.entries, filter.value),
)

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
  if (element && canClearCommsUnread(visible, element.scrollTop < 40)) {
    scrollToTop()
  }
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
</script>

<template>
  <CollapsiblePanel class="panel comms" label="Continuous Handler Comms journal">
    <div class="comms-header">
      <div>
        <p class="eyebrow">CONTINUOUS COMMS JOURNAL / CROSS-RAID PARODY FEED</p>
        <h2>Handler channel / {{ transport }}</h2>
      </div>
      <div class="comms-filter-tabs">
        <button :class="{ active: filter === 'all' }" class="filter-tab" @click="filter = 'all'">
          All ({{ entries.length }})
        </button>
        <button :class="{ active: filter === 'diary' }" class="filter-tab" @click="filter = 'diary'">
          Diary
        </button>
        <button :class="{ active: filter === 'hub' }" class="filter-tab" @click="filter = 'hub'">
          Hub
        </button>
        <button :class="{ active: filter === 'encounters' }" class="filter-tab" @click="filter = 'encounters'">
          Encounters
        </button>
      </div>
    </div>

    <div ref="container" class="comms-scroll" @scroll="onScroll">
      <ol>
        <li v-for="event in filteredEntries" :key="event.sourceEventId" :class="`channel-${event.channel.toLowerCase()}`">
          <div class="comms-meta">
            <code>{{ new Date(event.at).toLocaleTimeString() }}</code>
            <span
              v-for="category in journalCategories(event)"
              :key="category"
              class="channel-badge"
              :class="`badge-${category.toLowerCase()}`"
            >
              {{ category }}
            </span>
            <span class="kind-tag">{{ event.kind }}</span>
            <details>
              <summary class="kind-tag" :title="enrichmentExplanation(event.enrichmentStatus, event.enrichmentReason)">
                {{ narrationLabel(event.narrativeSource) }}
              </summary>
              <p class="comms-text">{{ enrichmentExplanation(event.enrichmentStatus, event.enrichmentReason) }}</p>
              <p class="comms-text">Source: {{ event.narrativeSource || 'CanonFallback' }} / Status: {{ event.enrichmentStatus || 'NotRequested' }}</p>
              <p v-if="event.enrichmentReason" class="comms-text">Reason: {{ event.enrichmentReason }}</p>
            </details>
            <span v-if="event.raidId" class="raid-tag">#{{ event.raidId.slice(0, 6) }}</span>
          </div>
          <DiaryEntryText :event="event" />
          <p v-if="event.flavor" class="comms-text">Optional Raider aside [Generated]: {{ event.flavor }}</p>
        </li>
      </ol>
      <p v-if="!filteredEntries.length" class="empty">No Comms recorded in this channel yet.</p>
    </div>

    <div v-if="hasUnread" class="unread-banner">
      <button class="unread-jump" @click="scrollToTop">
        ↑ New transmission received (click to jump to latest)
      </button>
    </div>
  </CollapsiblePanel>
</template>
