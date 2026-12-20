# ui-review, in Unity

**The pictures.** A `ui` item's capture (`unity test . --mode PlayMode --filter
Anticrunch.Checks.States ... -- -anticrunchItem <item> -anticrunchUi`, `States.cs` in the game's
`Assets/Anticrunch/`) plays the game twice with its own play-through
(`Assets/_Project/States/playthrough.json`), the interface laid out at 1920 x 1080 and then at
1280 x 720, and photographs each screen the frame it is first counted, the HUD over play too: into
`.anticrunch/work/<item>/ui-1080/screens/<state>.png` and `ui-720/screens/`. The states are `title`,
`play` (the HUD), `pause`, `settings`, `fail` and `win`. A screen the play-through does not reach has
no picture: say so, and send back an item that made it without extending the play-through.

**What was measured.** Beside each set:

- `flow.json`: the states in the order they came, and for each screen every text shown (`name`,
  `text`, the `color` it was given, its `size` in points of the panel, `px` in pixels of the picture,
  its `box` in pixels from the top left) and the sliders, toggles and choices of the settings screen.
- `measure.json`: for each screen (`state`) each text's `contrast` against what is behind it in the
  picture (0 when it could not be measured), its height `px` and the least it may be (`leastPx`),
  whether it is `clipped`, and under `problems` what is wrong: a contrast under 4.5 to 1, a text too
  small, off the screen, over another, or not found in its colour. These are measured; take them as
  they are, and look at the picture for what they cannot say.

**The code.** The screens are UI Toolkit documents: UXML under `Assets/_Project/UI/<Screen>/`, USS
beside it, a controller under `Assets/_Project/Code/Features/UI/` (`core-ui-toolkit`). A screen or
HUD drawn with IMGUI (a `void OnGUI()` that calls `GUI.` or `GUILayout.`) is the forbidden way: a
`rework`, whatever the pictures look like. So is a screen made as a uGUI canvas: the checks cannot
read it.

**Run nothing.** The pictures and the measures were taken for you just before the review; taking
them again would change what you are judging. Read the files, and no file tool on the project.
