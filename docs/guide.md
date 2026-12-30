# Guide

Everything is in the menu of the cat in the top bar. A right click on the cat opens it too.

| In the menu | What it does |
|---|---|
| Listen | Turns the microphone on and off, like a click on the cat or `Super+C` |
| Or type what you want | For when you cannot talk. The answer is spoken only while it listens |
| Sessions | Each remembers its own conversation. The ticked one gets what you say. The cross ends it and stops its work |
| Work is done by | Claude Code, Codex or a local model, and which model. Leave the model empty for the usual one |
| Works on | This computer, or one from your `~/.ssh/config`. And the folder it works in |
| Voice | Four voices on your PC, or Codex's voice |
| Theme | Dusk is light, Lo-fi is dark |
| Cat on the screen | Without it, answers still show in the corner |

## Sessions

Say "new session", or "new session, count my photos", to begin something else while the first goes on. When a session you are not in is finished, the cat says which one it was.

A change of worker, model, computer or folder counts from the next session. If the present one was used already, a new one begins by itself.

## Questions

Before a command or a change to a file that your own Claude Code or Codex settings do not allow already, the cat shows what would happen. Nothing goes on until you click. Codex may only read until then.

## Another computer

The computer must be in `~/.ssh/config`, and you must be able to log in to it without typing a password. Claude Code or Codex must be installed and signed in there. The voice stays on this PC.

## A local model

With Ollama on this PC nothing has to be filled in. Otherwise write the address, such as `192.168.1.20:8080`.

## The voices

| | Listens and speaks | Languages | Needs |
|---|---|---|---|
| Siwis, Heart, Emma, Michael | On your PC. Nothing is sent anywhere | English. Siwis has a French voice | About 800 MB of memory while listening |
| Codex's voice | At OpenAI, on your ChatGPT login. Counts towards your plan | Many, also mixed | Codex, and Chrome or Chromium |

The words themselves go to whoever does the work: Anthropic for Claude Code, OpenAI for Codex, nobody for a local model.

The local voices do not listen while the cat talks, because they would hear it. Click the cat to interrupt.

## The key

```
gsettings --schemadir ~/.local/share/gnome-shell/extensions/pixel-assistant@dreadwing5/schemas set org.gnome.shell.extensions.pixel-assistant call "['<Super>j']"
```

## Remove it

`./install.sh --remove`. The voices stay in `~/.local/share/pixel-assistant` until you delete them.
