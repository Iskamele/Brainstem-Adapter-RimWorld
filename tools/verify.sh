#!/bin/zsh
# macOS. Checks the mod in the game on a test map and restores the mod list and the language. Refuses to start while the game is running.
#   zsh tools/verify.sh          the four steps below, about 40 s each
#   zsh tools/verify.sh full     the player's own mod list plus this mod
#   zsh tools/verify.sh <step>   one of: core (the game alone, in English), chinese (the same in Simplified Chinese), dlc (in Ukrainian), reload (the colony saved by dlc), removed (the same without the mod)
cd "${0:A:h}/.."
C="$HOME/Library/Application Support/RimWorld/Config/ModsConfig.xml"
L="$HOME/Library/Application Support/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log"
G="$HOME/Library/Application Support/Steam/steamapps/common/RimWorld/RimWorld.app/Mods"
SAVE="$HOME/Library/Application Support/RimWorld/Saves/BrainstemAdapterTest.rws"
running() { pgrep -f "RimWorld.app/Contents/MacOS/RimWorld" >/dev/null }
running && { echo "GAME RUNNING, not touching it"; exit 1; }
build() { (cd src/$1 && dotnet build -c Release "${@:2}" 2>&1 | grep -E " error |Build succeeded" | sort -u) }
P="$HOME/Library/Application Support/RimWorld/Config/Prefs.xml"
B=$(mktemp); cp -p "$C" "$B"; Q=$(mktemp); cp -p "$P" "$Q"
restore() { cp -p "$B" "$C" && cp -p "$Q" "$P" && echo "mod list, language and sound restored"; [ -L "$G/LoadTest" ] && unlink "$G/LoadTest"; build BrainstemAdapter }
trap restore EXIT

step() {
  echo "== $1"
  case $1 in reload|removed) build BrainstemAdapter; build LoadTest; cp src/LoadTest/About.xml build/LoadTest/About/; ln -sfn "$PWD/build/LoadTest" "$G/LoadTest";;
    *) build BrainstemAdapter -p:DefineConstants=ADAPTER_VERIFY;; esac | grep " error " && exit 1
  ln -sfn "$PWD/mod" "$G/BrainstemAdapter"
  python3 -I - "$B" "$C" "$1" <<'PY'
import re, sys
source, path, step = sys.argv[1:]
s = open(source, encoding='utf-8').read()
m = re.search(r'<activeMods>(.*?)</activeMods>', s, re.S)
ids = [i for i in re.findall(r'<li>(.*?)</li>', m.group(1)) if i.lower() != 'iskamele.brainstemadapter']
if step in ('core', 'chinese'):
    ids = [i for i in ids if i.lower() in ('brrainz.harmony', 'ludeon.rimworld')]
elif step != 'full':
    ids = [i for i in ids if i.lower() in ('brrainz.harmony', 'iskamele.ukrainify.rimworld') or i.lower().startswith('ludeon.')]
if step != 'removed':
    ids.append('iskamele.brainstemadapter')
if step in ('reload', 'removed'):
    ids.append('iskamele.loadtest')
open(path, 'w', encoding='utf-8').write(s[:m.start(1)] + '\n' + ''.join('    <li>%s</li>\n' % i for i in ids) + '  ' + s[m.end(1):])
PY
  case $1 in core) W="English";; chinese) W="ChineseSimplified (简体中文)";; full) W="";; *) W="Ukrainian (Українська)";; esac
  sed -i "" "s#<volumeMaster>.*</volumeMaster>#<volumeMaster>0</volumeMaster>#" "$P" # silent
  [ -n "$W" ] && sed -i "" "s#<langFolderName>.*</langFolderName>#<langFolderName>$W</langFolderName>#" "$P"
  M=$(head -2 "$L" | tail -1); open "steam://rungameid/294100"
  for i in $(seq 1 $([ "$1" = full ] && echo 420 || echo 120)); do
    sleep 1; [ "$(head -2 "$L" | tail -1)" != "$M" ] && grep -q "\[Adapter\] DONE" "$L" && break
  done
  pkill -f "RimWorld.app/Contents/MacOS/RimWorld"; while running; do sleep 0.3; done
  grep "\[Adapter\]" "$L" | sed 's/.*\[Adapter\] //'
  echo "errors in the log: $(grep -c ' ERROR ' "$L"), of them about the mod: $(grep ' ERROR ' "$L" | grep -ci 'brainstem')"
  grep ' ERROR ' "$L" | cut -c1-260 | sort -u -k4 | head -8
}

if [ -n "$1" ]; then step "$1"; else for s in core dlc reload removed; do step $s; done; fi
[ "$1" != dlc ] && [ "$1" != reload ] && [ -f "$SAVE" ] && rm "$SAVE"
