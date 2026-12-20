#!/usr/bin/env bash
# The states check, the beauty pictures, the ui capture and the placeholder
# audit of work-plan's Unity checks, run on the fixture game beside this file
# with a real Unity Editor. See README.md. From Git Bash:
#
#   bash skills/work-plan/tests/states/run.sh <a folder> [variant ...]
#
# It needs the Unity CLI (`unity`) and a Unity licence; it spends nothing.
set -u
here="$(cd "$(dirname "$0")" && pwd)"
skill="$(cd "$here/../.." && pwd)"
repos="$(cd "$skill/../../.." && pwd)"
root="${1:?a folder to work in}"
shift
mkdir -p "$root"
root="$(cd "$root" && pwd)"
project="$root/stfixture"
variants=("$@")
[ ${#variants[@]} -eq 0 ] && variants=(judge full no-pause no-save no-gamepad low-contrast imgui audit captures)
failed=0
say() { echo "run.sh: $*"; }
bad() { say "FAILED: $*"; failed=1; }

if [ ! -f "$project/ProjectSettings/ProjectVersion.txt" ]; then
  say "making the project (a few minutes)"
  unity projects create stfixture --output-dir "$root" --template 2d --editor-version 6000.3.29f1 --no-cloud --non-interactive >"$root/create.log" 2>&1 || { bad "unity projects create: see $root/create.log"; exit 1; }
fi
cd "$project" || exit 1

# The checks, word for word, as the plan step copies them; the fixture game; the judge's tests.
# Copied over what is there, so that each file keeps its .meta and its id: a script that came back
# with a new id left a scene built with it, and an Editor that compiled nothing new, without the
# script. What the source no longer has goes, with its .meta.
sync() {
  local from="$1" to="$2"
  mkdir -p "$to"
  ( cd "$to" && find . -type f ! -name '*.meta' ) | while read -r file; do
    [ -e "$from/$file" ] || rm -f "$to/$file" "$to/$file.meta"
  done
  cp -r "$from/." "$to/"
}
sync "$skill/unity/Anticrunch" Assets/Anticrunch
sync "$here/Fixture" Assets/Fixture
rm -f Assets/Fixture/*.in Assets/Fixture/ImguiHud.cs Assets/Fixture/ImguiHud.cs.meta
sync "$skill/tests/judge" Assets/AnticrunchTests
mkdir -p Assets/_Project/States fixture
cp "$here/playthrough.json" Assets/_Project/States/playthrough.json
echo full > fixture/variant.txt
# Every script compiled anew by the first Editor: a copied project's compiled scripts may be another's.
rm -rf Library/ScriptAssemblies

# The scene's script imported in an Editor of its own, then the scene built in the next (FixtureSetup.cs
# says why). A build that stops (StGame no class of its file yet) is imported and built once more.
import_scripts() {
  unity run . --no-tail --log-file "Logs/fixture-import.log" -- -executeMethod StFixture.FixtureSetup.Import >/dev/null 2>&1 \
    || bad "the fixture's script was not imported: see $project/Logs/fixture-import.log"
}
imported=""
build() {
  [ -n "$imported" ] || { import_scripts; imported=yes; }
  if ! unity run . --no-tail --log-file "Logs/fixture-$1.log" -- -executeMethod StFixture.FixtureSetup.Build -fixtureArt "$1" >/dev/null 2>&1; then
    cp "Logs/fixture-$1.log" "Logs/fixture-$1-first.log" 2>/dev/null
    say "the fixture's scene ($1) was not built the first time (Logs/fixture-$1-first.log): imported and built once more"
    import_scripts
    unity run . --no-tail --log-file "Logs/fixture-$1.log" -- -executeMethod StFixture.FixtureSetup.Build -fixtureArt "$1" >/dev/null 2>&1 \
      || bad "the fixture's scene ($1) was not built: see $project/Logs/fixture-$1.log"
  fi
  # The scene's game script is StGame.cs, by its id: else every states run would see only play.
  local id
  id=$(sed -n 's/^guid: //p' Assets/Fixture/StGame.cs.meta 2>/dev/null)
  if [ -z "$id" ] || ! grep -q "guid: $id" Assets/Fixture/Main.unity; then
    bad "the fixture's scene ($1) does not hold StGame.cs (id ${id:-none}): see $project/Logs/fixture-$1.log"
  fi
}

# The states check's command, word for word as Unity's game-mvp has it.
states() {
  unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-states-1080.xml -- -anticrunchStates 1080 && unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-states-720.xml -- -anticrunchStates 720 || exit 10
}

# The ids of a report, sorted, and its error if it has one.
ids() {
  python - "$1" <<'EOF'
import json, sys
report = json.load(open(sys.argv[1], encoding="utf-8"))
if report.get("error"):
    print("error: " + report["error"])
for finding in sorted(report.get("findings", []), key=lambda f: f["id"]):
    print(finding["id"])
EOF
}

compare() {
  local name="$1" code="$2" report="$3"
  local got="$root/pictures/$name/got.txt"
  mkdir -p "$root/pictures/$name"
  { echo "exit $code"; [ -f "$report" ] && ids "$report" || echo "no report"; } | tr -d '\r' >"$got"
  if diff -u "$here/expected/$name.txt" "$got" >"$root/pictures/$name/diff.txt"; then
    say "$name: as expected ($(head -1 "$got"))"
  else
    bad "$name: not as expected:"; cat "$root/pictures/$name/diff.txt"
  fi
}

restore() {
  echo full > fixture/variant.txt
  cp "$here/playthrough.json" Assets/_Project/States/playthrough.json
  rm -f Assets/Fixture/ImguiHud.cs Assets/Fixture/ImguiHud.cs.meta
}

built=""
for variant in "${variants[@]}"; do
  case "$variant" in
    judge)
      unity test . --mode EditMode --filter AnticrunchTests --output Logs/judge.xml >/dev/null 2>&1
      code=$?
      result=$(grep -o 'testcasecount="[0-9]*" result="[A-Za-z()]*" total="[0-9]*" passed="[0-9]*" failed="[0-9]*"' Logs/judge.xml | head -1)
      [ $code -eq 0 ] && say "judge: the judge's tests passed ($result)" || { bad "judge: the judge's tests failed ($result), see $project/Logs/judge.xml"; grep -o 'fullname="[^"]*" [^>]*result="Failed"' Logs/judge.xml | head -20; }
      ;;
    full|no-pause|no-save|no-gamepad|low-contrast|imgui)
      [ "$built" = finished ] || { build finished; built=finished; }
      restore
      echo "$variant" > fixture/variant.txt
      [ "$variant" = no-pause ] && cp "$here/playthrough-no-pause.json" Assets/_Project/States/playthrough.json
      [ "$variant" = imgui ] && cp "$here/Fixture/ImguiHud.cs.in" Assets/Fixture/ImguiHud.cs
      rm -f .anticrunch/work/final/states.json
      ( states ) >"$root/states-$variant.log" 2>&1
      code=$?
      compare "$variant" "$code" .anticrunch/work/final/states.json
      rm -rf "$root/pictures/$variant/states"
      [ -d .anticrunch/work/final/states ] && cp -r .anticrunch/work/final/states "$root/pictures/$variant/states"
      [ -f .anticrunch/work/final/states.json ] && cp .anticrunch/work/final/states.json "$root/pictures/$variant/"
      restore
      ;;
    audit)
      mkdir -p art-source/generated/player .anticrunch
      printf 'not a picture\n' > art-source/generated/player/player.png
      cp "$here/assets.json" .anticrunch/assets.json
      for art in placeholder finished; do
        # The placeholder game has no picture of the player but its PH_ one: what an earlier finished build left goes.
        [ "$art" = placeholder ] && rm -f Assets/_Project/Art/Player.png Assets/_Project/Art/Player.png.meta
        build "$art"; built="$art"
        rm -f .anticrunch/work/audit/placeholders.json
        ( unity test . --mode EditMode --filter Anticrunch.Checks.Placeholders --output Logs/anticrunch-audit.xml -- -anticrunchAudit || exit 10 ) >"$root/audit-$art.log" 2>&1
        code=$?
        compare "audit-$art" "$code" .anticrunch/work/audit/placeholders.json
        cp .anticrunch/work/audit/placeholders.json "$root/pictures/audit-$art/" 2>/dev/null
        python - .anticrunch/work/audit/placeholders.json "$art" <<'EOF' || bad "audit-$art: what it saw of the assets is not as expected"
import json, sys
seen = {a["id"]: a for a in json.load(open(sys.argv[1], encoding="utf-8")).get("assets", [])}
want = {"player": {"id": "player", "importStatus": "not-imported", "placeholder": True} if sys.argv[2] == "placeholder"
        else {"id": "player", "importStatus": "imported", "placeholder": False},
        "theme": {"id": "theme", "importStatus": "missing"}}
if seen != want:
    print("run.sh: assets seen %s, wanted %s" % (seen, want)); sys.exit(1)
print("run.sh: audit-%s: the assets seen as expected" % sys.argv[2])
EOF
      done
      ;;
    captures)
      [ "$built" = finished ] || { build finished; built=finished; }
      restore
      unity test . --mode PlayMode --filter Anticrunch.Checks.Beauty --output Logs/anticrunch-beauty.xml -- -anticrunchItem final-build-1-look >"$root/beauty.log" 2>&1 \
        || bad "the beauty capture failed: see $project/Logs/anticrunch-beauty.xml"
      unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-ui.xml -- -anticrunchItem screens -anticrunchUi >"$root/ui.log" 2>&1 \
        || bad "the ui capture failed: see $project/Logs/anticrunch-ui.xml"
      rm -rf "$root/pictures/capture-beauty" "$root/pictures/capture-ui"
      mkdir -p "$root/pictures"
      cp -r .anticrunch/work/final-build-1-look "$root/pictures/capture-beauty" 2>/dev/null
      cp -r .anticrunch/work/screens "$root/pictures/capture-ui" 2>/dev/null
      # The beauty pictures held to the rule Unreal's are: unreal-agent-skills' own checker, when it is beside this repo.
      checker="$repos/unreal-agent-skills/skills/unreal-project-setup/tests/placeholders/beauty_check.py"
      if [ -f "$checker" ]; then
        python "$checker" .anticrunch/work/final-build-1-look 0 || bad "beauty_check.py refused the beauty pictures"
      else
        say "beauty: $checker is not there; the pictures were not checked"
      fi
      # The HUD picture of the scene the play-through plays in is the HUD over play.
      cmp -s .anticrunch/work/final-build-1-look/hud/Main.png .anticrunch/work/final-build-1-look/screens/play.png \
        || bad "beauty: hud/Main.png is not the HUD over play (screens/play.png)"
      grep -q "hud/Main.png: the HUD over play" .anticrunch/work/final-build-1-look/beauty/views.txt \
        || bad "beauty: views.txt does not say where hud/Main.png came from"
      for state in title play pause settings fail win; do
        [ -f ".anticrunch/work/final-build-1-look/screens/$state.png" ] || bad "beauty: no screens/$state.png"
        for size in 1080 720; do
          [ -f ".anticrunch/work/screens/ui-$size/screens/$state.png" ] || bad "ui: no ui-$size/screens/$state.png"
        done
      done
      for size in 1080 720; do
        [ -f ".anticrunch/work/screens/ui-$size/measure.json" ] || bad "ui: no ui-$size/measure.json"
        grep -q '"problems": \[\]' ".anticrunch/work/screens/ui-$size/measure.json" || bad "ui: measure.json at $size lists problems"
      done
      say "captures: $(ls .anticrunch/work/final-build-1-look/beauty/*.png 2>/dev/null | wc -l) views, $(ls .anticrunch/work/final-build-1-look/hud/*.png 2>/dev/null | wc -l) HUD pictures, $(ls .anticrunch/work/final-build-1-look/screens/*.png 2>/dev/null | wc -l) screens"
      ;;
    *) bad "no variant $variant" ;;
  esac
done
[ $failed -eq 0 ] && say ok || say FAILED
exit $failed
