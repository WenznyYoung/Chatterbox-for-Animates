#!/usr/bin/env bash
# Run only on the disposable Actions emulator.
set -euo pipefail
state="$(mktemp -d)"
echo 0 > "$state/inbox"
touch "$state/outbox"
python3 android/fixture.py "$state" &
server=$!
cleanup() {
  adb shell dumpsys deviceidle unforce || true
  adb shell dumpsys battery reset || true
  adb logcat -d -s RelayCheck:I AndroidRuntime:E monodroid:E DOTNET:E | tail -80
  cat "$state/outbox"
  kill "$server" || true
}
trap cleanup EXIT
package=io.github.wenznyyoung.chatterbox.check
component=$package/io.github.wenznyyoung.chatterbox.preview.MainActivity
adb install -g android/bin/Release/net10.0-android/publish/*-Signed.apk
adb shell wm dismiss-keyguard
adb logcat -c
adb shell am start -W -n "$component"
wait_log() {
  for _ in {1..40}; do
    if adb logcat -d -s RelayCheck:I | grep -F "$1" >/dev/null; then return; fi
    sleep 1
  done
  echo "Missing $1"
  return 1
}
exchange() {
  echo "$1" > "$state/inbox"
  wait_log "sent visible=$2 interactive=$3"
  grep -Fx "reply-$1" "$state/outbox"
  echo "PASS phase $1 · $4"
}
wait_log "live visible="
exchange 1 True True foreground
adb shell input keyevent HOME
sleep 2
exchange 2 False True background
adb shell dumpsys battery unplug
adb shell settings put secure lock_screen_lock_after_timeout 0
adb shell input keyevent 223
sleep 8
adb shell dumpsys power | grep 'mWakefulness=Asleep'
exchange 3 False False screen-off
adb shell dumpsys deviceidle enable
adb shell dumpsys deviceidle force-idle
sleep 3
adb shell dumpsys deviceidle get deep | grep IDLE
echo 4 > "$state/inbox"
sleep 18
adb shell dumpsys deviceidle get deep
if grep -Fxq reply-4 "$state/outbox"; then
  echo "OBSERVED reply in forced idle"
else
  echo "OBSERVED network suspended or delayed in forced idle"
fi
adb shell dumpsys deviceidle unforce
adb shell input keyevent 224
adb shell wm dismiss-keyguard
adb shell dumpsys battery reset
for _ in {1..60}; do
  if grep -Fxq reply-4 "$state/outbox"; then break; fi
  sleep 1
done
grep -Fx reply-4 "$state/outbox"
echo 5 > "$state/inbox"
for _ in {1..40}; do
  if grep -Fxq reply-5 "$state/outbox"; then break; fi
  sleep 1
done
grep -Fx reply-5 "$state/outbox"
test "$(wc -l < "$state/outbox")" -eq 5
echo "PASS recovery and no duplicate replies"
