# Pixel Assistant

A voice assistant for the Windows desktop in C# (.NET 10, Avalonia). `README.md` explains the parts.

## Design

- Space Kickers is the reference: colours from its `Theme.uss` (in `src/PixelAssistant/UI/Look.cs`), Rajdhani font, cut corners with amber brackets, flat shading.
- Amber means the cat needs attention or is active. Blue is what the user said.
- Less text. No flashes or pops.

## Working agreements

- Use only the command-line programs and their existing logins. Never ask for or store an API key.
- The microphone is on only after the user turns it on, and the window must show it.
- A risky action needs a click, never only a spoken yes.
- Commit atomically and only when asked. Never print the owner's personal details.
- Never merge into `main` or push to it without the owner's approval of that change.
- Record trade-offs in `docs/decisions.md`, newest first.
- Name branches `<type>/<short-description>`: `feature/`, `fix/`, `refactor/`, `chore/` or `release/`.

## Code guidelines

- Inline comments are `// TODO:`, `// NOTE:` or `// HACK:` and nothing else, and say why, not what. `///` summaries are fine.
- Delete what is unused in the same change. No stubs and no settings nothing reads.
- Tunable numbers are named constants with the unit in the name.

## Check a change

1. Run `dotnet test`.
2. Run the app with `--test-speech <wav> --log <file>`: the log must show the question, the job, Claude's answer and the cat saying it. This uses some of the ChatGPT and Claude allowance.
