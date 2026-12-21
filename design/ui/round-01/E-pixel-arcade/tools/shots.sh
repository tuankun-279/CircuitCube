#!/bin/sh
# Render every part in both themes with headless Edge into ../shots, frozen on a telling frame.
D="D:/Projects/Own_Project/Puzzle_Robot/design/ui/round-01/E-pixel-arcade"
EDGE="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"
frame() { case "$1-$2" in a-*) echo 24;; b-*) echo 36;; c-*) echo 38;; d-dark) echo 20;; d-light) echo 78;; e-dark) echo 30;; e-light) echo 52;; esac; }
for t in dark light; do for p in a b c d e; do
  "$EDGE" --headless=new --disable-gpu --hide-scrollbars --allow-file-access-from-files --window-size=1080,1920 \
    --virtual-time-budget=1500 --screenshot="$D/shots/E-$p-$t.png" "file:///$D/index.html?part=$p&theme=$t&f=$(frame $p $t)" 2>/dev/null
done; done
