# Takes the 10 review stills (every part, dark and light) with headless Edge.
# Each still uses ?t=<seconds> so the loop is frozen mid-cue (headless capture does not advance CSS animations).
param([string]$Extra = "")
$edge = "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = (Split-Path -Parent $dir) -replace '\\', '/'
$ts = @{ a = '1.9'; b = '2.0'; c = '2.1'; d = '2.0'; e = '1.8' }
foreach ($theme in 'dark', 'light') {
  foreach ($p in 'a', 'b', 'c', 'd', 'e') {
    $q = "?part=$p&t=$($ts[$p])"
    if ($theme -eq 'light') { $q += '&theme=light' }
    & $edge --headless=new --disable-gpu --hide-scrollbars --window-size=1080,1920 --virtual-time-budget=1500 `
      --user-data-dir="$env:TEMP\edge-d-shot" --screenshot="$dir\D-$p-$theme.png" "file:///$root/index.html$q" 2>$null | Out-Null
  }
}
