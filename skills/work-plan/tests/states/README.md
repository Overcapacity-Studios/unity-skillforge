# States check fixture

The Unity checks of a Polished MVP (`unity/Anticrunch/` beside the skill: `States.cs` and its judge
`StatesJudge.cs`, `Beauty.cs`, `Editor/Placeholders.cs`) against one small game with every screen,
made as `core-ui-toolkit` says: UI Toolkit screens of one document, keys as Input System actions of
its own with a keyboard key and a gamepad button each, the volume kept in PlayerPrefs. The game,
`StFixture`, is a round of three seconds, lost the first time; its play-through
(`playthrough.json`) goes title, play, pause, settings (the volume moved) and back, play, the round
lost, tried again, and won by a call.

Each variant is a word in the project's `fixture/variant.txt`, which the game reads; `imgui` also
adds a script, `no-pause` has a play-through of its own. What the states check must report of each,
and its exit code (`|| exit 10`, as Unity's `game-mvp` runs it), is in `expected/<variant>.txt`:

| Variant | What it changes | Found |
| --- | --- | --- |
| `full` | nothing | nothing, exit 0 |
| `no-pause` | Escape does nothing in play; the settings are opened from the title | `state-pause` |
| `no-save` | the settings are not saved when they are left | `settings-kept` |
| `no-gamepad` | no action has a gamepad button | `input-<action>-gamepad` for Confirm, Move, Pause |
| `low-contrast` | the pause screen's hint is grey-blue on the panel | `pause-1080-pause-hint-contrast`, `pause-720-pause-hint-contrast` |
| `imgui` | the HUD is drawn with `OnGUI` and the `hud` element is hidden | `hud-ui-toolkit`, `ui-imgui-Assets/Fixture/ImguiHud.cs` |

`audit` builds the scene twice: with the placeholder `PH_Player` (its picture under
`Assets/_Project/Prototype/`, and no other picture of the player), one of Unity's cubes with a flat
colour and an enemy drawn with Unity's own Square sprite, which the audit must find
(`expected/audit-placeholder.txt`; the player's asset `not-imported`, a stand-in in its place), and
finished, which it must pass (the player's asset `imported`); both times it checks what the audit
says of the assets of `assets.json`. `captures` takes the beauty pictures a final look check is
given and the screens a `ui` item's reviewer is given, holds the beauty pictures to Unreal's
`beauty_check.py` when `unreal-agent-skills` is beside this repo, and checks that every screen is in
both, with `measure.json` at both sizes. `judge` runs the judge's own tests (`../judge/`, Edit Mode):
every rule passing and failing on runs written there.

Run it from Git Bash, with the Unity CLI and a Unity licence:

```bash
bash skills/work-plan/tests/states/run.sh <a folder> [variant ...]
```

It makes a Unity 6000.3.29f1 2D project in `<folder>/stfixture` the first time (about six minutes),
copies the checks word for word as the plan step does, the fixture game and the judge's tests, builds
the scene, and runs the parts named (all of them when none is). Each part's report and pictures are
kept in `<folder>/pictures/<part>`, the captures in `<folder>/pictures/capture-beauty` and
`capture-ui`: look at them. It ends with `run.sh: ok` or `run.sh: FAILED` and the difference. A
folder of an earlier run may be given again. It spends nothing.
