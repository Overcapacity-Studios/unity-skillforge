---
name: unity-concept-turnaround
description: Make a turnaround sheet (front, side and back of one approved character, creature or prop) from its concept picture, cut it into single views, and record it in art/concept/INDEX.md. Use before a 3D model of a subject, when it turns or is seen from behind, or when asked for a model sheet.
metadata:
  version: 0.1.0
---

# Concept turnaround

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

A concept picture shows a subject once, from one angle. Everything made of it later (a sprite
facing the other way, a 3D model, an animation) has to guess what the picture does not show, and
every guess drifts. A **turnaround sheet** settles those guesses once: the same subject, front,
side and back, in a neutral pose and flat light, made **from the approved concept** so it is the
same design. A 3D model made from three views agrees with the concept far better than one made
from the concept alone.

## When to use

- A subject's concept is approved and it will be a 3D model, turn to face the camera, or be seen
  from behind.
- The user asks for "a turnaround", "a model sheet", "front, side and back", or views of a
  character.
- Before asking for a 3D model of a subject (`assets-gen-3d-model`).

Not for: a 2D game seen only from one side (it needs no back view), or a subject with no approved
concept yet (that is `assets-art-style-lock`, "Concept lock").

## Inputs needed

- **The approved concept.** It is on a line of `art/concept/INDEX.md` (the format is below) and
  the user chose or approved it. Never make a turnaround of a picture the user has not approved: a
  sheet of the wrong design is worse than none, because everything after it agrees with it.
- `design/art-bible.md`: the style prompt (hard rule 8). The turnaround is production art.
- **A way to make the picture.** Anticrunch's `generate_image` tool, which takes `subject` and adds
  the concept as a reference. Without it, any image model the session really has, given the
  concept picture as its reference. Without either, say so and write the prompt into
  `art/concept/<name>-turnaround.PROMPT.md` for a later run.

## Steps

1. Read `design/STATE.md`, `design/INDEX.md`, the subject's line of `art/concept/INDEX.md`, and the
   style prompt in `design/art-bible.md`.
2. **Make the sheet**: one picture, three views side by side, so the views agree with each other,
   which three separate pictures do not. With `generate_image`:

   | Field | Value |
   | --- | --- |
   | `subject` | the subject's name on its index line: its concept is passed as the reference |
   | `path` | `art/concept/<name>-turnaround.png` |
   | `size` | `wide` |
   | `transparent` | `true` |
   | `quality` | `high`: this picture is copied by everything made later |
   | `prompt` | the prompt below, then `The subject:` and its description from the index line, then the bible's style prompt |

   The prompt, word for word (Anticrunch's two-audiences phase 2 measures it; keep it until its
   write-up says otherwise):

   > A turnaround sheet of exactly this subject, the same design, proportions, colours and details
   > as the reference picture. Three views side by side in one row, left to right: the front view
   > facing the viewer; the side view, turned so the subject faces the right edge of the picture
   > and its left side faces the viewer; the back view. Neutral pose, flat even light,
   > orthographic, every view the same height and on the same baseline, wide empty gaps between
   > the views, no labels, no text, transparent background.

3. **Look at it** beside the concept, view by view. Make it once more when a view is missing,
   there are more than three, two touch (the gaps are what lets it be cut), the design changed
   (a colour, a part added or lost, other proportions), the pose is not neutral, or a view is
   cut off. A sheet that is only less pretty than the concept is kept: it is a reference, not
   art. Two tries; if the second also fails, keep the better one, say what is wrong with it, and
   do not record it as the turnaround.
4. **Cut it into views**, by where something is drawn, with Anticrunch's cut check (below). It
   writes `art/concept/<name>-views/front.png`, `left.png` and `back.png`, each trimmed to the
   drawing. Fewer drawings found than views means two views touch: make the sheet again rather
   than cutting it by hand. `art/concept/` is outside `Assets/`, so Unity never imports these.
5. **Record it.** On the subject's line of `art/concept/INDEX.md`, add `Turnaround:` and the
   sheet's path in backticks, before "Made from it". Anticrunch reads the line when a 3D model of
   the subject is asked for, and takes the views from `<name>-views/` beside the sheet. A sheet
   that is not cut gives a model made from the concept alone.
6. Hand off with `design-update-state`.

### The concept index

`art/concept/INDEX.md` lists every subject with an approved concept, one line each, so that every
picture made of it later is given its concept as a reference. Anticrunch reads this format; keep
it:

```markdown
# Concepts

- **Fox knight**: `art/concept/fox-knight.png`. The player: a small fox in a teal cloak. Turnaround: `art/concept/fox-knight-turnaround.png`. Made from it: `Assets/_Project/Art/Sprites/Player/fox-knight.png`
- **Thorn beetle**: `art/concept/thorn-beetle.png`. The first enemy. Made from it: `Assets/_Project/Art/Sprites/Enemies/beetle.png`
```

A list item; the name in bold, then `:`; the concept's path in backticks; what it is; optionally
`Turnaround:` and its path; then `Made from it:` and the paths of what was made with it.
`assets-art-style-lock` writes a line when a concept is approved; whoever makes an asset of a
subject adds it under "Made from it".

## Unity CLI commands used

```bash
unity test . --mode EditMode --filter Anticrunch.Checks.CutSheet --output Logs/anticrunch-cut.xml -- -anticrunchCut art/concept/<name>-turnaround.png
unity test . --mode EditMode --filter Anticrunch.Checks.CutSheet --output Logs/anticrunch-cut.xml -- -anticrunchCut art/concept/<name>-turnaround.png -anticrunchNames front,left,back,right
```

Run from the project folder. The check is one of Anticrunch's, in `Assets/Anticrunch/Editor/`,
which an Anticrunch plan step copies in (`work-plan`). In a game without it, copy the `work-plan`
skill's `unity/Anticrunch/` folder to `Assets/Anticrunch/` word for word first. Exit codes: `0`
cut, `8` failed (the reason is in the report in `Logs/`), `6` no verdict (a compile error, no
licence, or the project open in a running Editor: never close the user's Editor, say so and
stop). See `PACK/references/unity-cli.md`.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status and dimension | `design/STATE.md` |
| Design map | `design/INDEX.md` |
| The approved concepts | `art/concept/INDEX.md` |
| The style prompt | `design/art-bible.md` |
| The sheet this skill makes | `art/concept/<name>-turnaround.png` |
| The views it cuts | `art/concept/<name>-views/` |
| The cut's report, when it fails | `Logs/anticrunch-cut.xml` |

## Done checklist

- [ ] The concept was approved and on its line of `art/concept/INDEX.md` before the sheet.
- [ ] One picture, three views, made from the concept with the prompt word for word.
- [ ] The sheet was compared with the concept view by view; a failed sheet was not recorded.
- [ ] The views were cut by the check, not by hand, into `art/concept/<name>-views/`.
- [ ] The subject's line has `Turnaround:` and the sheet's path, before "Made from it".
- [ ] No picture was put under `Assets/`; the user's Editor was not closed.

## Common mistakes

- A turnaround of a concept the user never approved.
- Three separate pictures instead of one sheet, so the views disagree.
- An action pose, which hides the silhouette a model is built from.
- Cutting by hand when two views touch, instead of making the sheet again.
- Saving the sheet under `Assets/`, so Unity imports a reference as a texture.
- Forgetting the `Turnaround:` line, so a 3D model is made from the concept alone.
