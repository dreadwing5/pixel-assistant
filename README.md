# Pixel Assistant

A cat on your GNOME desktop that you talk to. It answers aloud, and gives real work to Claude Code, Codex or a local model.

![The cat asking before it runs a command](docs/question.png)

## What it does

- **Talk both ways.** Click the cat or press `Super+C`, and speak. What you say and what it answers is also written next to it.
- **Gets things done.** The work goes to [Claude Code](https://code.claude.com/docs), [Codex](https://developers.openai.com/codex) or any model with an OpenAI-compatible address, such as [Ollama](https://ollama.com). You choose.
- **Asks first.** Anything risky shows what would happen, and needs a click. A spoken yes never counts.
- **Several jobs at once.** Say "new session" and go on with something else.
- **Here or elsewhere.** It can work on another computer of yours over SSH.
- **Private voice.** Listening and speaking happen on your PC. Four voices, one of them French. No account and no API key.

## Install

You need GNOME 46 with PipeWire (Ubuntu 24.04), the .NET 10 SDK and [pnpm](https://pnpm.io).

```
git clone https://github.com/dreadwing5/pixel-assistant
cd pixel-assistant
./install.sh
```

Log out and in, then run `gnome-extensions enable pixel-assistant@dreadwing5`.

The first time you turn on listening it downloads the voices (460 MB).

## Use it

Click the cat to talk, and click it again to stop. Click it while it speaks to make it quiet. Drag it anywhere. Everything else is in the menu of the cat in the top bar. [The guide](docs/guide.md) explains each setting.

The microphone is on only while there is a microphone in the top bar beside the cat.

## Good to know

- The voices on your PC understand and speak English only. For other languages choose Codex's voice, which sends the sound to OpenAI.
- A local model can talk, but it cannot use your files.

## Made with AI

This was my idea, and Claude Opus 5.6 wrote the code. It was tested, and if anything is wrong I take full responsibility: [open an issue](https://github.com/dreadwing5/pixel-assistant/issues) and tell me.

Want to help? See [CONTRIBUTING.md](CONTRIBUTING.md). [How it works](docs/development.md) is there too.

[MIT](LICENSE). The voice is [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M), listening is done by [Parakeet](https://huggingface.co/nvidia/parakeet-tdt_ctc-110m) and [Silero VAD](https://github.com/snakers4/silero-vad), and all of them run in [sherpa-onnx](https://github.com/k2-fsa/sherpa-onnx). [Their licences](docs/licences.md).
