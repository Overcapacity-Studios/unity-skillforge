# Screens and the HUD in an Anticrunch run

Part of the `core-ui-toolkit` skill. Read it when you build a `ui` item: a title, pause, settings,
lose or win screen, or the HUD. Anticrunch checks them with its states check and the capture of a
`ui` item (`States.cs` among the checks the plan step copied into `Assets/Anticrunch/`), and
`ui-review` judges the pictures. Everything below is what those checks read.

## Screens are UI Toolkit, never IMGUI

Every screen and the HUD is a UI Toolkit document: UXML for the structure, USS for the look, a
controller script, and a `UIDocument` with the project's `PanelSettings`. Never `OnGUI` (IMGUI): the
check finds any `void OnGUI(` in the game's C# and builds it again. Never a uGUI canvas for a screen:
the check does not see one, so the screen counts as missing.

The check knows a state by the **name of a UI Toolkit element that is shown** (`display` not `none`,
visible, not transparent), in any document:

| State | Element name |
| --- | --- |
| title | `title-screen` |
| pause | `pause-screen` |
| settings | `settings-screen` (counted first when two are up) |
| lose | `fail-screen` |
| win | `win-screen` |
| the HUD over play | `hud` |

Play is when none of the five screens is shown. Give the root element of each screen's UXML that
name (`<ui:VisualElement name="pause-screen">`). A state counts once it is shown three frames in a
row; keep a screen up until the player answers it. Retry is play after the lose screen. A title
screen must be up within half a second of the first scene loading.

## The pause screen

The pause screen stops the game: `Time.timeScale = 0` while it or a settings screen opened from it
is up, and back to 1 when play goes on. It is opened by an Input System action (`Pause`), never by a
key read by its name.

## The keys

*Adapted from the skill `input-systems` of awesome-gamedev-agent-skills (Apache-2.0), and MODIFIED:
see this repo's NOTICE.*

- Every action of the game is an Input System action, in the project-wide actions or in the game's
  own; nothing reads `Input.GetKey...`, `Input.GetButton...`, `Input.GetAxis...` or
  `Keyboard.current`, `Gamepad.current`, `Mouse.current`.
- Every action has a keyboard or mouse key **and** a gamepad button.
- No key does two things at once: the actions enabled in play share no key, nor do those enabled on
  the pause screen. Switch maps as `core-input-setup` says.
- The project-wide actions' `UI` map is the interface's own navigation, which UI Toolkit uses: the
  check leaves it out, as it does Unity's Rendering Debugger.

## Settings that are kept

*Adapted from the skill `save-systems` of awesome-gamedev-agent-skills (Apache-2.0), and MODIFIED:
see this repo's NOTICE.*

The settings screen has at least a volume `Slider` whose `name` has `volume` in it
(`master-volume`). What the player sets is saved when the screen is left (`PlayerPrefs`, keys named
`settings.<name>`, with `settings.version`) and loaded when the game starts. The check plays the game
in two Editors, one after the other: the second must show what the first left.

## Layout and style

*Adapted from the skill `game-ui-ux` of awesome-gamedev-agent-skills (Apache-2.0), and MODIFIED: see
this repo's NOTICE.*

- One `PanelSettings` for the game: Scale With Screen Size, reference 1920 x 1080, match 0.5. The
  check lays the panels out at 1920 x 1080 and at 1280 x 720.
- Every text at least 18 pixels high at 1920 x 1080 (`font-size: 24px` or more is safe), inside the
  screen at both sizes, over no other text: flex rows and columns, never absolute numbers for text.
- Every text at a contrast of at least 4.5 to 1 against what is drawn behind it, measured in the
  picture. Put text on a panel of the style sheet, not straight on the game.
- Colours, the font, the sizes and the panels are the Look Spec's style sheet, `LOOK-UI-style`
  (`game-ui-design` has its form), written once as variables in `Tokens.uss`. The chosen line of a
  menu is marked by more than colour.

## The play-through

The checks play the game by the game's own play-through,
`Assets/_Project/States/playthrough.json`. Each `ui` item adds the steps that reach its screen and
come back, so that the whole file goes title, play, pause, settings, back, play, lose, retry, win:

```json
{ "steps": [
    { "waitFor": "title", "within": 2 },
    { "press": "Confirm" },
    { "waitFor": "play", "within": 2 },
    { "press": "Pause" },
    { "waitFor": "pause" },
    { "click": "settings-button" },
    { "move": "master-volume" },
    { "click": "back-button" },
    { "press": "Pause" },
    { "call": "MyGame.Cheats.Lose" },
    { "waitFor": "fail" },
    { "press": "Confirm" },
    { "call": "MyGame.Cheats.Win" },
    { "waitFor": "win" } ] }
```

- `press`: an action of the game (its first keyboard key is pressed) or a key (`escape`).
- `click`: a `Button` of the screen that is up, by its `name`.
- `move`: a `Slider` moved by a quarter of its range, a `Toggle` flipped, a `DropdownField`'s next choice.
- `call`: a static method with no parameters, by its full name: the way to lose or win on cue.
- `waitFor`: until that state is counted, at most `within` seconds (30); `wait`: seconds of game time.

A step that cannot be done (a button that is not shown, an action with no keyboard key), a name
that is none of those above (`"presss"`), or a step that does nothing stops the check, and the run
says which. The settings screen is opened in every run, and a slider moved.

## What the checks find

The states check's findings each name a subject, and one `ui` item is built for each: `STATE-pause`
(no pause screen, or the game ran on behind it), `HUD` (no element named `hud` over play, or an
`OnGUI` anywhere in the game), `input bindings` (the keys), `STATE-settings` (no volume slider, nothing
changed, not kept), and a screen's texts too small, off the screen, over each other or under 4.5 to 1.
`unity-engine-notes` says what `ui-review` is given.
