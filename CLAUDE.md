# Pixel Assistant

A desktop cat for GNOME that one talks to. The add-on in `addon/` (strict TypeScript) shows the cat, the writing, the questions and the settings. The engine in `src/` (C#, .NET 10, no window) listens, speaks and runs the workers. `docs/development.md` explains the parts and the messages between them.

## Design

It belongs with Pixel PDF and Pixel Caption and looks like them. Reuse that look, don't invent.
- Two themes and no more: Dusk (light, the default) and Lo-fi (dark). Colours are in `addon/src/Look.ts`. Check a visible change in both.
- Panels have a thin line and a hard shadow to the lower right. The accent marks what needs attention.
- The cat's drawings are Pixel PDF's.
- Less text. No flashes or pops.

## Working agreements

- Use only the command-line programs and their existing logins. Never ask for or store an API key.
- Linux with GNOME only. Nothing may depend on one particular computer, account or model.
- The microphone is on only after the user turns it on, and the top bar must show it.
- A risky action needs a click, never only a spoken yes. Show all of what would happen.
- The repository is public: nothing personal in code, pictures or commits, and commits use the noreply address.
- Commit atomically and only when asked. Never print the owner's personal details.
- Never merge into `main` or push to it without the owner's approval of that change.
- Record trade-offs in `docs/decisions.md`, newest first.
- Name branches `<type>/<short-description>`: `feature/`, `fix/`, `refactor/`, `chore/` or `release/`.

## Code guidelines

- Inline comments are `// TODO:`, `// NOTE:` or `// HACK:` and nothing else, and say why, not what. `///` and `/** */` summaries are fine.
- Everything the add-on makes when it is turned on is undone when it is turned off: signals, timers, widgets, keys.
- Delete what is unused in the same change. No stubs and no settings nothing reads.
- Tunable numbers are named constants with the unit in the name.

## Check a change

1. Run `dotnet test`, and `pnpm test` in `addon/`.
2. Try the add-on in a hidden desktop: `dbus-run-session gnome-shell --headless --wayland --virtual-monitor 1280x800`, with its own `HOME` and `XDG_*` folders. GNOME loads changed code only after logging out and in.
3. Test the voice with a PipeWire of its own and recorded speech. Never use the real microphone or speakers for a test. Real answers use some of the Claude or ChatGPT allowance.
