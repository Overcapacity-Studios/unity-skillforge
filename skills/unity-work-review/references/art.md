# An art item

Part of the `unity-work-review` skill.

An `art` item had a picture made by a generator, cut to the game's size, and put into the game
in place of a `PH_` placeholder. A generated picture is nearly always handsome on its own. What
goes wrong is that it does not belong: to the look, to the assets beside it, or to the size the
game draws it at. So do not judge the raw picture, and do not judge the asset alone. Your brief
has the section **The look** ([the look](look.md)); this is what to look at, in this order,
before you read any prompt or code:

1. **The pictures of the running game** the brief lists (`shots/shot-*.png`). The asset is
   judged here, at the size the game draws it, against what it stands on. Find it first. If you
   cannot find it at a glance, or cannot tell what it is, that is the finding: an enemy that
   reads as scenery fails however well it is painted.
2. **`design/art-bible.md`**: the style prompt, the primary reference (the picture the user
   chose) and the palette. Open the reference: it is the target the whole set is held to.
   Compare one rule at a time: outline (colour, weight, there or not), palette, the direction
   of the light, how much detail there is for its size, its scale against the player. One
   asset with a black outline among plum ones is a `rework` with that sentence in the notes.
3. **Its neighbours**: the sprites of earlier art items (the bible's provenance table lists
   them), where they are on screen in the same pictures.
4. **The `.gen.json` beside the original** (under `art-source/generated/`): the prompt must
   start with the bible's style prompt, word for word. A prompt without it is a finding even
   when the picture looks right, because the next one will not.

Then what a generated asset gets wrong that a picture or the files show:

- **Cut wrong.** A frame with a slice of its neighbour beside it, an ear cut off, a part
  missing.
- **Not on the ground.** Feet above or inside the surface: the sprite's pivot is at its feet,
  so the object was moved or the collider changed.
- **Scaled in the scene.** Soft or blocky against its neighbours. The asset is cut to its size
  by the sprite fit; a scale other than 1 on its Transform (read the prefab or the scene) is a
  finding.
- **Motion** (a character): in the three pictures the pose should differ. A sheet that slides
  without moving its legs shows in them. Four frames are a short stride: that is the method's
  known price and not a finding.
- **The placeholder is still there**, or the thing plays differently than before: art changes
  what is drawn, not where the collider is. Read the diff of the prefab for a collider, a
  size or a speed that changed.
- **Not a sprite of the project.** When an acceptance line names the sprite check, run it (it
  writes only its report, to `Logs/`):

  ```bash
  unity test . --mode EditMode --filter Anticrunch.Checks.SpriteCheck --output Logs/anticrunch-sprite.xml -- -anticrunchSprite Assets/_Project/Art/Sprites/Player -anticrunchPpu 32
  ```

  Exit `8` fails the line; exit `6` is no verdict, as for the play check.

Each mismatch with the look goes into `mismatches` with its picture, as [the look](look.md)
says. Taste is the user's: a line you cannot check is named in the notes and left out of
`failed`.
