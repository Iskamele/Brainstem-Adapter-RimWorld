#!/bin/zsh
# macOS. Runs the check of src/BrainstemAdapter/Verify.cs in the game on a test map and restores the mod list.
#   zsh tools/verify.sh        the game, its DLC, Harmony, the Ukrainian translation and this mod
#   zsh tools/verify.sh full   the player's own mod list plus this mod
# Refuses to start while the game is running.
cd "${0:A:h}/.."
C="$HOME/Library/Application Support/RimWorld/Config/ModsConfig.xml"
L="$HOME/Library/Application Support/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log"
G="$HOME/Library/Application Support/Steam/steamapps/common/RimWorld"
running() { pgrep -f "RimWorld.app/Contents/MacOS/RimWorld" >/dev/null }
running && { echo "GAME RUNNING, not touching it"; exit 1; }
build() { (cd src/BrainstemAdapter && dotnet build -c Release "$@" 2>&1 | grep -E " error |Build succeeded" | sort -u) }
build -p:DefineConstants=ADAPTER_VERIFY | grep -q "Build succeeded" || { build; exit 1; }
for d in "$G/Mods" "$G/RimWorld.app/Mods"; do [ -d "$d" ] && ln -sfn "$PWD/mod" "$d/BrainstemAdapter"; done
B=$(mktemp); cp -p "$C" "$B"
python3 -I - "$C" "${1:-min}" <<'PY'
import re, sys
path, mode = sys.argv[1:]
s = open(path, encoding='utf-8').read()
m = re.search(r'<activeMods>(.*?)</activeMods>', s, re.S)
ids = re.findall(r'<li>(.*?)</li>', m.group(1))
if mode != 'full':
    ids = [i for i in ids if i.lower() in ('brrainz.harmony', 'iskamele.ukrainify.rimworld') or i.lower().startswith('ludeon.')]
ids = [i for i in ids if i.lower() != 'iskamele.brainstemadapter'] + ['iskamele.brainstemadapter']
open(path, 'w', encoding='utf-8').write(s[:m.start(1)] + '\n' + ''.join('    <li>%s</li>\n' % i for i in ids) + '  ' + s[m.end(1):])
PY
M=$(head -2 "$L" | tail -1); open "steam://rungameid/294100"
for i in $(seq 1 $([ "$1" = full ] && echo 420 || echo 150)); do
  sleep 1; [ "$(head -2 "$L" | tail -1)" != "$M" ] && grep -q "\[Adapter\] DONE" "$L" && break
done
pkill -f "RimWorld.app/Contents/MacOS/RimWorld"; while running; do sleep 0.3; done
cp -p "$B" "$C" && echo "mod list restored"
grep "\[Adapter\]" "$L" | sed 's/.*\[Adapter\] //'
echo "errors that name the mod: $(grep -A8 ' ERROR ' "$L" | grep -ci 'brainstem')"
build
