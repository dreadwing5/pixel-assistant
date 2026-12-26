# Decisions

What was chosen, why, what it costs, and when to look at it again. Newest first.

## 2026-12-26: Hindi and English in one conversation

**Decision.** The voice and Claude are both told to answer in the language or mix of the latest sentence. There is no language setting.

**Why.** The owner wants "to talk in Hindi and English seamlessly" and a natural voice.

**Trade-off.** Tested with synthetic Hindi, mixed and English speech, not yet with the owner's own voice. The cat sometimes uses masculine Hindi forms for itself although it is told not to. The speaker cannot be chosen: Codex accepts `realtime.voice`, but the recordings have the same pitch with every name.

**Revisit when** offline Whisper is added as the backup. The English-only models cannot do Hindi, and published tests put ordinary Whisper well behind models trained on Hindi-English speech.

## 2026-12-26: Claude does the work, and Codex's own turn is stopped

**Decision.** When the voice passes on a job, Codex also begins working on it. The app stops that turn at once and gives the job to Claude.

**Why.** The owner wants Claude as the default worker. Codex has no setting to pass on a job without starting it.

**Trade-off.** Each job may use a little of the Codex allowance. The Codex session is read-only in an empty folder, so a turn that is stopped late cannot change anything.

**Revisit when** Codex becomes a worker the owner can choose, or it can leave jobs to the app.

## 2026-12-26: Codex live voice for listening and speaking

**Decision.** Speech goes both ways through `codex app-server`, with the protocol's version 3 over WebRTC.

**Why.** The owner wants no API keys: "I don't want to use API or stuff." On a ChatGPT login, the WebSocket route is refused and versions 1 and 2 fail, but this one works. No supported way was found to use Claude's own speech from another app.

**Trade-off.** This part of Codex is marked experimental, so an update can break it. Audio goes to OpenAI and counts towards the ChatGPT plan. The planned backup is offline Whisper, as in Live Captions.

**Revisit when** a Codex update breaks it, or it uses too much of the plan.

## 2026-12-26: A hidden browser page holds the microphone

**Decision.** The microphone and speakers run in an invisible WebView2 page.

**Why.** It has WebRTC, and it removes the cat's own voice from the microphone, so it can be used without headphones.

**Trade-off.** It needs the Edge WebView2 runtime, which Windows 11 includes, and more memory than a library would.

**Revisit when** memory use or start time becomes a problem.
