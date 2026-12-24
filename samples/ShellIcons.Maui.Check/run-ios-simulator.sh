#!/usr/bin/env bash
# Runs the check app on an iOS Simulator: screenshots in light and dark mode, then a tap on the icon.
# Usage: run-ios-simulator.sh path/to/ShellIcons.Maui.Check.app   (screenshots go to $OUT, default ./screenshots)
# The tap needs idb (pip install fb-idb, brew install facebook/fb/idb-companion). Without it the tap is skipped, or fails if REQUIRE_TAP=1.
set -euo pipefail

APP=${1:?path to ShellIcons.Maui.Check.app}
OUT=${OUT:-screenshots}
BUNDLE=dev.shellicons.check
mkdir -p "$OUT"

# The newest iOS runtime's "Pro" iPhone, or its first iPhone.
udid=$(xcrun simctl list devices available -j | python3 -c '
import json, sys
devices = json.load(sys.stdin)["devices"]
def version(key): return [int(p) for p in key.rsplit("iOS-", 1)[1].split("-")]
for runtime in sorted((k for k in devices if ".iOS-" in k), key=version, reverse=True):
    phones = [d for d in devices[runtime] if d["name"].startswith("iPhone")]
    if phones:
        pick = next((d for d in phones if d["name"].endswith(" Pro")), phones[0])
        print(pick["udid"]); sys.stderr.write(pick["name"] + " on " + runtime.rsplit(".", 1)[1] + "\n"); break
')
[ -n "$udid" ] || { echo "No iPhone simulator found" >&2; exit 1; }

# macOS has no `timeout`.
limit() {
  perl -e '
    my $seconds = shift;
    my $pid = fork // die;
    if (!$pid) { exec @ARGV or exit 127 }
    $SIG{ALRM} = sub { kill 9, $pid; waitpid $pid, 0; print STDERR "Stopped after ${seconds}s: @ARGV\n"; exit 124 };
    alarm $seconds;
    waitpid $pid, 0;
    exit($? & 127 ? 1 : $? >> 8);
  ' "$@"
}

# Booting sometimes hangs on GitHub's Macs. A normal first boot takes about 3 minutes.
booted=
for attempt in 1 2 3; do
  if limit 300 xcrun simctl bootstatus "$udid" -b; then booted=1; break; fi
  echo "The simulator didn't boot (attempt $attempt)" >&2
  if [ -n "${CI:-}" ]; then killall -9 com.apple.CoreSimulator.CoreSimulatorService || true; fi
  limit 60 xcrun simctl shutdown "$udid" || true
done
[ -n "$booted" ] || exit 1
xcrun simctl ui "$udid" appearance light
xcrun simctl status_bar "$udid" override --time 9:41 # so that only the theme changes between screenshots
xcrun simctl install "$udid" "$APP"
started=$(mktemp)
pid=$(xcrun simctl launch --stdout="$PWD/$OUT/app.log" --stderr="$PWD/$OUT/app-errors.log" "$udid" "$BUNDLE" | awk '{print $NF}')

# A crashed app leaves the home screen, which still makes a fine-looking screenshot.
check_running() {
  kill -0 "$pid" 2>/dev/null && return
  echo "The app crashed" >&2
  tail -60 "$OUT/app.log" "$OUT/app-errors.log" >&2 || true
  find ~/Library/Logs/DiagnosticReports -newer "$started" -name 'ShellIcons*' -exec cp {} "$OUT/" \; || true
  exit 1
}

sleep 20
xcrun simctl io "$udid" screenshot "$OUT/1-light.png"
check_running

# The icons take their color from a DynamicResource the app swaps when the theme changes.
xcrun simctl ui "$udid" appearance dark
for attempt in 1 2 3 4 5 6 7 8 9 10 11 12; do
  sleep 5
  xcrun simctl io "$udid" screenshot "$OUT/2-dark.png"
  check_running
  cmp -s "$OUT/1-light.png" "$OUT/2-dark.png" || break
done
if cmp -s "$OUT/1-light.png" "$OUT/2-dark.png"; then
  echo "The page didn't change with the theme" >&2
  exit 1
fi
sleep 5 # the change may have been caught halfway
xcrun simctl io "$udid" screenshot "$OUT/2-dark.png"
xcrun simctl ui "$udid" appearance light
sleep 3

if ! command -v idb >/dev/null; then
  echo "idb not found: skipping the tap check"
  exit "${REQUIRE_TAP:-0}"
fi

# Writes the elements on screen to $1 once they include $2. The first reads can time out on a slow Mac.
read_ui() {
  for _ in 1 2 3 4 5 6; do
    if limit 60 idb ui describe-all --udid "$udid" > "$1" && grep -q "$2" "$1"; then return; fi
    sleep 5
  done
  echo "'$2' isn't on the screen" >&2
  return 1
}

limit 60 idb connect "$udid" >/dev/null
read_ui "$OUT/ui-before.json" "Not tapped"

# Tap the middle of the X icon (accessibility label "Close"); fall back to 24 points left of the label.
read -r x y < <(python3 - "$OUT/ui-before.json" <<'PY'
import json, sys
items = json.load(open(sys.argv[1]))
def find(pred): return next((i for i in items if pred(i)), None)
icon = find(lambda i: i.get("AXLabel") == "Close" or i.get("AXUniqueId") == "TapIcon")
if icon:
    f = icon["frame"]; print(round(f["x"] + f["width"] / 2), round(f["y"] + f["height"] / 2))
else:
    label = find(lambda i: i.get("AXUniqueId") == "TapLabel" or i.get("AXLabel") == "Not tapped")
    f = label["frame"]; print(round(f["x"] - 24), round(f["y"] + f["height"] / 2))
PY
)
echo "Tapping the icon at $x,$y"
limit 60 idb ui tap --udid "$udid" "$x" "$y"
sleep 2
xcrun simctl io "$udid" screenshot "$OUT/3-tapped.png"

if read_ui "$OUT/ui-after.json" "Tapped 1"; then
  echo "Tap reached the border"
else
  echo "Tap did not reach the border" >&2
  exit 1
fi
