#!/bin/sh
# Compiles the add-on into dist/ and packs it into one file that GNOME can install.
set -e
cd "$(dirname "$0")"
rm -rf dist
./node_modules/.bin/tsc
cp metadata.json stylesheet.css ../LICENSE dist/
cp -r icons schemas dist/
gnome-extensions pack dist --force --extra-source=icons --extra-source=LICENSE $(cd dist && ls *.js | grep -v extension.js | sed 's/^/--extra-source=/')
