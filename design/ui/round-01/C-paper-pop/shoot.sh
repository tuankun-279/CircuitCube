#!/bin/sh
# Screenshots every part in both themes with headless Edge, frozen at a telling moment (&t=ms).
D="D:/Projects/Own_Project/Puzzle_Robot/design/ui/round-01/C-paper-pop"
E="/c/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"
for th in dark light; do for pt in a:2600 b:3700 c:3300 d:${DT:-2000} e:${ET:-1800}; do
  p=${pt%%:*}; t=${pt#*:}
  "$E" --headless=new --disable-gpu --hide-scrollbars --window-size=1080,1920 --virtual-time-budget=1500 \
    --screenshot="$D/shots/C-$p-$th.png" "file:///$D/index.html?part=$p&theme=$th&t=$t" >/dev/null 2>&1
done; done
