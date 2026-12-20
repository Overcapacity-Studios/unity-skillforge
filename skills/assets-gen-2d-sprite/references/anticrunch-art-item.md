# In an Anticrunch art item

Part of the `assets-gen-2d-sprite` skill.

When the brief is a work item of an Anticrunch run ("What to build", acceptance lines, "Build
this item and nothing else"), or a task with Anticrunch's `generate_image` tool, the provider
is settled and the steps of the skill become these. The fit and the check were run in Unity 6.3 on
generated pictures; **how a session follows this section in a run has not been seen yet**
(hard rule 10).

1. **The item is the spec.** Its words and acceptance lines say what to make, which `PH_`
   placeholder it replaces and how big the thing is in the game. The look is the bible's: read
   `design/art-bible.md`. If it is 🔴, stop and say so: there is nothing to build to.
2. **Make the picture with `mcp__anticrunch__generate_image`.** The prompt is the bible's style
   prompt, word for word, then the subject in the item's terms, then the negative prompt as
   "No ...". For anything that stands in the world (a character, an enemy, a pickup, a prop):
   `transparent: true`, the whole subject in the picture with clear space around it, seen from
   the game's camera. `path` is under `art-source/generated/<subject>/`, outside `Assets/`. A
   subject with a line in `art/concept/INDEX.md` takes `subject: <name>`. A walk or a run is
   **one** picture, never one call per frame: frames made apart do not agree. Ask for the
   eight-frame walk of `PACK/references/character-motion.md` (`size: wide`, `quality: high`,
   `transparent: true`, `subject`), four across and two down; four frames read as a two-pose
   shuffle.
3. **Spend with care.** The run has a budget in calls and dollars, and every answer says how
   much is used. Make a picture again only when it fails a rule you can name (a part missing,
   two frames that touch, an opaque background, the wrong subject), never to see whether it
   comes out nicer. Twice at most; then keep the placeholder and say what failed. When the
   budget is used up, finish with what there is and keep the placeholders for the rest.
4. **Fit it to the game** with the sprite fit, from the project folder. The height is the
   game's: units from the item, times the bible's pixels per unit.

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteFit --output Logs/anticrunch-fit.xml -- -anticrunchFit art-source/generated/player/player.png -anticrunchTo Assets/_Project/Art/Sprites/Player/Player.png -anticrunchHeight 45 -anticrunchPpu 32
   ```

   A sheet of frames (a walk, a run) is cut by the sprite clip instead, which also makes the
   looping clip and its Animator Controller and fails on a frame that is missing or crosses its
   cell:

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteClip --output Logs/anticrunch-clip.xml -- -anticrunchClip art-source/generated/player/walk.png -anticrunchTo Assets/_Project/Art/Sprites/Player/Walk.png -anticrunchGrid 4x2 -anticrunchHeight 45 -anticrunchPpu 32 -anticrunchFps 12 -anticrunchShots .anticrunch/work/<item id>/clip
   ```

   It writes `Walk_0.png` to `Walk_7.png`, `Walk.anim` and `Walk.controller`, and prints how
   much the frames' heights and baselines differ as drawn: a few pixels is a walk's down and up
   poses; tens of pixels is a frame drawn at another size, a sheet to make again.
   `-anticrunchShots` draws each frame as the clip shows it into that folder (`strip.png` is all
   of them side by side): look at it before the item ends. An exit 8 names the frame and the
   edge: make the sheet again (rule 3), never cut it by hand. A background or a panel is fitted
   whole: `-anticrunchSize 640x360` in place of the height. Add `-anticrunchFilter point` when
   the bible's filter mode is Point. The fit sets the import settings of `2d-sprite-import`;
   set none yourself, and never scale the object to correct a size: fit again at another height.
5. **Put it into the game in the same item.** Replace the placeholder the item names, where it
   is (the prefab or the scene, through the Editor's tools or an Editor script, never by
   editing a `.meta`): the `SpriteRenderer`'s sprite, or for a sheet the `Animator`'s controller
   from the sprite clip, driven by parameters as `2d-sprite-animation` says. The pivot is at the feet, so the object
   stays where it was. Colliders, sizes and speeds are as they were. Remove the `PH_` asset
   only when nothing else uses it.
6. **Check it**, and read what it prints (the size of each sprite in units):

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteCheck --output Logs/anticrunch-sprite.xml -- -anticrunchSprite Assets/_Project/Art/Sprites/Player -anticrunchPpu 32
   ```

   Exit 0: every picture there is a sprite of the project. Exit 8: the report names each file
   and what is wrong with it. Exit 6: the project is open in an Editor, or there is no licence;
   say that the check did not run, and never close the user's Editor. The item's own check
   then plays the game, and the reviewer judges the asset in the pictures of the running game.
7. **Record it**: a row in the bible's provenance table (the sprite's folder, "OpenAI through
   Anticrunch", the item's id, the date; the `.gen.json` beside each original holds the prompt
   and the cost), and the new file on its subject's line of `art/concept/INDEX.md` under "Made
   from it" when it has one. Then `design-update-state`.

Not here: a tile atlas (make the ground as whole pieces), a cutout character of separate
parts, and art for a 3D game (`assets-gen-3d-model`).
