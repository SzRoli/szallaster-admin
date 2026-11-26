#!/bin/sh
# A forras/*.html sablonokból PNG-t készít a ../kepek mappába (headless Chrome).
# Futtatás: sh render.sh   (a reklam/forras mappából)
CHROME="${CHROME:-/c/Program Files/Google/Chrome/Application/chrome.exe}"
cd "$(dirname "$0")"
OUT="$(cd .. && pwd -W 2>/dev/null || pwd)/kepek"
mkdir -p ../kepek
render() { # fájl szélesség magasság
  "$CHROME" --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 \
    --default-background-color=00000000 --virtual-time-budget=3000 \
    --window-size="$2,$3" --screenshot="$OUT/${1%.html}.png" "file:///$(pwd -W 2>/dev/null || pwd)/$1" 2>/dev/null
}
render profilkep.html 1080 1080
render boritokep.html 1640 924
for f in poszt-*.html; do [ -f "$f" ] && render "$f" 1080 1350; done
for f in fb-*.html; do [ -f "$f" ] && render "$f" 1080 1350; done
ls -la ../kepek
