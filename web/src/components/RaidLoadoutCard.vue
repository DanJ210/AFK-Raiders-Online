<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { shouldAnimateCommittedChange } from '../motion'
import { conditionWord, formatPercent, type LoadoutView } from '../ux3'

const props = defineProps<{
  loadout: LoadoutView
  motionRevision: number
  motionEnabled: boolean
}>()
const emit = defineEmits<{ openGear: [] }>()

const storageKey = 'afk-raiders:loadout-collapsed'
function initialCollapsed() {
  const saved = localStorage.getItem(storageKey)
  if (saved === 'true') return true
  if (saved === 'false') return false
  return window.innerHeight <= 700
}

const collapsed = ref(initialCollapsed())
const helpOpen = ref(false)
const deltas = ref<string[]>([])
let clearDelta: ReturnType<typeof setTimeout> | undefined
let previousShieldCharge = props.loadout.chargePermille ?? 0
let previousShieldCondition = props.loadout.shieldConditionPermille ?? 0
let previousWeaponCondition = props.loadout.weaponConditionPermille
const shieldHitCue = ref(0)
const weaponWearCue = ref(0)

watch(() => props.motionEnabled, enabled => {
  if (enabled) return
  shieldHitCue.value = 0
  weaponWearCue.value = 0
})

const shieldCharge = computed(() => formatPercent(props.loadout.chargePermille))
const shieldCondition = computed(() => formatPercent(props.loadout.shieldConditionPermille))
const weaponCondition = computed(() => formatPercent(props.loadout.weaponConditionPermille))
const supplies = computed(() => props.loadout.supplies
  .map(item => `${item.name} ${item.count}`)
  .join(' · '))
const supplyCount = computed(() => props.loadout.supplies
  .reduce((total, item) => total + item.count, 0))
const lowCharge = computed(() => props.loadout.chargePermille !== null
  && props.loadout.chargePermille !== undefined
  && props.loadout.chargePermille < 250)
const shieldDown = computed(() => props.loadout.shieldName
  && (props.loadout.chargePermille === 0 || props.loadout.shieldConditionPermille === 0))
const lowShieldCondition = computed(() => props.loadout.shieldConditionPermille !== null
  && props.loadout.shieldConditionPermille !== undefined
  && props.loadout.shieldConditionPermille < 210)
const lowWeaponCondition = computed(() => props.loadout.weaponConditionPermille < 210)

function toggleCollapsed() {
  collapsed.value = !collapsed.value
  shieldHitCue.value = 0
  weaponWearCue.value = 0
  deltas.value = []
  if (clearDelta) clearTimeout(clearDelta)
  localStorage.setItem(storageKey, String(collapsed.value))
}

function signedDelta(label: string, before: number, after: number) {
  const amount = Math.round(Math.abs(after - before) / 10)
  if (!amount) return null
  return after < before ? `−${amount} ${label}` : `+${amount} ${label}`
}

watch(() => [
  props.loadout.chargePermille ?? 0,
  props.loadout.shieldConditionPermille ?? 0,
  props.loadout.weaponConditionPermille,
], values => {
  const [shieldChargeNow, shieldConditionNow, weaponConditionNow] = values
  const next = [
    signedDelta('charge', previousShieldCharge, shieldChargeNow),
    signedDelta('shield condition', previousShieldCondition, shieldConditionNow),
    signedDelta('weapon condition', previousWeaponCondition, weaponConditionNow),
  ].filter((value): value is string => value !== null)
  previousShieldCharge = shieldChargeNow
  previousShieldCondition = shieldConditionNow
  previousWeaponCondition = weaponConditionNow
  if (next.length === 0) return
  deltas.value = next
  if (clearDelta) clearTimeout(clearDelta)
  clearDelta = setTimeout(() => { deltas.value = [] }, 3000)
}, { flush: 'post' })

watch(
  () => [
    props.loadout.chargePermille ?? 0,
    props.loadout.shieldConditionPermille ?? 0,
    props.motionRevision,
  ] as const,
  ([nextCharge, nextCondition, nextRevision],
    [previousCharge, previousCondition, previousRevision]) => {
    const changed = shouldAnimateCommittedChange(
      props.motionEnabled,
      previousRevision,
      nextRevision,
      `${previousCharge}:${previousCondition}`,
      `${nextCharge}:${nextCondition}`,
    )
    if (
      !collapsed.value
      && changed
      && (nextCharge < previousCharge || nextCondition < previousCondition)
    ) {
      shieldHitCue.value++
    }
  },
)

watch(
  () => [props.loadout.weaponConditionPermille, props.motionRevision] as const,
  ([nextCondition, nextRevision], [previousCondition, previousRevision]) => {
    if (
      !collapsed.value
      && shouldAnimateCommittedChange(
        props.motionEnabled,
        previousRevision,
        nextRevision,
        String(previousCondition),
        String(nextCondition),
      )
      && nextCondition < previousCondition
    ) weaponWearCue.value++
  },
)

onBeforeUnmount(() => {
  if (clearDelta) clearTimeout(clearDelta)
})
</script>

<template>
  <section class="raid-loadout-card" data-testid="raid-loadout"
    :data-motion-enabled="motionEnabled"
    data-ui-surface="raid-loadout" aria-label="In-raid loadout">
    <div class="loadout-heading">
      <div>
        <span class="eyebrow">In the field</span>
        <strong>Equipped loadout</strong>
      </div>
      <div class="loadout-heading-actions">
        <button type="button" class="help-button" aria-label="About charge and condition"
          :aria-expanded="helpOpen" @click="helpOpen = !helpOpen">?</button>
        <button type="button" class="text-button" :aria-expanded="!collapsed"
          @click="toggleCollapsed">{{ collapsed ? 'Expand' : 'Collapse' }}</button>
      </div>
    </div>

    <button type="button" class="loadout-summary" @click="emit('openGear')">
      <span>Shield {{ loadout.shieldName ? `${shieldCharge}%` : 'none' }}</span>
      <span>·</span>
      <span>Weapon {{ weaponCondition }}%</span>
      <span>·</span>
      <span>Supplies {{ supplyCount }}</span>
    </button>

    <button v-if="!collapsed" type="button" class="loadout-details" @click="emit('openGear')">
      <div class="loadout-row">
        <div class="loadout-copy">
          <strong v-if="loadout.shieldName">Shield · {{ loadout.shieldName }}</strong>
          <strong v-else>No shield — every hit counts.</strong>
          <template v-if="loadout.shieldName">
            <span>Charge {{ shieldCharge }}%</span>
            <span :key="`charge-${shieldHitCue}`" class="condition-bar shield-motion-bar"
              :class="{ 'is-shield-hit': shieldHitCue }">
              <i :style="{ width: `${shieldCharge}%` }" />
              <b v-if="shieldHitCue" class="shield-crack" />
            </span>
            <span>{{ conditionWord(loadout.shieldConditionPermille ?? 0) }} · {{ shieldCondition }}%</span>
            <span :key="`shield-condition-${shieldHitCue}`"
              class="condition-bar condition shield-motion-bar"
              :class="{ 'is-shield-hit': shieldHitCue }">
              <i :style="{ width: `${shieldCondition}%` }" />
              <b v-if="shieldHitCue" class="shield-crack" />
            </span>
            <span v-if="shieldDown" class="loadout-warning">! Shield down</span>
            <span v-else-if="lowCharge" class="loadout-warning">! Low charge</span>
            <span v-else-if="lowShieldCondition" class="loadout-warning">
              ! One bad afternoon away
            </span>
          </template>
        </div>
      </div>
      <div class="loadout-row">
        <div class="loadout-copy">
          <strong>Weapon · {{ loadout.weaponName }}</strong>
          <span>{{ conditionWord(loadout.weaponConditionPermille) }} · {{ weaponCondition }}%</span>
          <span :key="weaponWearCue" class="condition-bar weapon-motion-bar"
            :class="{ 'is-weapon-wear': weaponWearCue }">
            <i :style="{ width: `${weaponCondition}%` }" />
            <b v-if="weaponWearCue" class="weapon-wear-tick"
              :style="{ left: `${weaponCondition}%` }" />
          </span>
          <span v-if="loadout.weaponConditionPermille === 0" class="loadout-warning">
            Broken, still owned
          </span>
          <span v-else-if="lowWeaponCondition" class="loadout-warning">
            ! One bad afternoon away
          </span>
        </div>
      </div>
      <div class="loadout-row">
        <div class="loadout-copy">
          <strong>Supplies</strong>
          <span>{{ supplies || 'No supplies' }}</span>
        </div>
      </div>
    </button>

    <div v-if="deltas.length" class="loadout-deltas" aria-live="polite">
      <span v-for="delta in deltas" :key="delta">{{ delta }}</span>
    </div>
    <p v-if="helpOpen" class="inline-help">
      Charge is the shield's current power in this raid. Condition is gear wear.
      Weapon wear happens once per raid, and supplies are used automatically.
    </p>
  </section>
</template>
