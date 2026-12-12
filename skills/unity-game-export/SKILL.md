---
name: unity-game-export
description: Export a finished Unity game as a Windows program a friend can run without Unity, packed in one zip, and prove it by starting the program once on its own. Use when an Anticrunch pipeline's export step starts, when the user wants an exe or a zip to send, or when an exported game does not start.
metadata:
  version: 0.1.0
---

# Game export

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

The game the user said yes to, as one Windows program in a folder and a zip of that folder,
`build/<Name>-windows.zip`. That zip is what the user sends. `qa-build` is this pack's general
build skill (build profiles, other targets, release builds); this skill is the one Windows
export an Anticrunch run ends with, and its check.

**This skill has not run in an Anticrunch run yet** (hard rule 10). Its commands have, by hand,
in Unity 6.3: the export and the export check.

## When to use

- An Anticrunch pipeline's export step starts, after the user said yes at the build gate.
- The user asks to export, package or ship the game for Windows, or wants an exe or a zip to
  send to a friend.
- An exported game does not start, shows a black window, or misses a scene the Editor shows.

## Inputs needed

- The game plays: the play check passed for the last item built. A fix here is a change to the
  game: run the play check after it, before you export.
- Anticrunch's checks in the game, `Assets/Anticrunch/` with `Editor/ExportCheck.cs`. If they
  are missing, copy them from the `work-plan` skill's `unity/Anticrunch/` folder as that skill
  says (its step 3).
- The Editor's Windows build support: `unity modules <the project's Editor version>` lists it,
  and the Editor's `Data/PlaybackEngines/` holds `windowsstandalonesupport`. It is not
  installed by this skill: if it is missing, stop and tell the user to add Windows Build
  Support to that Editor in the Unity Hub.
- The first scene of the build's scene list is where the game starts (the title screen once
  there is one).

## Steps

1. **The name.** `<Name>` is the Player settings' product name
   (`ProjectSettings/ProjectSettings.asset`, `productName`) in letters and digits only: "Ember
   Run" is `EmberRun`. The export check derives the same name. Set a product name that says
   what the game is when it is still Unity's default.
2. **The folder.** The export goes into `build/` beside `Assets/`: Unity does not import it,
   and a line `[Bb]uild/` in the project's `.gitignore` keeps it out of every checkpoint. Add
   the line with the file tools when it is not there.
3. **One MonoBehaviour per file.** Every `MonoBehaviour` must be alone in a `.cs` file named
   after its class. Several in one file run in the Editor and crash the built program at start
   (`The file '.../level0' is corrupted!`). Check the game's scripts before you build.
4. **Export.**

   ```bash
   unity build --target StandaloneWindows64 --output build/windows/<Name>.exe --allow-dirty-build
   ```

   It builds through the user's Editor when one has the project open, and starts its own in
   batch mode when none has. Exit 0 is a build; 6 a failed build, even when Unity exited 0
   (the CLI reads Unity's own verdict in the log); 14 a timeout. Unity writes the program and
   what it needs beside it (`<Name>_Data/`, `UnityPlayer.dll`, `MonoBleedingEdge/`) into
   `build/windows/`: all of it is the program. If `build/windows/` holds a program of another
   name from an earlier export, ask the user before deleting anything; in an unattended run,
   leave it.
5. **Pack, and start it once.**

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Logs/anticrunch-export.xml -- -anticrunchPack
   ```

   This packs `build/windows/` into `build/<Name>-windows.zip`, in place of an older zip, then
   checks. It leaves out what Unity marks `_DoNotShip` (Burst's debug information): never zip
   the folder by hand. With `-- -anticrunchExport` in place of `-- -anticrunchPack` it only
   checks: that is the step's done-check, and Anticrunch runs it again after you. With neither,
   it does nothing (a run of every test before the export must not fail on it). It starts the
   program by itself, outside the Editor, with no window, for ten seconds. What its failures
   mean:

   | It says | What it means | What to do |
   | --- | --- | --- |
   | `There is no build/windows/<Name>.exe` | Not exported, or under another name | Steps 1 and 4 |
   | `<Name>_Data is not beside <Name>.exe` | Half a program | Export again |
   | `... changed after the program was exported` | The game changed after the export | Export and pack again |
   | `There is no ...zip`, `The zip is older` | Not packed since the export | Step 5 with `-anticrunchPack` |
   | `<Name>.exe logged: ...Exception` | The program throws where the Editor did not: often a reference set only in the Editor, or a scene not in the scene list | Find it with the play check, fix it, export again |
   | `quit by itself with code` | The program crashed or quit at start | Read `Logs/anticrunch-export-run.log` |

6. **Hand over.** With `design-update-state`, record that the game was exported, from which
   state of the game, and how to do it again (steps 4 and 5). Reply with the program and the
   size of its folder, the zip and its size, what the check reported, the two caveats under
   Common mistakes, and where the zip is.

## Unity CLI commands used

```bash
unity modules 6000.3.29f1        # the Editor version from ProjectSettings/ProjectVersion.txt
unity build --target StandaloneWindows64 --output build/windows/<Name>.exe --allow-dirty-build
unity test . --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Logs/anticrunch-export.xml -- -anticrunchPack
unity test . --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Logs/anticrunch-export.xml -- -anticrunchExport
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
```

`unity test` refuses a project open in an Editor (exit 6, "already open in a running Editor").

## Files to read (exact paths)

| What | Path |
| --- | --- |
| The product name | `ProjectSettings/ProjectSettings.asset` (`productName`) |
| The scene list | `ProjectSettings/EditorBuildSettings.asset` |
| The check's own words, when a failure is unclear | `Assets/Anticrunch/Editor/ExportCheck.cs` |
| The program's log from the check | `Logs/anticrunch-export-run.log` |
| Build targets and profiles beyond this one export | the `qa-build` skill |

## Done checklist

- [ ] `build/windows/<Name>.exe` exists with `<Name>_Data/` beside it, built after the last
      change to the game.
- [ ] `build/<Name>-windows.zip` holds it.
- [ ] The export check passed.
- [ ] `build/` is in `.gitignore`.
- [ ] `design/STATE.md` says how to export again; the reply gives both sizes and both caveats.

## Common mistakes

- Closing the user's Editor to make `unity test` run. Say that the project is open, and stop.
- Reporting that the program draws. The check runs it with no window: it proves the program
  starts alone, loads its first scene and does not throw for ten seconds, not that it draws.
  Say so, and ask the user to start it once themself.
- Leaving out the Windows warning. The first start of an unsigned program from elsewhere shows
  "Windows protected your PC" (More info, Run anyway); the friend will see it. Signing is not
  part of this skill.
- Two `MonoBehaviour`s in one file, which only the built program punishes.
- A zip packed before the last export.
