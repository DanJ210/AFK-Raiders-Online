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
      :class="{ active: activeTab === tab.id, 'is-diary': tab.id === 'diary' }"
      :aria-current="activeTab === tab.id ? 'page' : undefined"
      @click="emit('select', tab.id)"
    >
      <span class="mobile-tab-icon" aria-hidden="true">{{ tab.icon }}</span>
      <span>{{ tab.label }}</span>
      <span v-if="tab.id === 'diary' && unreadComms" class="mobile-tab-dot" aria-label="Unread diary entry"></span>
      <span v-else-if="tab.id === 'handler' && signalPending" class="mobile-tab-dot" aria-label="Pending Signal nudge"></span>
      <span v-else-if="tab.id === 'gear' && stashCount > 0" class="mobile-tab-count">{{ stashCount }}</span>
    </button>
  </nav>
</template>
