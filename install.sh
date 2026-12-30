#!/bin/bash
# Builds the engine and the add-on, and installs both in your home folder.
set -euo pipefail

addon=pixel-assistant@dreadwing5
here=$(cd "$(dirname "$0")" && pwd)
program=$HOME/.local/lib/pixel-assistant
command=$HOME/.local/bin/pixel-assistant
data=${XDG_DATA_HOME:-$HOME/.local/share}/pixel-assistant

if [ "${1:-}" = --remove ]; then
    gnome-extensions uninstall "$addon" || true
    rm -rf "$program"
    rm -f "$command"
    echo "Pixel Assistant is removed. The voices are still in $data."
    exit
fi

# NOTE: Built beside the old one and swapped in, so a failed build leaves a working program.
rm -rf "$program.new"
dotnet publish "$here/src/PixelAssistant" -c Release --self-contained -o "$program.new" --nologo -v quiet
(cd "$here/addon" && pnpm install --frozen-lockfile --silent && ./build.sh)
rm -rf "$program"
mv "$program.new" "$program"
mkdir -p "$(dirname "$command")"
ln -sf "$program/pixel-assistant" "$command"
gnome-extensions install --force "$here/addon/$addon.shell-extension.zip"
echo "Pixel Assistant is installed: $(du -sh "$program" | cut -f1). Log out and in, then run: gnome-extensions enable $addon"
