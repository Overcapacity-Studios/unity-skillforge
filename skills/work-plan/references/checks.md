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
- **The items check** is the plan step's own, run on its items file (the skill's step 5).
- **The export check** is for the export step, after the build (`game-export`). You plan no
  item for the export.

`unity test` starts its own Editor in batch mode, so it needs a Unity licence on the machine,
and it refuses a project that is open in an Editor (exit 6, "already open in a running
Editor"). Never close the user's Editor: say so and stop.
