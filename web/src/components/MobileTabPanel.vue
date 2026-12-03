<script setup lang="ts">
import type { MobileTabId } from '../mobileTabs'

defineProps<{
  tab: MobileTabId
  activeTab: MobileTabId
  mobileOnly?: boolean
}>()
</script>

<template>
  <div
    class="mobile-tab-panel"
    :class="{
      'is-mobile-active': activeTab === tab,
      'is-mobile-only': mobileOnly,
    }"
    :data-mobile-tab="tab"
  >
    <slot />
  </div>
</template>
