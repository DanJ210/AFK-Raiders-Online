import assert from 'node:assert/strict'
import test from 'node:test'
import { readFileSync } from 'node:fs'
import { actionReceiptOutcome, diaryFilters, diaryPresentation, enrichmentExplanation, enrichmentHeaderLabel, isJournalDetails, journalCategories, journalFilterBucket, knownJournalKinds, latestActionReceiptEntry, matchesJournalFilter, mergeJournal, narrationLabel, newestJournalEntries, serverTickProgressPercent, visibleJournalEntries } from '../src/journal.ts'

test('narration badges distinguish authored content from accepted AI without treating unrequested entries as failures', () => {
  assert.equal(narrationLabel(), 'Authored')
  assert.equal(narrationLabel('CanonFallback'), 'Authored')
  assert.equal(narrationLabel('ArchivalLog'), 'Authored')
  assert.equal(narrationLabel('Generated'), 'AI-enhanced')
  assert.equal(narrationLabel('FutureSource'), 'FutureSource')
  assert.match(enrichmentExplanation(), /not requested.*not a generation failure/)
  assert.match(enrichmentExplanation('Pending'), /queued or running/)
  assert.match(enrichmentExplanation('Ready'), /accepted AI aside/)
  assert.match(enrichmentExplanation('Fallback'), /rejection, timeout or queue saturation/)
  assert.match(enrichmentExplanation('Expired'), /became stale/)
  assert.match(enrichmentExplanation('FutureStatus'), /Unrecognized.*FutureStatus/)
  assert.match(enrichmentExplanation('NotRequested', 'LiveBudgetBusy'), /avoid an inference backlog/)
  assert.match(enrichmentExplanation('NotRequested', 'ModelUnavailable'), /Live AI enrichment is unavailable.*restart the backend/)
})

test('enrichment status is hidden outside Development and never calls unavailability offline', () => {
  const unavailable = {
    generator: 'Phi-3.5 Mini',
    available: false,
    mode: 'Offline (Template Fallback)',
  }
  assert.equal(enrichmentHeaderLabel('PRODUCTION', unavailable), null)
  assert.equal(enrichmentHeaderLabel('LIVETESTING', unavailable), null)
  assert.equal(
    enrichmentHeaderLabel('Development', unavailable),
    'AI enrichment: Phi-3.5 Mini / unavailable (Template Fallback)',
  )
  assert.doesNotMatch(enrichmentHeaderLabel('Development', unavailable), /\boffline\b/i)
  assert.equal(
    enrichmentHeaderLabel('DEVELOPMENT', {
      generator: 'Phi-3.5 Mini',
      available: true,
      mode: 'Local model',
    }),
    'AI enrichment: Phi-3.5 Mini / Local model',
  )
})

test('diary badges coexist with exclusive raid filter buckets', () => {
  const cases = [
    [{ channel: 'Diary', kind: 'AreaActivityStarted' }, ['Diary'], 'raids'],
    [{ channel: 'Hub', kind: 'ReturnedHome' }, ['Diary', 'Hub'], 'raids'],
    [{ channel: 'Diary', kind: 'CrossedPaths' }, ['Diary', 'Encounter'], 'fights'],
    [{ channel: 'Diary', kind: 'EncounterResolved' }, ['Diary', 'Encounter'], 'loot'],
    [{ channel: 'Diary', kind: 'RobotRound' }, ['Diary', 'Encounter', 'Combat'], 'fights'],
    [{ channel: 'Combat', kind: 'Damage' }, ['Diary', 'Combat', 'Encounter'], 'raids'],
    [{ channel: 'Support', kind: 'HandlerSupportAction' }, ['Diary', 'Support'], 'handler'],
    [{ channel: 'FutureChannel', kind: 'FutureEvent' }, ['Diary', 'FutureChannel'], 'raids'],
    [{ channel: 'Diary', kind: 'Search' }, ['Diary'], 'raids'],
    [{ channel: 'Diary', kind: 'ItemAllocated' }, ['Diary'], 'loot'],
    [{ channel: 'Hub', kind: 'HubActivity' }, ['Diary', 'Hub'], 'hub'],
  ]
  for (const [event, categories, bucket] of cases) {
    assert.deepEqual(journalCategories(event), categories)
    assert.equal(journalFilterBucket(event), bucket)
    assert.equal(matchesJournalFilter(event, 'all'), true)
    assert.equal(matchesJournalFilter(event, bucket), true)
    for (const other of diaryFilters.filter(filter => filter !== 'all' && filter !== bucket))
      assert.equal(matchesJournalFilter(event, other), false)
  }
})

test('every known and future journal kind maps to exactly one exclusive bucket', () => {
  const buckets = ['raids', 'fights', 'loot', 'hub', 'handler']
  for (const kind of [...knownJournalKinds, 'FutureJournalKind']) {
    const channel = kind.includes('Hub') || kind.startsWith('Preparation')
      ? 'Hub'
      : kind.startsWith('Handler') || kind === 'ItemAppraisal'
        ? 'Handler'
        : 'Diary'
    const event = { channel, kind }
    assert.equal(
      buckets.filter(bucket => journalFilterBucket(event) === bucket).length,
      1,
      `${kind} must map to exactly one bucket`,
    )
  }
  assert.equal(
    journalFilterBucket({ channel: 'Diary', kind: 'Unknown', filterBucket: 'loot' }),
    'loot',
  )
  assert.equal(
    journalFilterBucket({
      channel: 'Diary',
      kind: 'ItemAllocated',
      threadId: 'robot:service-depot',
    }),
    'loot',
  )
})

test('legacy client fallback matches every exported server journal bucket', () => {
  const fixturePath = new URL(
    '../../tests/AFKRaiders.Server.Tests/Fixtures/diary-filter-pairs.fixture.json',
    import.meta.url,
  )
  const pairs = JSON.parse(readFileSync(fixturePath, 'utf8'))

  for (const pair of pairs) {
    assert.equal(
      journalFilterBucket(pair),
      pair.bucket,
      `${pair.channel}/${pair.kind}/${pair.threadId ?? ''} must match the server bucket`,
    )
  }
})

test('enrichment replaces an existing source without duplicate entries or losing older raids', () => {
  const existing = [
    { sourceEventId: 'raid:old:1', sequence: 1, text: 'old facts' },
    { sourceEventId: 'raid:current:1', sequence: 2, text: 'original facts', enrichmentStatus: 'Pending' },
  ]
  const incoming = [
    { sourceEventId: 'raid:current:1', sequence: 2, text: 'original facts', flavor: 'I feel quietly hopeful about my dignity.', narrativeSource: 'Generated', enrichmentStatus: 'Ready', enrichmentReason: null },
    { sourceEventId: 'raid:current:2', sequence: 3, text: 'next facts' },
  ]
  const merged = mergeJournal(existing, incoming)
  assert.equal(merged.length, 3)
  assert.equal(merged[0].text, 'old facts')
  assert.equal(merged[1].text, 'original facts')
  assert.equal(merged[1].flavor, incoming[0].flavor)
  assert.equal(merged[1].enrichmentStatus, 'Ready')
  assert.equal(merged[1].enrichmentReason, null)
  assert.deepEqual(mergeJournal(merged, incoming), merged)
})

test('the Handler Channel displays newest journal entries first without mutating chronological storage', () => {
  const entries = [
    { sequence: 1, sourceEventId: 'one', channel: 'Diary', kind: 'Travel' },
    { sequence: 2, sourceEventId: 'two', channel: 'Hub', kind: 'HubActivity' },
    { sequence: 3, sourceEventId: 'three', channel: 'Diary', kind: 'RobotRound' },
  ]

  assert.deepEqual(newestJournalEntries(entries, 'all').map(entry => entry.sequence), [3, 2, 1])
  assert.deepEqual(newestJournalEntries(entries, 'hub').map(entry => entry.sequence), [2])
  assert.deepEqual(newestJournalEntries(entries, 'fights').map(entry => entry.sequence), [3])
  assert.deepEqual(entries.map(entry => entry.sequence), [1, 2, 3])
})

test('private Details stay in technical diagnostics and cannot enter Diary or unread state', () => {
  const detail = {
    sequence: 2,
    sourceEventId: 'hub:preparation:4:completed-as-is',
    channel: 'Details',
    kind: 'PreparationVisitRecoveredAsIs',
  }
  const entries = [
    { sequence: 1, sourceEventId: 'diary:1', channel: 'Hub', kind: 'ReturnedHome' },
    detail,
  ]

  assert.equal(isJournalDetails(detail), true)
  assert.equal(isJournalDetails({
    ...detail,
    channel: 'Hub',
  }), true)
  assert.deepEqual(visibleJournalEntries(entries), [entries[0]])
  assert.deepEqual(newestJournalEntries(entries, 'all'), [entries[0]])
  assert.equal(matchesJournalFilter(detail, 'all'), false)
})

test('asynchronous diary catch-up carries explicit motion eligibility', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const comms = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  assert.match(app, /motionJournalEligible/)
  assert.match(app, /page\.snapshotReset/)
  assert.match(app, /motionReconciliationRequired/)
  assert.match(comms, /motionJournalEligible: boolean/)
  assert.match(comms, /props\.motionJournalEligible/)
})

test('the unified diary tracks scroll position and unread jumps from the newest-first top edge', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const component = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(component, /const nearTop = element\.scrollTop < 40/)
  assert.match(component, /element\.scrollTop = 0/)
  assert.match(component, /@click="scrollToTop"/)
  assert.match(component, /New entry — jump to latest/)
})

test('the Diary surface exposes coordinated ambient and authoritative event views', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const comms = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  const events = readFileSync(
    new URL('../src/components/ActivitiesEventsPanel.vue', import.meta.url),
    'utf8',
  )

  assert.match(app, /:activity-entries="handlerProjection\?\.activityEvents/)
  assert.match(app, /:shared-state="handlerProjection\?\.raid/)
  assert.doesNotMatch(app, /value\.raid\?\.events/)
  assert.match(comms, /@click="activeView = 'diary'">Diary/)
  assert.match(comms, /@click="activeView = 'events'">Activities &amp; Events/)
  assert.match(comms, /<ActivitiesEventsPanel/)
  assert.match(events, /Shared event/)
  assert.match(events, /sharedRecipients/)
  assert.match(events, /Date\.parse\(right\.at\) - Date\.parse\(left\.at\)/)
  assert.match(events, /:key="event\.sourceEventId"/)
  assert.doesNotMatch(events, /itemInstanceId/)
  assert.doesNotMatch(events, /playerId/)
  assert.doesNotMatch(events, /{{[^}]*(?:sourceEventId|opportunityId)/)
})

test('failure reason updates survive source-id merging without changing facts', () => {
  const before = { sourceEventId: 'event:1', sequence: 1, text: 'facts', enrichmentStatus: 'Pending' }
  const after = { ...before, enrichmentStatus: 'Fallback', enrichmentReason: 'InferenceDeadlineExceeded' }
  assert.deepEqual(mergeJournal([before], [after]), [after])
})

test('player-safe journal receipts correlate without raw source-id suffixes', () => {
  const entries = [
    { sourceEventId: 'private:one', at: '2026-12-12T00:00:00Z', correlationId: 'save-command', actionType: 'Save', receiptOutcome: 'pending' },
    { sourceEventId: 'private:two', at: '2026-12-12T00:00:01Z', correlationId: 'spend-command', actionType: 'Spend', receiptOutcome: 'applied' },
    { sourceEventId: 'private:three', at: '2026-12-12T00:00:02Z', correlationId: 'expired-command', actionType: 'Spend', receiptOutcome: 'expired' },
    { sourceEventId: 'private:four', at: '2026-12-12T00:00:03Z', correlationId: 'rejected-command', actionType: 'Save', receiptOutcome: 'rejected' },
    { sourceEventId: 'private:five', at: '2026-12-12T00:00:04Z', correlationId: 'insufficient-command', actionType: 'Spend', receiptOutcome: 'insufficient_signal' },
    { sourceEventId: 'private:six', at: '2026-12-12T00:00:05Z', correlationId: 'board-command', actionType: 'DepartExtraction', receiptOutcome: 'applied' },
  ]

  for (const [commandId, actionType, expected] of [
    ['save-command', 'Save', 'pending'],
    ['spend-command', 'Spend', 'applied'],
    ['expired-command', 'Spend', 'expired'],
    ['rejected-command', 'Save', 'rejected'],
    ['insufficient-command', 'Spend', 'rejected'],
    ['board-command', 'Board', 'applied'],
  ]) {
    const latest = latestActionReceiptEntry(
      entries,
      commandId,
      actionType,
      false,
    )
    assert.ok(latest)
    assert.equal(actionReceiptOutcome(latest), expected)
  }
  assert.equal(
    latestActionReceiptEntry(entries, 'spend-command', 'Save', false),
    undefined,
  )
  assert.equal(
    actionReceiptOutcome({
      sourceEventId: 'legacy:command:applied',
      at: '2026-12-12T00:00:05Z',
    }),
    'applied',
  )
  assert.equal(
    actionReceiptOutcome({
      sourceEventId: 'hub:support:legacy-support',
      at: '2026-12-12T00:00:06Z',
    }),
    'applied',
  )
  assert.equal(
    actionReceiptOutcome({
      sourceEventId: 'hub:ready-up:legacy-ready',
      at: '2026-12-12T00:00:07Z',
    }),
    'applied',
  )
  assert.equal(
    latestActionReceiptEntry(
      [{
        sourceEventId: 'hub:support:wrong-action',
        at: '2026-12-12T00:00:08Z',
        correlationId: 'wrong-action',
        actionType: 'Calm',
        receiptOutcome: 'applied',
      }],
      'wrong-action',
      'Pressure',
      true,
    ),
    undefined,
  )
  assert.equal(
    latestActionReceiptEntry(
      [{
        sourceEventId: 'hub:support:legacy-support',
        at: '2026-12-12T00:00:09Z',
      }],
      'legacy-support',
      'Calm',
      true,
    )?.sourceEventId,
    'hub:support:legacy-support',
  )
})

test('warning and impact presentation stay factual and preserve the structured aside', () => {
  const warningText =
    'Apology Weather forecasts trouble.\nRaider: I prefer hypothetical forecasts.'
  const impactText =
    'Apology Weather reaches actual occupants.\nRaider: The forecast followed through.'
  assert.equal(
    diaryPresentation({
      kind: 'HazardWarning',
      text: warningText,
      location: 'Market',
    }).main,
    'I am warned about trouble at Market.\nI prefer hypothetical forecasts.',
  )
  assert.equal(
    diaryPresentation({
      kind: 'ConditionImpact',
      text: impactText,
      location: 'Market',
    }).main,
    'The local condition reaches me at Market.\nThe forecast followed through.',
  )
})

test('private journal cursors remain paired with each tab consumer instead of local storage', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  assert.match(app, /const consumerKey = `\$\{accountId\.value\}:\$\{access\.sessionKey\}`/)
  assert.match(app, /journalConsumerKey = consumerKey/)
  assert.doesNotMatch(app, /loadJournalCursor|saveJournalCursor|journal-cursor:/)
})

test('SignalR carries only a snapshot invalidation and reconnect uses durable journal reads', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  assert.match(app, /live\.on\('SnapshotChanged'/)
  assert.doesNotMatch(app, /live\.on\('RaidChanged'/)
  assert.match(app, /\/api\/dev\/handler\/comms/)
  assert.match(app, /page\.snapshotReset/)
  assert.match(app, /page\.snapshot\?\.fullJournal \?\? page\.entries/)
  assert.match(app, /cursor = page\.nextSequence/)
})

test('personality deltas leave the sentence but every committed number stays in the detail record', () => {
  const text = 'Staying deeper: Greed 9 -> 10; Mood -1 -> 2; resilience 3.\nRaider: My concerns remain provisional.'
  const event = { kind: 'PersonalityChanged', text }
  assert.deepEqual(diaryPresentation(event), {
    main: 'Staying deeper.\nMy concerns remain provisional.', record: text, changed: true,
  })
  assert.equal(event.text, text)
  assert.equal(diaryPresentation({ kind: 'PersonalityChanged', text: 'Future format: 123' }).main, 'Future format: 123')
})

test('area diary hides only exact recurring boilerplate and retains actual co-presence in details', () => {
  const text = 'Raider One checking straps at Market. Raider Two is also actually present here. No loot, damage or new actor created.\nRaider: My socks object.'
  const result = diaryPresentation({ kind: 'AreaDiary', text })
  assert.equal(result.main, 'Raider One checking straps at Market.\nMy socks object.')
  assert.equal(result.record, text)
  const otherKind = { kind: 'Unknown', text }
  assert.equal(
    diaryPresentation(otherKind).main,
    'Raider One checking straps at Market. Raider Two is also actually present here. No loot, damage or new actor created.\nMy socks object.',
  )
  assert.equal(diaryPresentation({ kind: 'AreaDiary', text: 'Lost 4 HP. No loot recovered.' }).main, 'Lost 4 HP. No loot recovered.')
})

test('exit decisions, travel and activity duration keep their numbers available without altering outcomes', () => {
  for (const [kind, text, main] of [
    ['ExtractionDecision', 'Greed Check: 12 % exit chance; staying for now. Greed 39.', 'I stay for now.'],
    ['ExtractionDecision', 'Deadline urgency: 100% exit chance; heading for extraction. Greed 99.', 'I head for extraction.'],
    ['Travel', 'One leaves Market for Salvage Yard. ETA 12s. Navigation by questionable instinct.', 'One leaves Market for Salvage Yard. Navigation by questionable instinct.'],
    ['AreaActivityStarted', 'One begins surveying at Market (65s). Reconnaissance only; no new loot opportunity.', 'One begins surveying at Market. Reconnaissance only; no new loot opportunity.'],
  ]) {
    assert.deepEqual(diaryPresentation({ kind, text }), { main, record: text, changed: true })
  }
  for (const kind of ['HandlerAction']) {
    const text = 'Shield lost 4 charge, 3 HP got through.'
    assert.deepEqual(diaryPresentation({ kind, text }), { main: text, record: text, changed: false })
  }
  assert.equal(
    diaryPresentation({
      kind: 'RobotRound',
      text: 'Anxietick uses Nervous Lunge for 8 raw damage.',
      robotAttackName: 'Nervous Lunge',
    }).main,
    'I face Nervous Lunge.',
  )
  for (const [kind, main] of [
    ['ShieldAbsorbed', 'I let the shield take the complaint.'],
    ['UnmitigatedDamage', 'I take the hit.'],
    ['RobotRound', 'I trade another complaint with the A.R.C. unit.'],
  ]) {
    assert.equal(
      diaryPresentation({ kind, text: 'Shield lost 4 charge, 3 HP got through.' }).main,
      main,
    )
  }
})

test('the diary keeps technical records behind one default-off Details toggle', () => {
  const component = readFileSync(new URL('../src/components/DiaryEntryText.vue', import.meta.url), 'utf8')
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const comms = readFileSync(new URL('../src/components/HandlerCommsPanel.vue', import.meta.url), 'utf8')
  const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')
  assert.doesNotMatch(component, /<details/)
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(comms, /<DiaryEntryText :event="event"\s*\/>/)
  assert.match(comms, /Development diagnostics \{\{ detailsVisible \? 'on' : 'off' \}\}/)
  assert.match(comms, /v-if="development && detailsVisible" class="technical-log"/)
  assert.match(comms, /development && detailsVisible && event\.flavor/)
  assert.match(comms, /visibleJournalEntries\(props\.entries\)/)
  assert.match(comms, /props\.entries\.filter\(isJournalDetails\)/)
  assert.match(comms, /watch\(\s*\(\) => \[diaryEntries\.value/)
  assert.doesNotMatch(comms, /Accepted narrator output/)
  assert.match(css, /\.diary-entry-text\s*\{[^}]*min-width:\s*0[^}]*overflow-wrap:\s*anywhere/)
})

test('server ticks, not a client clock, drive paced activity progress', () => {
  const thread = { totalSeconds: 180, progressTicks: 1, totalTicks: 3 }
  assert.equal(serverTickProgressPercent(thread), 33)
  thread.progressTicks = 2
  assert.equal(serverTickProgressPercent(thread), 67)
  assert.equal(serverTickProgressPercent({ totalSeconds: 180 }), null)
})

test('server-authored Handler reactions render as normal diary sentences', () => {
  const text = 'The Handler sent calm. I inspect the nearest exit and call it restraint.'
  assert.equal(
    diaryPresentation({ kind: 'HandlerSupportAction', text }).main,
    text,
  )
})

test('the diary never renders authored category or speaker prefixes', () => {
  const text = 'Facts remain behind Details.\nRaider: I found the crate.'
  const result = diaryPresentation({ kind: 'ItemAllocated', text })
  assert.equal(result.main, 'Facts remain behind Details.\nI found the crate.')
  assert.doesNotMatch(result.main, /(?:^|\n)(?:Raider|Handler|Found|Danger|Extracted):/m)
})

test('aside-only QuietCap payloads strip their leading speaker prefix', () => {
  const text = 'Raider: I consider the queue a temporary audience.'
  assert.deepEqual(diaryPresentation({ kind: 'QuietCap', text }), {
    main: 'I consider the queue a temporary audience.',
    record: text,
    changed: true,
  })
})
