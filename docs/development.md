# How it works

```
top bar, cat, writing, questions          engine                       workers
      addon/ (TypeScript)      <----->  src/ (C#)  ----> claude, codex or a local model
                              one JSON     |             on this PC or over SSH
                              message      v
                              per line   voice: on this PC, or Codex's
```

GNOME loads the add-on. It starts the engine when it is first needed, and the engine ends when the add-on closes its input, together with the microphone and the workers.

| Path | What is there |
|---|---|
| `addon/src/Assistant.ts` | Ties the cat, the writing, the menu and the engine together |
| `addon/src/CatMind.ts`, `catDrawing.ts` | What the cat does, and how it is drawn. They know nothing of the desktop |
| `src/PixelAssistant/Engine.cs` | The messages below |
| `src/PixelAssistant/Conversation.cs` | The voice, the sessions, the questions and the mood |
| `src/PixelAssistant/Voice/` | Listening, speaking, pronouncing, and Codex's voice in a hidden browser |
| `src/PixelAssistant/Workers/` | Claude Code, Codex and local models |
| `src/PixelAssistant/Command.cs` | Runs a program here or over SSH |

## Messages

Each is `{"type": ..., "value": ...}` on one line.

| To the engine | Value |
|---|---|
| `settings` | `voice`, `worker`, `model`, `url`, `host`, `folder` |
| `listen` | true or false |
| `ask` | what the user typed |
| `allow`, `refuse` | the number of the question |
| `hush` | none. Stops talking |
| `new`, `choose`, `end` | none, or the number of the session |

| From the engine | Value |
|---|---|
| `state` | `mood`, `isListening`, `current`, `sessions` |
| `said` | `text`, `byUser`, `isFinal` |
| `question` | `id`, `session`, `title`, `detail` |
| `settled` | `id` of a question that needs no answer any more |
| `preparing`, `problem` | `text` |

The engine can be tried without the add-on:

```
(echo '{"type":"ask","value":"Which files are here?"}'; sleep 20) | dotnet run --project src/PixelAssistant
```
