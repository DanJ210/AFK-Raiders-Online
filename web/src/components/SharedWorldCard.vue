<script setup lang="ts">
import { ref, watch } from 'vue'
import { shouldAnimateCommittedChange } from '../motion'
import type { AroundMeView } from '../ux3'

const props = defineProps<{
  view: AroundMeView
  motionRevision: number
  motionEnabled: boolean
}>()

const listNames = (names: string[]) => names.join(', ')
const attackFlashCue = ref(0)

watch(() => props.motionEnabled, enabled => {
  if (!enabled) attackFlashCue.value = 0
})

watch(
  () => [
    `${props.view.robot?.roundsResolved ?? 0}:${props.view.robot?.attackName ?? ''}`,
    props.motionRevision,
  ] as const,
  ([nextAttack, nextRevision], [previousAttack, previousRevision]) => {
    if (
      props.view.robot?.attackName
      && shouldAnimateCommittedChange(
        props.motionEnabled,
        previousRevision,
        nextRevision,
        previousAttack,
        nextAttack,
      )
    ) attackFlashCue.value++
  },
)
</script>

<template>
  <article class="console-card around-me" data-ui-surface="raider-around-me"
    :data-motion-enabled="motionEnabled">
    <header class="around-heading">
      <span class="eyebrow">Around me</span>
      <h3>Who else is out here</h3>
    </header>
    <div class="around-grid">
      <section class="around-section" aria-label="Raiders in this world"
        data-ui-surface="around-roster">
        <h4>Raiders in this world</h4>
        <ul class="around-list">
          <li v-for="raider in view.raiders" :key="raider.key">
            <strong>{{ raider.callsign }}<small v-if="raider.isMe"> (my Raider)</small></strong>
            <span>{{ raider.where }}<template v-if="raider.doing"> · {{ raider.doing }}</template></span>
          </li>
        </ul>
      </section>

      <section class="around-section" aria-label="Who is where"
        data-ui-surface="around-places">
        <h4>Who is where</h4>
        <ul class="around-list">
          <li v-for="place in view.places" :key="place.location">
            <strong>{{ place.location }}</strong>
            <span>{{ place.callsigns.length ? listNames(place.callsigns) : 'Empty' }}</span>
          </li>
        </ul>
        <p v-if="view.onTheWay.length" class="around-note">
          On the way: {{ listNames(view.onTheWay) }}
        </p>
      </section>

      <section class="around-section" aria-label="Finds"
        data-ui-surface="around-opportunities">
        <h4>Finds</h4>
        <ul v-if="view.opportunities.length" class="around-list around-stack">
          <li v-for="opportunity in view.opportunities" :key="opportunity.key">
            <strong>{{ opportunity.title }}</strong>
            <span>{{ opportunity.status }} · {{ opportunity.location }}</span>
            <span class="around-note">{{ opportunity.participantsText }}</span>
          </li>
        </ul>
        <p v-else class="around-note">Nothing out here has been marked as a find.</p>
      </section>

      <section class="around-section" aria-label="Robot"
        data-ui-surface="around-robot">
        <h4>Robot</h4>
        <template v-if="view.robot">
          <p class="around-robot-name">
            <strong>{{ view.robot.name }}</strong>
            <span>
              {{ view.robot.state === 'Fighting'
                ? `Fighting at ${view.robot.location}`
                : view.robot.state === 'Defeated'
                  ? `Defeated at ${view.robot.location}`
                  : 'Escaped' }}
            </span>
          </p>
          <template v-if="view.robot.state === 'Fighting'">
            <div class="around-bar-row">
              <span>Condition</span>
              <span class="around-bar" role="progressbar"
                :aria-label="`${view.robot.name} Condition`"
                :aria-valuenow="view.robot.conditionPercent"
                aria-valuemin="0" aria-valuemax="100">
                <i :style="{ width: `${view.robot.conditionPercent}%` }" />
              </span>
              <small>{{ view.robot.conditionWord }}</small>
            </div>
            <p v-if="view.robot.attackName" :key="attackFlashCue"
              class="around-note robot-attack-name"
              :class="{ 'is-attack-flash': attackFlashCue }">
              Latest attack: {{ view.robot.attackName }}
            </p>
            <p class="around-note">
              {{ view.robot.participants.length
                ? `Fighting it: ${listNames(view.robot.participants)}`
                : 'Nobody is fighting it right now' }}
            </p>
          </template>
        </template>
        <p v-else class="around-note">No robot in sight.</p>
      </section>

      <section class="around-section around-wide" aria-label="Raid deadline"
        data-ui-surface="around-deadline" :data-stage="view.deadline?.stage ?? 0">
        <h4>Raid deadline</h4>
        <template v-if="view.deadline">
          <div class="around-bar-row">
            <strong>{{ view.deadline.label }}</strong>
            <span class="around-bar around-deadline-bar" role="progressbar"
              :aria-label="`Raid deadline: ${view.deadline.label}`"
              :aria-valuenow="view.deadline.barPercent"
              :aria-valuetext="view.deadline.label"
              aria-valuemin="0" aria-valuemax="100">
              <i :style="{ width: `${view.deadline.barPercent}%` }" />
            </span>
          </div>
          <p class="around-note">{{ view.deadline.caption }}</p>
        </template>
        <p v-else class="around-note">No deadline has been posted.</p>
      </section>

      <section class="around-section around-wide" aria-label="Hazard warnings"
        data-ui-surface="around-hazards">
        <h4>Hazard warnings</h4>
        <ul v-if="view.hazards.length" class="around-list around-hazards">
          <li v-for="hazard in view.hazards" :key="hazard">
            <strong>{{ hazard }}</strong>
          </li>
        </ul>
        <p v-else class="around-note">No hazard warnings.</p>
      </section>
    </div>
  </article>
</template>
