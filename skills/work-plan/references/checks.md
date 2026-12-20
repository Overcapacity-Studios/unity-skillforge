# Anticrunch's checks in a Unity game

Part of the `work-plan` skill. The checks sit beside it in `unity/Anticrunch/`; the plan step copies them into the game as `Assets/Anticrunch/`.

What each one does, and how it is run (from the project folder):

- **The play check**, every item's check, so **every item must leave the game running**, the
  first one included:

  ```bash
  unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
  ```

  It plays the **first scene of the build's scene list** (File > Build Profiles > Scene List)
  for twenty seconds of game time with scripted input, and fails on a compile error, a scene
  that does not load, an exception or a `Debug.LogError`. The input is a keyboard of its own:
  Enter, then Space, then the keyboard keys of the project-wide actions
  (`Assets/Settings/Input/GameInput.inputactions`, set as the project's actions) one after
  the other. A game that reads keys without actions gets the keys most games use.
- **The capture** plays the same way and saves three pictures to
  `.anticrunch/work/<item id>/shots/`. It shows the first scene unless the item's builder
  writes `.anticrunch/work/<item id>/capture.json` (`scene`, `seconds`, `press`: see the top
  of `Capture.cs`). Anticrunch runs it; nobody else needs to.
- **The playtest's frames**: the capture with `-anticrunchFrames` saves twelve frames over six
  seconds to `.anticrunch/work/playtest-<n>/frames/`, with `frames.txt` (the time and what was
  held at each), and leaves out the actions that stop play. Anticrunch runs it once the build has
  ended, for `unity-game-feel-review`.
- **The cut** (`CutSheet`, Edit Mode) cuts a turnaround sheet into its views for
  `unity-concept-turnaround`. It is not an item's check.
- **The art tools** (Edit Mode) put a generated file into the game and prove it is there. They
  are not an item's check; the builder of an `art` or `audio` item runs them, and an
  acceptance line may name the check:
  - `SpriteFit` cuts a generated picture to the game's size and imports it as a sprite at the
    project's pixels per unit; `SpriteCheck` fails on a file that is no sprite, another
    pixels per unit, mip maps, a rescaled or empty picture (`assets-gen-2d-sprite`,
    `2d-sprite-import`). `SpriteClip` cuts a sheet of frames into sprites standing on one
    line, a looping clip and its Animator Controller, and fails on an empty frame or one that
    crosses its cell (`2d-sprite-animation`).
  - `SoundFit` sets each sound's import by what it is for; `SoundCheck` fails on a file that is
    no sound, a silent one, the wrong load type, and a sound nothing in the game refers to
    (`assets-audio-sfx`).
  - `ModelFit` makes a prefab of a generated `.glb`, at a height in units, standing on its
    origin, with a collider; `ModelCheck` fails on a prefab with no mesh, a material the
    project cannot draw, no collider or the wrong height (`assets-gen-3d-model`).

  Each is run as the others are, with its flags after `--`; the flags are at the top of
  `SpriteArt.cs`, `SpriteClip.cs`, `SoundArt.cs` and `ModelArt.cs`.
- **The items check** is the plan step's own, run on its items file (the skill's step 6).
- **The export check** is for the export step, after the build (`unity-game-export`). You plan no
  item for the export.

`unity test` starts its own Editor in batch mode, so it needs a Unity licence on the machine,
and it refuses a project that is open in an Editor (exit 6, "already open in a running
Editor"). Never close the user's Editor: say so and stop.
