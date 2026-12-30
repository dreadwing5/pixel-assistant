# Contributing

Ideas, bugs and pull requests are welcome. For something big, [open an issue](https://github.com/dreadwing5/pixel-assistant/issues) first so we can talk about it.

## Build it

You need GNOME 46, the .NET 10 SDK, [pnpm](https://pnpm.io) and Node 24.

```
dotnet test
cd addon && pnpm install && pnpm test
```

`./install.sh` installs both parts in your home folder. GNOME loads a changed add-on after you log out and in.

## Before you send it

- The tests pass, and you have tried the change on a real or hidden desktop, in both themes if it can be seen.
- The code follows the rules in [CLAUDE.md](CLAUDE.md). Why things are the way they are is in [docs/decisions.md](docs/decisions.md).
- If AI helped you write it, say so. You are still responsible for what you send.
