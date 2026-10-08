#!/bin/zsh
# Runs one of the editor's request files (AGENTS.md, "Seeing a change from outside Unity") and waits for its answer.
#
#   Tools/unity_request.sh <Name.request> <Library/result-file> [timeout-seconds] [text the result ends with]
#   e.g.  Tools/unity_request.sh CozyQuestGardens.request Library/CozyQuestGardens.result
#         Tools/unity_request.sh CozyQuestGardenCheck.request Library/CozyQuestValidation.txt 900 "^RESULT"
#
# Waits for a minute with no keyboard or mouse (Manas works on this machine; NOW=1 skips the wait when they asked for it),
# brings Unity to the front through Finder so it refreshes and recompiles, waits for that in the editor log (a request left
# before it can run the old code), leaves the request, waits for the result file to change (and, for a play check, its
# last line), then gives the front back to the app that had it.
cd "$(dirname "$0")/.."
req=$1; result=$2; timeout=${3:-900}; donewhen=${4:-}
log=~/Library/Logs/Unity/Editor.log
idle() { ioreg -c IOHIDSystem | awk '/HIDIdleTime/ {print int($NF/1000000000); exit}'; }
[ -z "$NOW" ] && while [ "$(idle)" -lt 60 ]; do sleep 5; done
front=$(osascript -e 'tell application "System Events" to get name of first process whose frontmost is true')
offset=$(( $(wc -c < $log | tr -d " ") + 1 ))
osascript -e 'tell application "System Events" to set frontmost of (first process whose name is "Finder") to true'
sleep 1
osascript -e 'tell application "System Events" to set frontmost of (first process whose name is "Unity") to true'
t0=$(date +%s)
until tail -c +$offset $log | grep -q "Initiated by RefreshV2"; do sleep 1; [ $(( $(date +%s) - t0 )) -gt 120 ] && { echo "no refresh seen"; break; }; done
sleep 4
while tail -c +$offset $log | tail -5 | grep -q "Reloading assemblies\|Compiling\|Begin MonoManager"; do sleep 2; [ $(( $(date +%s) - t0 )) -gt 240 ] && break; done
echo "refreshed after $(( $(date +%s) - t0 )) s"
before=$(stat -f %m "$result" 2>/dev/null || echo 0)
touch "Library/$req"
start=$(date +%s)
while true; do
  now=$(stat -f %m "$result" 2>/dev/null || echo 0)
  if [ "$now" != "$before" ] && [ ! -f "Library/$req" ] && { [ -z "$donewhen" ] || grep -q "$donewhen" "$result"; }; then echo "DONE after $(( $(date +%s) - start )) s"; break; fi
  if [ $(( $(date +%s) - start )) -gt $timeout ]; then echo "TIMEOUT"; break; fi
  f=$(osascript -e 'tell application "System Events" to get name of first process whose frontmost is true')
  if [ "$f" != "Unity" ]; then echo "focus left Unity for $f at $(( $(date +%s) - start )) s"; fi
  sleep 3
done
[ "$front" != "Unity" ] && osascript -e "tell application \"System Events\" to set frontmost of (first process whose name is \"$front\") to true"
head -c 4000 "$result"
