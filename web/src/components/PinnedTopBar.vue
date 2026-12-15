<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import {
  formatRelativeWait,
  raiderConditionWord,
  type ConditionPresentation,
} from '../ux3'
import { addedItemsByIdentity, shouldAnimateCommittedChange } from '../motion'

const props = defineProps<{
  condition: ConditionPresentation
  signal: number
  maxSignal: number
  nextSignalAt?: string | null
  backpackCount: number
  backpackValue: number
  credits: number
  clientNow: number
  serverOffset: number
  backpackItems: { instanceId: string; value: number }[]
  motionRevision: number
  motionEnabled: boolean
}>()

const help = ref<string | null>(null)
const conditionPercent = computed(() => props.condition.maxCondition
  && props.condition.condition !== null
  && props.condition.maxCondition > 0
  ? Math.max(0, Math.min(
      100,
      Math.round(props.condition.condition / props.condition.maxCondition * 100),
    ))
  : 0)
const nextSignal = computed(() => formatRelativeWait(
  props.nextSignalAt, props.clientNow, props.serverOffset,
))
const conditionDropCue = ref(0)
const conditionGhost = ref<{ from: number; to: number } | null>(null)
const backpackCue = ref(0)
const backpackHighValueCue = ref(false)

watch(() => props.motionEnabled, enabled => {
  if (enabled) return
  conditionDropCue.value = 0
  conditionGhost.value = null
  backpackCue.value = 0
  backpackHighValueCue.value = false
})

watch(() => props.condition.mode, mode => {
  if (mode === 'live') return
  conditionDropCue.value = 0
  conditionGhost.value = null
  backpackCue.value = 0
  backpackHighValueCue.value = false
})

watch(
  () => [
    props.condition.mode === 'live' ? conditionPercent.value : null,
    props.motionRevision,
  ] as const,
  ([nextCondition, nextRevision], [previousCondition, previousRevision]) => {
    if (
      nextCondition !== null
      && previousCondition !== null
      && shouldAnimateCommittedChange(
        props.motionEnabled,
        previousRevision,
        nextRevision,
        String(previousCondition),
        String(nextCondition),
      )
      && nextCondition < previousCondition
    ) {
      conditionGhost.value = { from: previousCondition, to: nextCondition }
      conditionDropCue.value++
    }
  },
)

watch(
  () => [props.backpackItems, props.motionRevision] as const,
  ([nextItems, nextRevision], [previousItems, previousRevision]) => {
    if (!shouldAnimateCommittedChange(
      props.motionEnabled,
      previousRevision,
      nextRevision,
      previousItems.map(item => item.instanceId).join('|'),
      nextItems.map(item => item.instanceId).join('|'),
    )) return
    const added = addedItemsByIdentity(previousItems, nextItems)
    if (!added.length) return
    backpackHighValueCue.value = added.some(item => item.value >= 150)
    backpackCue.value++
  },
)

function toggleHelp(topic: string) {
  help.value = help.value === topic ? null : topic
}
</script>

<template>
  <div class="pinned-wrap" :data-motion-enabled="motionEnabled">
    <section class="pinned-bar" aria-label="Raider at a glance">
      <button v-if="condition.mode !== 'unavailable'"
        class="pinned-stat pinned-condition"
        :class="{ 'is-historical': condition.mode === 'last-raid' }"
        data-ui-surface="pinned-condition"
        :data-condition-mode="condition.mode"
        type="button"
        aria-haspopup="true" :aria-expanded="help === 'condition'"
        @click="toggleHelp('condition')">
        <template v-if="condition.mode === 'live'">
          <span class="stat-label">Condition</span>
          <strong>{{ condition.condition }}/{{ condition.maxCondition }}</strong>
          <span class="stat-word">{{ raiderConditionWord(conditionPercent) }}</span>
          <span :key="conditionDropCue" class="microbar condition-motion-bar"
            :class="{ 'is-condition-drop': conditionDropCue && conditionGhost }">
            <i :style="{ width: `${conditionPercent}%` }" />
            <b v-if="conditionGhost" class="condition-ghost"
              :style="{
                left: `${conditionGhost.to}%`,
                width: `${Math.max(0, conditionGhost.from - conditionGhost.to)}%`,
              }" />
          </span>
        </template>
        <template v-else>
          <span class="stat-label">Condition</span>
          <strong>{{ condition.label }}</strong>
          <span class="stat-word">Recorded when the raid ended</span>
        </template>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-signal"
        aria-haspopup="true" :aria-expanded="help === 'signal'"
        @click="toggleHelp('signal')">
        <span class="stat-label">Signal</span>
        <strong>{{ signal }}/{{ maxSignal }}</strong>
        <span class="stat-word">{{ nextSignal ? `+1 in ${nextSignal}` : 'Full' }}</span>
        <span class="microbar"><i class="signal-fill"
          :style="{ width: `${maxSignal ? signal / maxSignal * 100 : 0}%` }" /></span>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-backpack"
        aria-haspopup="true" :aria-expanded="help === 'backpack'"
        @click="toggleHelp('backpack')">
        <span class="stat-label">Backpack</span>
        <strong :key="backpackCue"
          :class="{
            'is-backpack-pop': backpackCue,
            'is-backpack-glow': backpackCue && backpackHighValueCue,
          }">
          {{ backpackCount }} {{ backpackCount === 1 ? 'item' : 'items' }}
        </strong>
        <span class="stat-word">{{ backpackValue.toLocaleString() }} cr at risk</span>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-credits"
        aria-haspopup="true" :aria-expanded="help === 'credits'"
        @click="toggleHelp('credits')">
        <span class="stat-label">Credits</span>
        <strong>{{ credits.toLocaleString() }} cr</strong>
        <span class="stat-word">Raider-owned</span>
      </button>
    </section>
    <aside v-if="help" class="pinned-help" role="status">
      <p v-if="help === 'condition'">
        <template v-if="condition.mode === 'last-raid'">
          This is the Raider's Condition when the last raid ended, not a current
          Home or recovery value.
        </template>
        <template v-else>
          Condition tracks how much trouble the Raider's body can still accept.
          It is separate from gear condition.
        </template>
      </p>
      <p v-else-if="help === 'signal'">
        Signal is your limited radio budget. It regenerates by one per hour and is
        spent only when the server accepts an action.
      </p>
      <p v-else-if="help === 'backpack'">
        Only items currently carried in this raid count here. Home Stash items are
        shown in Gear.
      </p>
      <p v-else>
        Credits pay for the Raider's autonomous repairs and supplies. Signals never
        buy a specific item.
      </p>
      <button type="button" class="text-button" @click="help = null">Close</button>
    </aside>
  </div>
</template>
