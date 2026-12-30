# Decisions

What was chosen, why, what it costs, and when to look at it again. Newest first.

## 2026-12-30: The user's own pronunciations are in a text file

**Decision.** `pronunciation.txt` in the data folder says how names sound, in ordinary English words: `Siobhan = shiv on`.

**Why.** The rules for unknown words get many names wrong, and a user's own name does not belong in this repository.

**Trade-off.** It is not in the menu, and only sounds that English words have can be written.

**Revisit when** more than a few words are needed.

## 2026-12-30: No online voice

**Decision.** Codex's live voice is removed, with the hidden browser it needed. Only the voices on this PC are left. Codex can still do the work. This replaces the three decisions of 2026-12-26 about Codex's voice, its turn and the browser page, and the part of the Hindi one that is about the voice.

**Why.** The owner asked for it, and uses a voice on this PC.

**Trade-off.** The cat understands and speaks English only, and cannot be interrupted by speaking while it talks.

**Revisit when** a small model for Hindi mixed with English is good enough.

## 2026-12-30: A GNOME add-on for the cat, and the C# program as its engine

**Decision.** Windows support is gone. The cat, the writing, the questions and all settings are a GNOME add-on. The C# program has no window any more. The two exchange JSON lines.

**Why.** The owner moved to Linux and wants the cat on the screen with everything in the top bar. Only an add-on can keep something above all windows on Wayland, on every workspace, without taking the focus.

**Trade-off.** Two languages and two parts to install. GNOME loads a new add-on only after logging out and in, and each new version of GNOME can break it.

**Revisit when** GNOME lets ordinary apps place something above other windows.

## 2026-12-30: Kokoro and Parakeet on this PC are the usual voice

**Decision.** Listening and speaking run on the PC with sherpa-onnx. The usual voice is Siwis, Kokoro's French one.

**Why.** The owner asked for "a free French one". Measured on a Ryzen 7 7840U: a short sentence is ready in about 0.3 seconds and speech is made four times faster than it is spoken. A sentence is written down in less than 0.1 seconds. The smaller int8 model was three times slower than the full one, so the full one is used.

**Trade-off.** English only, a download of 460 MB and about 800 MB of memory while it listens. It does not listen while it talks, because it would hear itself. OpenAI's "Rounded" voice cannot be used, as there is no official way to it from another app.

**Revisit when** a small model for Hindi mixed with English is good enough.

## 2026-12-30: Words are pronounced here and not by the library

**Decision.** `Pronouncer.cs` turns text into Kokoro's sounds, and `Numbers.cs` writes figures out.

**Why.** The library skips every word that is not in its dictionary without saying so. The dictionary leaves out "created" and "opened", because Kokoro's own software makes them by rule, and it has no figures or file endings.

**Trade-off.** More code. Unknown names are sounded out by simple rules and can be wrong.

**Revisit when** sherpa-onnx has these rules itself.

## 2026-12-30: Only a click allows something

**Decision.** Claude Code is started so that it asks, whatever its usual mode is, and Codex may only read until something is allowed. The question shows all of the command or change. While one is open, spoken words do not reach that session.

**Why.** Anybody in the room, or a video, could say yes.

**Trade-off.** Hands are needed for some jobs. What the user's own Claude Code settings always allow is not asked.

**Revisit when** the voice of the owner can be told apart reliably.

## 2026-12-30: Work goes on when the microphone is turned off

**Decision.** Turning off the microphone no longer stops the jobs. Ending a session does.

**Why.** With several sessions, a long job must not depend on an open microphone.

**Trade-off.** One has to look in the menu to see what is still running.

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

**Decision.** With Codex's voice, the microphone and speakers run in an invisible browser page. Since 2026-12-30 that is a hidden Chrome or Chromium, controlled through a pipe and not a port, so that no other program can reach it.

**Why.** It has WebRTC, and it removes the cat's own voice from the microphone, so it can be used without headphones.

**Trade-off.** It needs Chrome or Chromium, and more memory than a library would.

**Revisit when** memory use or start time becomes a problem.
