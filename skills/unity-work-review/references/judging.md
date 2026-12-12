# How to judge

Part of the `unity-work-review` skill.

## 1. Look before you read

Read every picture first, before any code. Say to yourself what you see, not what you were
told is there: "a grey floor, one orange capsule, a blue sky". If the pictures are identical,
nothing moved. If something the item is about is not in any picture, that is a finding on its
own.

Then read the builder's `capture.json` in the item's folder
(`.anticrunch/work/<item id>/capture.json`), if there is one. The Capture check reads it:
`scene` is the scene that was shown, `seconds` how long it played, and `press` the input
actions that were held, by action name. A picture of the title screen proves nothing about
level 2.

## 2. Go down the acceptance lines, one at a time

For each line, find the evidence and name its kind:

| The line is about | Evidence that counts |
|---|---|
| Something visible ("three platforms above the ground") | A picture that shows it |
| A change over time ("the player moves right") | Two pictures that differ in that way |
| A rule ("touching the spike reloads the level") | A picture that shows the outcome, or the code path read end to end: the trigger or the event, what listens to it, what that does |
| A file or a structure ("Level2.unity is loaded after level 1", "the enemy is a prefab under `Prefabs/Enemies/`", "`PlayerHealth.cs` raises the death event") | The file, read: a `.cs` script, a `.prefab`, a `.unity` scene, the build's scene list in `ProjectSettings/EditorBuildSettings.asset` |
| The run ("no error in the console") | Already proved by the item's play check; or run it yourself, below |

A line is **met** when you have evidence of the right kind. It is **not met** when the
evidence shows otherwise, **or when there is none**: something that must be seen and is in
no picture is not met, and your note says what would have shown it ("no picture shows the
pause screen: capture the scene with `Pause` in `press`").

Code that looks right is weaker than a picture. Use it for rules the scripted input could not
reach, and read the whole path, not the method name. A field set in the Inspector lives in the
`.prefab` or the `.unity` file, not the script: read both before saying a reference is unset.

## 3. Read what changed

Read the files your brief lists under "What changed". `git status` and `git diff` show the
same change against the checkpoint Anticrunch took before the item was built; a new file shows
in `git status` only, so read it whole. You are looking for three things only:

- **The item's lines, in the code**: is the rule really there, or is the picture a lucky
  frame?
- **Damage outside the item**: an earlier feature removed or disconnected, an input action
  renamed in the Input Actions asset, a scene or prefab another item made overwritten, a scene
  dropped from the build's scene list. This fails the item even though no acceptance line
  names it, because the game must run after every item.
- **Work that is not there**: an empty method, a `TODO`, a method that returns at once, a
  `NotImplementedException`, an event nobody subscribes to.

You are not reviewing style. Naming, comments, a method that could be shorter: none of it is a
reason for `rework`, and none of it belongs in the notes.

## 4. Run it, when the pictures leave a line open

You may run the play check. It changes no project file and is allowed. From the project
folder:

```bash
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml -- -anticrunchScene Assets/_Project/Scenes/Level2.unity
```

The second form plays one scene. A scene that the first scene never reaches can break without
the item's check noticing: play it when the item made it.

Read the exit code, then the report in `Logs/`. `0`: it played. `8`: it failed; the report
says why (an exception, a `Debug.LogError`, a scene that did not load). `6`: no verdict, for a
compile error, no Unity licence, an Editor crash, or the project open in a running Editor
("already open in a running Editor"). `14`: it timed out. On `6` because the user's Editor
has the project open, never close the Editor: say in your notes that you could not run it,
and judge from the pictures and the code. A `6` or a `14` is not evidence against the item.
