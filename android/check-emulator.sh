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
component=$package/io.github.wenznyyoung.chatterbox.MainActivity
apk=$(find android/bin/Release -iname '*check-Signed.apk' -print -quit)
test -f "$apk"
adb install --no-incremental -g "$apk"
# Let the new emulator finish configuring its network before opening the first socket.
sleep 20
adb shell locksettings set-disabled false
adb shell input keyevent 224
adb shell wm dismiss-keyguard
adb shell settings put system screen_off_timeout 300000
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
mkdir -p "$RUNNER_TEMP/shots"
for screen in manager selection invite settings nicknames listening; do
  wait_log "SCREEN $screen"
  adb exec-out screencap -p > "$RUNNER_TEMP/shots/$screen.png"
done
wait_log "PASS wizard and encrypted profile"
echo "PASS wizard and encrypted profile"
wait_log "live visible="
exchange 1 True True foreground
adb shell input keyevent HOME
sleep 2
exchange 2 False True background
adb shell dumpsys battery unplug
adb shell settings put secure lock_screen_lock_after_timeout 0
adb shell input keyevent 223
sleep 8
adb shell dumpsys power | grep -E 'mWakefulness=Asleep|mWakefulness=Dozing'
exchange 3 False False screen-off
adb logcat -d -s RelayCheck:I | grep -F 'sent visible=False interactive=False locked=True' || echo 'Screen off with no secure keyguard'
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
# Probe a second time after Android has had time to apply its idle network rules.
if grep -Fxq reply-4 "$state/outbox"; then
  echo 5 > "$state/inbox"
  sleep 15
  adb shell dumpsys deviceidle get deep
  if grep -Fxq reply-5 "$state/outbox"; then
    echo "OBSERVED reply later in forced idle"
  else
    echo "OBSERVED delayed second probe while idle"
  fi
else
  echo "Deferred fifth probe until wake"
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
if [[ $(cat "$state/inbox") == 4 ]]; then echo 5 > "$state/inbox"; fi
for _ in {1..60}; do
  if grep -Fxq reply-5 "$state/outbox"; then break; fi
  sleep 1
done
grep -Fx reply-5 "$state/outbox"
echo 6 > "$state/inbox"
for _ in {1..60}; do
  if grep -Fxq reply-6 "$state/outbox"; then break; fi
  sleep 1
done
grep -Fx reply-6 "$state/outbox"
test "$(wc -l < "$state/outbox")" -eq 6
echo "PASS recovery and no duplicate replies"
