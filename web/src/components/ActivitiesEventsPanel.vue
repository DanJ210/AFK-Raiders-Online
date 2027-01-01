<script setup lang="ts">
import { computed } from 'vue'

type SharedRecipient = {
  displayName: string
  itemCount: number
}

type ActivityEvent = {
  sourceEventId: string
  sequence: number
  at: string
  kind: string
  text: string
  location?: string | null
  activity?: string | null
  healthDelta?: number | null
  robotDamageDealt?: number | null
  robotDamageTaken?: number | null
  robotRemainingHealth?: number | null
  robotAttackName?: string | null
  robotAttackRawDamage?: number | null
  itemName?: string | null
  itemValue?: number | null
  eventPresentation?: {
    eventClass: string
    scope: string
    diarySummaryAllowed: boolean
  } | null
  sharedRecipients?: SharedRecipient[] | null
}

type SharedState = {
  opportunities: Array<{
    opportunityId: string
    location: string
    title: string
    status: string
    remainingItems: number
    participantIds: string[]
    recipientResults?: SharedRecipient[] | null
  }>
  robot: {
    name: string
    status: string
    health: number
    maxHealth: number
    roundsResolved: number
    participantIds: string[]
  }
  robotEncounter: {
    resolution: string
    finalRound?: {
      round: number
      sharedDamageDealt: number
      remainingHealth: number
      retaliationRawDamage: number
      contributions: Array<{ displayName: string; damageDealt: number }>
      attackName?: string | null
      attackRawDamage?: number | null
    } | null
    cargoRecipients?: SharedRecipient[] | null
  } | null
}

const props = defineProps<{
  entries: ActivityEvent[]
  sharedState: SharedState | null
}>()

const recentEvents = computed(() =>
  [...props.entries]
    .sort((left, right) =>
      Date.parse(right.at) - Date.parse(left.at) ||
      right.sequence - left.sequence)
    .slice(0, 160),
)

function eventLabel(eventClass?: string | null) {
  switch (eventClass) {
    case 'Activity': return 'Activity'
    case 'SharedEvent': return 'Shared event'
    case 'Outcome': return 'Outcome'
    case 'Ambient': return 'Ambient'
    default: return 'Event'
  }
}

function localTime(at: string) {
  return new Intl.DateTimeFormat(undefined, {
    hour: 'numeric',
    minute: '2-digit',
  }).format(new Date(at))
}

function recipientText(recipients: SharedRecipient[]) {
  return recipients
    .map(recipient =>
      `${recipient.displayName} ${recipient.itemCount === 1 ? 'received 1 item' : `received ${recipient.itemCount} items`}`)
    .join(' · ')
}

</script>

<template>
  <section class="activities-events-panel" aria-labelledby="activities-events-heading"
    data-ui-surface="activities-events">
    <h3 id="activities-events-heading" class="event-panel-title">Current and recent</h3>

    <section v-if="sharedState" class="shared-world-state" aria-label="Shared world state">
      <article class="shared-event-card">
        <span class="eyebrow">Shared A.R.C. encounter</span>
        <strong>{{ sharedState.robot.name }}</strong>
        <p>
          {{ sharedState.robot.status }} ·
          {{ sharedState.robot.health }}/{{ sharedState.robot.maxHealth }} Condition ·
          {{ sharedState.robot.participantIds.length }} Raider{{ sharedState.robot.participantIds.length === 1 ? '' : 's' }}
        </p>
        <p v-if="sharedState.robotEncounter?.finalRound" class="event-detail">
          Final round {{ sharedState.robotEncounter.finalRound.round }}:
          {{ sharedState.robotEncounter.finalRound.sharedDamageDealt }} shared damage,
          {{ sharedState.robotEncounter.finalRound.remainingHealth }} Condition remained.
          <span v-if="sharedState.robotEncounter.finalRound.attackName">
            {{ sharedState.robotEncounter.finalRound.attackName }}
            was selected at {{ sharedState.robotEncounter.finalRound.attackRawDamage }} raw damage.
          </span>
          <span v-if="sharedState.robotEncounter.finalRound.retaliationRawDamage === 0">
            No final retaliation.
          </span>
        </p>
        <p v-if="sharedState.robotEncounter?.finalRound?.contributions.length" class="event-detail">
          Damage credit:
          <span
            v-for="contribution in sharedState.robotEncounter.finalRound.contributions"
            :key="contribution.displayName"
          >
            {{ contribution.displayName }} {{ contribution.damageDealt }}
          </span>
        </p>
        <p v-if="sharedState.robotEncounter?.cargoRecipients?.length" class="event-detail">
          {{ recipientText(sharedState.robotEncounter.cargoRecipients) }}.
        </p>
      </article>

      <article
        v-for="opportunity in sharedState.opportunities"
        :key="opportunity.opportunityId"
        class="shared-event-card"
      >
        <span class="eyebrow">{{ opportunity.location }}</span>
        <strong>{{ opportunity.title }}</strong>
        <p>
          {{ opportunity.status }} · {{ opportunity.remainingItems }} finite
          item{{ opportunity.remainingItems === 1 ? '' : 's' }} remaining
        </p>
        <p v-if="opportunity.recipientResults?.length" class="event-detail">
          {{ recipientText(opportunity.recipientResults) }}.
        </p>
        <p v-else-if="opportunity.participantIds.length" class="event-detail">
          {{ opportunity.participantIds.length }} actual Raider{{ opportunity.participantIds.length === 1 ? '' : 's' }}
          joined this opportunity.
        </p>
      </article>
    </section>

    <ol v-if="recentEvents.length" class="activity-event-list">
      <li
        v-for="event in recentEvents"
        :key="event.sourceEventId"
        class="activity-event"
        :class="`event-${(event.eventPresentation?.eventClass ?? 'Event').toLowerCase()}`"
      >
        <div class="activity-event-meta">
          <time :datetime="event.at">{{ localTime(event.at) }}</time>
          <span>{{ eventLabel(event.eventPresentation?.eventClass) }}</span>
          <span v-if="event.eventPresentation?.scope === 'Shared'">Shared</span>
          <span v-else-if="event.eventPresentation?.scope === 'Owner'">Private</span>
        </div>
        <p class="activity-event-text">{{ event.text }}</p>
        <p v-if="event.location || event.itemName || event.robotRemainingHealth != null"
          class="event-detail">
          <span v-if="event.location">{{ event.location }}</span>
          <span v-if="event.itemName">
            {{ event.itemName }}<template v-if="event.itemValue != null"> · {{ event.itemValue }} cr</template>
          </span>
          <span v-if="event.robotRemainingHealth != null">
            Shared robot Condition {{ event.robotRemainingHealth }}
          </span>
          <span v-if="event.robotAttackName">
            {{ event.robotAttackName }}
            <template v-if="event.robotAttackRawDamage != null">
              · {{ event.robotAttackRawDamage }} raw damage
              <template v-if="event.kind === 'RobotDefeated'">
                selected; no retaliation
              </template>
            </template>
          </span>
          <span v-if="event.healthDelta != null">
            Condition {{ event.healthDelta > 0 ? '+' : '' }}{{ event.healthDelta }}
          </span>
        </p>
        <p v-if="event.sharedRecipients?.length" class="event-detail">
          {{ recipientText(event.sharedRecipients) }}.
        </p>
      </li>
    </ol>
    <p v-else class="empty">No committed activity is available yet.</p>
  </section>
</template>
