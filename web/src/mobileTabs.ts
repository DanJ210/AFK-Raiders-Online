import { computed, getCurrentInstance, onBeforeUnmount, onMounted, ref } from 'vue'

export const mobileTabs = [
  { id: 'hub', label: 'Hub', icon: '⌂' },
  { id: 'raider', label: 'Raider', icon: '◆' },
  { id: 'comms', label: 'Comms', icon: '●' },
  { id: 'signal', label: 'Signal', icon: '⚡' },
  { id: 'stash', label: 'Stash', icon: '▤' },
] as const

export type MobileTabId = typeof mobileTabs[number]['id']

export function isMobileTab(value: unknown): value is MobileTabId {
  return typeof value === 'string' && mobileTabs.some(tab => tab.id === value)
}

export function useMobileTabs(initialTab: MobileTabId = 'comms') {
  const activeTab = ref<MobileTabId>(initialTab)
  const mobileQuery = typeof window === 'undefined'
    ? null
    : window.matchMedia('(max-width: 640px)')
  const isMobileViewport = ref(mobileQuery?.matches ?? false)
  const activeTabDefinition = computed(
    () => mobileTabs.find(tab => tab.id === activeTab.value) ?? mobileTabs[2],
  )

  const updateMobileViewport = (event: MediaQueryListEvent) => {
    isMobileViewport.value = event.matches
  }

  if (getCurrentInstance()) {
    onMounted(() => mobileQuery?.addEventListener('change', updateMobileViewport))
    onBeforeUnmount(() => mobileQuery?.removeEventListener('change', updateMobileViewport))
  }

  function selectTab(tab: MobileTabId) {
    if (!isMobileTab(tab)) return false
    activeTab.value = tab
    return true
  }

  return {
    activeTab,
    activeTabDefinition,
    isMobileViewport,
    selectTab,
    tabs: mobileTabs,
  }
}

export function shouldMarkCommsUnread(
  panelVisible: boolean,
  journalAtNewest: boolean,
) {
  return !panelVisible || !journalAtNewest
}

export function canClearCommsUnread(
  panelVisible: boolean,
  journalAtNewest: boolean,
) {
  return panelVisible && journalAtNewest
}
