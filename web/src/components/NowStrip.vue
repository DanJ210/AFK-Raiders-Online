<script setup lang="ts">
import { computed, ref } from 'vue'
import {
  formatElapsedSince, formatRelativeWait, type AroundMeView, type NowView,
} from '../ux3'

const props = defineProps<{
  view: NowView
  clientNow: number
  serverOffset: number
  around?: AroundMeView['compact'] | null
}>()

const helpOpen = ref(false)
const progress = computed(() => Math.max(
  0, Math.min(100, Math.round(props.view.progressPermille / 10)),
))
const encounter = computed(() => props.view.encounter ?? null)
const label = computed(() => {
  const elapsed = formatElapsedSince(
    props.view.startedAt, props.clientNow, props.serverOffset,
  )
  if (elapsed)
    return `${props.view.phase} · for ${elapsed}`
  const wait = formatRelativeWait(props.view.endsAt, props.clientNow, props.serverOffset)
  return wait ? `${props.view.phase} · ${wait} left` : props.view.phase
})
const encounterPercent = (permille: number) => Math.max(
  0, Math.min(100, Math.round(permille / 10)),
)
</script>

<template>
  <section class="now-strip" aria-label="Current Raider activity"
    data-ui-surface="now-current">
    <div class="now-heading">
      <span class="eyebrow">Now</span>
      <button type="button" class="help-button" aria-label="About Now progress"
        :aria-expanded="helpOpen" @click="helpOpen = !helpOpen">?</button>
    </div>
    <p class="now-sentence">{{ view.sentence }}</p>
    <div class="now-progress-row" data-ui-surface="now-progress">
      <span class="now-progress-bar" role="progressbar"
        :aria-label="label" :aria-valuenow="progress"
        aria-valuemin="0" aria-valuemax="100">
        <i :style="{ width: `${progress}%` }" />
      </span>
      <span>{{ label }}</span>
    </div>
    <div v-if="encounter" class="now-encounter-vitals">
      <div class="encounter-vital">
        <div><span>{{ encounter.robotName }}</span><small>Robot</small></div>
        <span class="now-progress-bar" role="progressbar"
          :aria-label="`${encounter.robotName} condition`"
          :aria-valuenow="encounterPercent(encounter.robotConditionPermille)"
          aria-valuemin="0" aria-valuemax="100">
          <i :style="{ width: `${encounterPercent(encounter.robotConditionPermille)}%` }" />
        </span>
      </div>
      <div class="encounter-vital">
        <div><span>Raider</span><small>Condition</small></div>
        <span class="now-progress-bar" role="progressbar"
          aria-label="Raider Condition"
          :aria-valuenow="encounterPercent(encounter.raiderConditionPermille)"
          aria-valuemin="0" aria-valuemax="100">
          <i :style="{ width: `${encounterPercent(encounter.raiderConditionPermille)}%` }" />
        </span>
      </div>
      <div v-if="encounter.shieldChargePermille !== null
          && encounter.shieldChargePermille !== undefined" class="encounter-vital">
        <div><span>Shield</span><small>Charge</small></div>
        <span class="now-progress-bar" role="progressbar"
          aria-label="Shield Charge"
          :aria-valuenow="encounterPercent(encounter.shieldChargePermille)"
          aria-valuemin="0" aria-valuemax="100">
          <i :style="{ width: `${encounterPercent(encounter.shieldChargePermille)}%` }" />
        </span>
      </div>
    </div>
    <div v-if="around" class="now-around" data-ui-surface="now-around-me"
      :data-stage="around.deadline?.stage ?? 0">
      <span class="eyebrow">Around me</span>
      <p class="now-around-line">
        <span>{{ around.together }}</span>
        <span>{{ around.othersDeployed === 0
          ? 'No other Raiders deployed'
          : around.othersDeployed === 1
            ? '1 other Raider deployed'
            : `${around.othersDeployed} other Raiders deployed` }}</span>
      </p>
      <p v-if="around.hazard" class="now-around-hazard">{{ around.hazard }}</p>
      <div v-if="around.deadline" class="now-around-deadline">
        <span>{{ around.deadline.label }}</span>
        <span class="now-progress-bar now-deadline-bar" role="progressbar"
          :aria-label="`Raid deadline: ${around.deadline.label}`"
          :aria-valuenow="around.deadline.barPercent"
          :aria-valuetext="around.deadline.label"
          aria-valuemin="0" aria-valuemax="100">
          <i :style="{ width: `${around.deadline.barPercent}%` }" />
        </span>
      </div>
    </div>
    <p v-if="helpOpen" class="inline-help" data-ui-surface="now-help">
      The top bar shows live Condition during a raid and historical last-raid
      Condition at Home. During an encounter, the smaller bars show the robot,
      Raider Condition and shield as committed.
    </p>
  </section>
</template>
