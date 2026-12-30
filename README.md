# Pixel Assistant

A desktop assistant for Windows that you talk to. It answers small things itself and passes real work to Claude Code.

It uses the logins that Codex and Claude Code already have on this PC. There are no API keys.

This is the first step: the conversation. The cat, its animations and the question panel come next.

## Use it

1. Install and sign in to [Codex](https://developers.openai.com/codex) (with ChatGPT) and [Claude Code](https://code.claude.com/docs).
2. Run `dotnet run --project src/PixelAssistant`.
3. Click the window to start talking and click it again to stop. Drag it to move it. Right-click to quit.

Speak Hindi, English or a mix. The cat answers the same way.

The microphone is on only between those two clicks. Audio goes to OpenAI while it is on.

Claude can read and answer, but anything that would ask for permission is refused until the question panel exists.

## Options

| Option | What it does |
|---|---|
| `--folder path` | Where Claude works. The default is your user folder |
| `--log file` | Write down what was said and done, with times |
| `--test-speech speech.wav` | Start at once with a recording instead of the microphone |
| `--data folder` | Keep the browser data somewhere other than `%LOCALAPPDATA%\PixelAssistant` |

## How it works

```
mic -> hidden browser page -> Codex live voice -> speakers
                                   |  a job
                                   v
                              Conversation -> Claude Code -> the answer is read aloud
```

| Path in `src/PixelAssistant` | What is there |
|---|---|
| `Conversation.cs` | Connects the voice to the worker and knows the cat's mood |
| `Voice/` | Codex live voice, and the hidden page that holds the microphone and speakers |
| `Workers/` | The assistants that do the jobs. Only Claude so far |
| `UI/` | The window, colours and font |

`dotnet test` runs the tests.

## Made with AI

This was my idea, and Claude Opus 5.6 wrote the code. If anything is wrong I take full responsibility: [open an issue](https://github.com/dreadwing5/pixel-assistant/issues) and tell me.
