<script setup lang="ts">
import { computed, ref } from 'vue'
import { formatRelativeWait, type NowView } from '../ux3'

const props = defineProps<{
  view: NowView
  clientNow: number
  serverOffset: number
}>()

const helpOpen = ref(false)
const progress = computed(() => Math.max(
  0, Math.min(100, Math.round(props.view.progressPermille / 10)),
))
const label = computed(() => {
  if (props.view.progressKind === 'rounds')
    return props.view.phase
  const wait = formatRelativeWait(
    props.view.endsAt, props.clientNow, props.serverOffset,
  )
  return wait
    ? `${props.view.phase} · ${wait === 'ready now'
      ? 'finishing now'
      : wait === 'under a minute'
        ? 'under a minute left'
        : `about ${wait} left`}`
    : props.view.phase
})
</script>

<template>
  <section class="now-strip" aria-label="Current Raider activity">
    <div class="now-heading">
      <span class="eyebrow">Now</span>
      <button type="button" class="help-button" aria-label="About Now progress"
        :aria-expanded="helpOpen" @click="helpOpen = !helpOpen">?</button>
    </div>
    <p class="now-sentence">{{ view.sentence }}</p>
    <div class="now-progress-row">
      <span class="now-progress-bar" role="progressbar"
        :aria-label="label" :aria-valuenow="progress"
        aria-valuemin="0" aria-valuemax="100">
        <i :style="{ width: `${progress}%` }" />
      </span>
      <span>{{ label }}</span>
    </div>
    <p v-if="helpOpen" class="inline-help">
      This bar covers the current phase only: the ride, search, fight, packing
      step or extraction wait shown in the sentence.
    </p>
  </section>
</template>
