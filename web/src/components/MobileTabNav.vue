<script setup lang="ts">
import type { MobileTabId } from '../mobileTabs'
import { mobileTabs } from '../mobileTabs'

defineProps<{
  activeTab: MobileTabId
  unreadComms: boolean
  signalPending: boolean
  stashCount: number
}>()

const emit = defineEmits<{
  select: [tab: MobileTabId]
}>()
</script>

<template>
  <nav class="mobile-tab-nav" aria-label="Handler console sections">
    <button
      v-for="tab in mobileTabs"
      :key="tab.id"
      type="button"
      class="mobile-tab-button"
      :class="{ active: activeTab === tab.id, 'is-comms': tab.id === 'comms' }"
      :aria-current="activeTab === tab.id ? 'page' : undefined"
      @click="emit('select', tab.id)"
    >
      <span class="mobile-tab-icon" aria-hidden="true">{{ tab.icon }}</span>
      <span>{{ tab.label }}</span>
      <span v-if="tab.id === 'comms' && unreadComms" class="mobile-tab-dot" aria-label="Unread Comms"></span>
      <span v-else-if="tab.id === 'signal' && signalPending" class="mobile-tab-dot" aria-label="Pending Signal nudge"></span>
      <span v-else-if="tab.id === 'stash' && stashCount > 0" class="mobile-tab-count">{{ stashCount }}</span>
    </button>
  </nav>
</template>
