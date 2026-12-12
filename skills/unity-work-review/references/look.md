# The look

Part of the `unity-work-review` skill.

When your brief has a section **The look**, the game has concepts the user approved
(`art/concept/INDEX.md`, one picture per character, creature or prop) and, often, a file that
says how the game looks (`design/art-bible.md`). Then you also judge whether what this item
made looks like them. Anticrunch lists every subject, those the item names or made first, and
shows those first ones beside the pictures.

1. Open the concept picture of every subject that is on screen in the pictures, and the look
   the bible records as chosen (its approved concept picture and its style line).
2. Compare only what this item made or changed to look like something: colour, shape,
   proportion, a part missing or added, a style that does not belong (a black outline among
   plum ones, a photo-real sword in a flat game). A `PH_` placeholder (a Unity primitive with
   a flat material) that the plan says a later item replaces is a placeholder, not a
   mismatch, and so is what the item did not touch.
3. Each mismatch a player would notice makes the verdict `rework`, and goes into `mismatches`
   with the picture you saw it in, so the builder can open it:

   ```json
   "mismatches": [
     {
       "picture": ".anticrunch/work/hero-art/shots/shot-2.png",
       "against": "art/concept/hero.png",
       "what": "The cloak is blue; the concept has it red, to the knee. Recolour the cloak frames, leave the body."
     }
   ]
   ```

   `picture` is a path the brief listed (or a frame of it), `against` the concept or the bible
   it differs from, `what` the difference and what it should be. A mismatch you cannot point
   at in a picture is not one: say in the notes what would have shown it.

A difference too small for a player to notice at the size the game draws it is not a finding.
Faithful is the promise, not identical: a sprite or a model in the game is the concept
simplified to the size it is seen at, and that is right.
