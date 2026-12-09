<script setup lang="ts">
import { computed } from 'vue'
import { diaryPresentation, type DiaryTextEvent } from '../journal'

const props = defineProps<{ event: DiaryTextEvent }>()
const presentation = computed(() => diaryPresentation(props.event))
</script>

<template>
  <div class="diary-entry-text">
    <p class="comms-text">{{ presentation.main }}</p>
  </div>
</template>
