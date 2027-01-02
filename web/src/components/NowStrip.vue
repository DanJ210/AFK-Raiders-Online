<script setup lang="ts">
import { computed, ref } from 'vue'
import {
  formatElapsedSince, formatRelativeWait, type AroundMeView, type NowView,
} from '../ux3'
import { extractionRemainingPercent, isRaidRailPhase, raidRailPosition } from '../motion'

const props = defineProps<{
  view: NowView
  clientNow: number
  serverOffset: number
  around?: AroundMeView['compact'] | null
  motionRevision: number
  motionEnabled: boolean
}>()

const helpOpen = ref(false)
const progress = computed(() => Math.max(0, Math.min(
  100,
  Math.floor(
    (props.view.activity?.progressPermille ?? props.view.progressPermille) / 50,
  ) * 5,
)))
const activity = computed(() => props.view.activity ?? null)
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
const showRaidRail = computed(() => isRaidRailPhase(props.view.phase))
const railPosition = computed(() => raidRailPosition(props.view.phase))
const isExtracting = computed(() => props.view.phase === 'Extracting')
const extractionRemaining = computed(() =>
  extractionRemainingPercent(props.view.progressPermille))
const lifeLoopSteps = ['Hub', 'Ready', 'Raid', 'Extracting', 'Home']
const lifeLoopStepIndex = computed(() => {
  if (props.view.phase === 'Hub') return 0
  if (props.view.phase === 'Deploying' || props.view.phase === 'Pod ride') return 1
  if (props.view.phase === 'Extracting') return 3
  if (props.view.phase === 'Settled' || props.view.phase === 'Home') return 4
  return 2
})
</script>

<template>
  <section class="now-strip" :class="{ 'is-extracting': isExtracting }"
    aria-label="Current Raider activity"
    data-ui-surface="now-current"
    :data-motion-enabled="motionEnabled"
    :data-motion-revision="motionRevision">
    <div class="now-heading">
      <span class="eyebrow">{{ view.raidCurrentAction ? 'Current Action' : 'Now' }}</span>
      <button type="button" class="help-button" aria-label="About Now progress"
        :aria-expanded="helpOpen" @click="helpOpen = !helpOpen">?</button>
    </div>
    <div v-if="view.raidCurrentAction" class="raid-current-action"
      data-ui-surface="raid-current-action">
      <p class="raid-current-action-line">
        RAID · {{ view.raidCurrentAction.map }}
        <span aria-hidden="true"> › </span>
        {{ view.raidCurrentAction.zone }}
        <span aria-hidden="true"> › </span>
        {{ view.raidCurrentAction.location }}
        <span aria-hidden="true"> › </span>
        {{ view.raidCurrentAction.action }}
        <span aria-hidden="true"> › </span>
        {{ view.raidCurrentAction.participants }}
      </p>
      <p class="raid-current-action-stage">
        The Courtesy Flash · {{ view.raidCurrentAction.courtesyFlashStage }}
      </p>
      <ol class="life-loop-stepper" aria-label="Raider life loop">
        <li v-for="(step, index) in lifeLoopSteps" :key="step"
          :class="{
            complete: index < lifeLoopStepIndex,
            current: index === lifeLoopStepIndex,
          }"
          :aria-current="index === lifeLoopStepIndex ? 'step' : undefined">
          {{ step }}
        </li>
      </ol>
    </div>
    <p v-if="!activity" class="now-sentence">{{ view.sentence }}</p>
    <div v-if="activity" class="now-activity"
      data-ui-surface="now-activity">
      <p class="now-activity-header">{{ activity.header }}</p>
      <p class="now-activity-caption">{{ activity.stageCaption }}</p>
      <p class="now-sentence">{{ view.sentence }}</p>
      <div class="now-progress-row now-activity-progress"
        data-ui-surface="now-progress">
        <span class="now-progress-bar" role="progressbar"
          :aria-label="`${activity.header}: ${activity.stageCaption}`"
          :aria-valuetext="`${activity.stageCaption}, ${progress}%`"
          :aria-valuenow="progress"
          aria-valuemin="0" aria-valuemax="100">
          <i :style="{ width: `${progress}%` }" />
        </span>
        <span>{{ label }}</span>
      </div>
      <p class="now-activity-context">
        {{ activity.contextLabel }}
        <span aria-hidden="true"> · </span>
        Stage {{ activity.stageIndex }} of {{ activity.stageCount }}
      </p>
    </div>
    <div v-else-if="showRaidRail" class="now-raid-rail" data-ui-surface="now-progress">
      <div class="now-rail-labels" aria-hidden="true">
        <span>Deploy</span>
        <span>Search</span>
        <span>Extract</span>
      </div>
      <div class="now-rail-track" role="progressbar"
        :aria-label="`Raid stage: ${view.phase}`"
        :aria-valuetext="view.phase"
        :aria-valuenow="railPosition"
        aria-valuemin="0" aria-valuemax="100">
        <i :style="{ left: `${railPosition}%` }" />
        <span class="now-extraction-fill"
          v-if="isExtracting"
          :style="{ width: `${extractionRemaining}%` }" />
      </div>
      <span class="now-stage-label">{{ label }}</span>
    </div>
    <div v-else class="now-progress-row" data-ui-surface="now-progress">
      <span class="now-progress-bar" role="progressbar"
        :aria-label="label" :aria-valuenow="progress"
        aria-valuemin="0" aria-valuemax="100">
        <i :style="{ width: `${progress}%` }" />
      </span>
      <span>{{ label }}</span>
    </div>
    <div v-if="encounter && !activity" class="now-encounter-vitals">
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
      Raider Condition and shield as committed. A Hub activity uses the accepted
      server stage and 5% progress; the browser countdown cannot finish it.
    </p>
  </section>
</template>
