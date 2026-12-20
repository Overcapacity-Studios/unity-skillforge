# game-ui-design, in Unity

*Adapted from the skill `game-ui-ux` of awesome-gamedev-agent-skills (Apache-2.0), and MODIFIED: see
this repo's NOTICE.*

How the style sheet `LOOK-UI-style` becomes a Unity game's interface, so that what you write can be
built as written:

- **Font**: a font asset the game ships (`Assets/_Project/UI/Shared/`), set once in `Tokens.uss` as
  `-unity-font-definition`. Name the font and its weights; the builder imports it.
- **Sizes**: in pixels at 1920 x 1080. The panel scales with the screen (Scale With Screen Size,
  reference 1920 x 1080, match 0.5), so a size holds at 1280 x 720 as two thirds of it. Nothing
  under 24 px is safe: the check asks 18 px at 1920 x 1080 and 12 at 1280 x 720 of every text.
- **Colours**: hex values, each with what it sits on and its ratio (`scripts/contrast.py` of
  `game-ui-design`). They become `--color-...` variables of `Tokens.uss`; no screen types a hex of
  its own.
- **Panels**: a background colour and a border width and radius, which USS has; a picture as a
  panel's background is an art item's.
- **Grid**: a step in pixels (8 is common); margins and gaps are steps of it, written as
  `--space-...` variables.
- **Chosen line**: what marks the chosen button besides colour (a sign before it, an underline), as
  USS can draw it on `:focus` or a class the controller sets.
- **Keys**: the actions the screens answer, each with a keyboard key and a gamepad button.

The HUD and the menus are UI Toolkit, never IMGUI; the states check and `ui-review` hold them to the
sheet.
