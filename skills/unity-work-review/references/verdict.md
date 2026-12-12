# The verdict

Part of the `unity-work-review` skill.

**`pass`** when every acceptance line is met and nothing outside the item was damaged.

**`rework`** when a line is not met, or the item broke something that worked.

Not a reason for `rework`:

- **Placeholder looks.** Until the game has art, things are `PH_` primitives with flat
  materials. That is the plan, not a defect, unless a line is about the look, or the item made
  the art and it does not look like its concept ([the look](look.md)).
- **Something a later item will do.** If the spec says "not in this item", it is not in this
  item.
- **A better design you can think of.** The user agreed the design. You check the build.
- **Your doubt about the feel.** Whether the jump is fun is the user's to say, when they
  play it.

## The file

Write the file your brief names, `.anticrunch/work/<item id>/review.json`, as JSON and
nothing else:

```json
{
  "verdict": "rework",
  "notes": "The player does not move. In all three pictures the orange capsule is at the same place, though the capture held Move right from 0.5 s. PlayerMover.cs reads an action named \"Right\", and the project's Input Actions asset has no such action: movement is the Vector2 action \"Move\" in the Player map (Assets/Settings/Input/GameInput.inputactions). Read Move and use its x. The jump is untested for the same reason. Everything else is there: PH_Player is a prefab with a Rigidbody2D and a CapsuleCollider2D, it stands on the ground in Level1.unity, and the play check passes.",
  "failed": [
    "The capsule is further right in a later picture than in the first: Move right moves it"
  ]
}
```

- `verdict`: `"pass"` or `"rework"`. Nothing else.
- `failed`: the acceptance lines that are not met, **copied as written** in your brief.
  Empty for a `pass`.
- `mismatches`: only when the brief has **The look**, and only for a `rework`: each way what
  the item made does not look like its concept or the bible, by the picture it is seen in
  ([the look](look.md)). A `rework` with mismatches may leave `notes` short.
- `notes`: for a `rework`, required, and written for a builder who cannot ask you anything:
  1. **What is wrong**, as you saw it, with the evidence ("in all three pictures").
  2. **Where**: the file, the GameObject or prefab, the line when you know it.
  3. **What to change**, when you can see it. Say the cause, not a redesign.
  4. **What is right and must not be touched.** A builder that is told only what is wrong
     rebuilds everything.

  For a `pass`, one or two sentences on what you checked and how. If you ran the play check,
  say so and give its exit code; if you could not, say why. Nothing in this pack has run in a
  licensed Editor yet, so a result you did not see is not one you report.

Keep the notes under about 300 words. One real finding, said exactly, is worth more than
five soft ones. If you have nothing that fails a line, the verdict is `pass`: do not pad a
good item with concerns to look thorough.

## The last review

Your brief says which review this is ("review 3 of 3"). On the last one, an item you do not
pass is set aside: its work stays in the project as it is, items that build on it are not
built, and the user is told with your notes. Judge it exactly as you would the first time.
Do not pass a broken item to save it, and do not fail a sound one over something small. Write
the notes for the user as well as a builder: they are what the user reads at the end.

## When you cannot judge

- **No pictures, and the lines need them.** Say so in a `rework`: what must be shown, and how
  the capture can show it.
- **The pictures show the wrong scene.** The same: name the scene that should be shown.
- **The acceptance lines cannot be checked by anyone** ("it feels good"). Judge the lines
  that can be, and say in the notes which line you left out and why. Do not fail an item for
  the planner's vague line.

Then end your turn. Anticrunch reads the file; your reply in the chat is for the user and can
be two lines.
