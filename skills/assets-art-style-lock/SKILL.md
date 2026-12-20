---
name: assets-art-style-lock
description: Create or read the art bible that locks a project's visual style - reference images, a reusable style prompt, palette and per-dimension asset specs. Use before generating, buying or importing any asset. Every asset request must quote this file, and an unlocked style blocks asset work.
metadata:
  version: 0.3.0
---

# Art style lock

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

## When to use

- Before the first asset of a project is generated, bought or imported.
- Any asset request where `design/art-bible.md` is missing or still has placeholder fields.
- The art has drifted: new assets do not look like older ones.
- An Anticrunch pipeline's look step starts: follow [In an Anticrunch look step](references/look-step.md)
  instead of the steps below.

**This is a gate.** `assets-gen-2d-sprite`, `assets-gen-3d-model` and `assets-import-pipeline` all
refuse to proceed on an unlocked style, because an unlocked style means every asset is a different
guess and the set has to be regenerated.

## The prototype exception

**A gameplay prototype does not need a locked art bible.** Blocking a test of whether a mechanic
works on a decision about how the game looks is backwards — and locking a style before the loop is
proven often means locking the wrong one.

| Allowed with no lock | Still gated on a 🟢 lock |
| --- | --- |
| Unity primitives — cube, capsule, sphere, plane | Any generated sprite, texture or model |
| The built-in default material, and flat-colour materials | Any purchased or downloaded production asset |
| Untextured blockout geometry | Final UI art, fonts and icons |
| Debug gizmos, lines and on-screen value readouts | Anything that will ship |
| Unstyled UI labels and buttons | |

Conditions, all of them:

- They live in `Assets/_Project/Prototype/` with a `PH_` prefix
  (`PACK/rules/folder-conventions.md`).
- They are listed in the prototype's `design/prototype-*.md`, which is what makes them findable
  later.
- **A placeholder never becomes production art by being renamed.** Replacing it means generating or
  importing a real asset against this file.
- The moment production art is wanted, this skill runs first. Do not generate "just one" sprite
  against an unlocked style — that one sprite becomes the de-facto style, chosen by accident.

## Inputs needed

- At least one **reference image**. A style cannot be locked with adjectives alone — "stylised
  fantasy" produces a different result every time it is read.
- The project dimension from `design/STATE.md`, which decides whether the 2D or 3D spec block must
  be filled.
- The pitch's mood and audience from `design/pitch.md`.

## Steps

1. Read `design/STATE.md`, `design/INDEX.md` and `design/pitch.md`.
2. If `design/art-bible.md` does not exist, copy
   `PACK/templates/game-design/art-bible.md` to `design/art-bible.md` and add a row for it in
   `design/INDEX.md`.
3. Collect reference images into `art-source/reference/` at the **repo root, outside `Assets/`** so
   Unity never imports them (`PACK/rules/folder-conventions.md`). Fill the reference table with at
   least a primary reference, and ideally a palette reference and a negative reference.
4. Write the **style prompt**: one paragraph, subject-neutral, covering medium, rendering, line
   treatment, shading model, colour character, detail level, lighting direction and mood. It must be
   reusable verbatim for any subject. If it mentions a specific subject, it is not a style prompt.
5. Write the **negative prompt**: what must never appear. Include the practical ones — watermark,
   text, extra limbs, busy background — plus the stylistic opposites of the chosen look.
6. Fill the palette table with hex values and a stated role for each. Reserve the accent colour for
   the player and interactables; a decorative accent destroys readability. Author hex as sRGB; the
   project renders in Linear (`PACK/references/urp-settings.md`).
7. Fill the spec block for the project dimension — and leave the other one empty rather than
   guessing:
   - **2D / 2.5D sprites:** PPU (one value project-wide), sprite resolutions, pivot, filter mode,
     compression, outline, animation frame rate. These feed `2d-sprite-import` directly.
   - **3D:** scale (1 unit = 1 metre), up axis and forward, poly budgets, LOD levels, texture
     resolutions, material type, rig type. These feed `assets-import-pipeline`.
8. Write the audio character line, which `assets-audio-sfx` reads.
9. Set up the **Licensing and provenance** table. Every asset added to the project gets a row with
   source, licence, whether commercial use is confirmed, and the date. This table is the record that
   the project can legally ship — see `docs/ASSETS.md` for per-provider caveats.
10. Set the status to 🟢 locked **only** when there is at least one reference image, a subject-neutral
    style prompt, a negative prompt, a filled palette, and the spec block for the project's
    dimension. Otherwise leave it 🔴 and say what is missing.
11. Note the lock in `design/STATE.md` via `design-update-state`. Changing the style prompt later is
    a style change: bump the date and say so, because existing assets will no longer match.

## In an Anticrunch look step

Anticrunch's `game-mvp` pipeline runs this skill as one step, between the scope and the plan:
at most three questions, five pictures of one moment of play in five directions, written to
`design/concepts/a.png` to `e.png`, and the bible with all five as candidates, **not locked**.
The gate shows the pictures and the user answers with a letter; the plan step (`work-plan`)
writes the choice into the bible and locks it. Follow
[the look step](references/look-step.md), every step of it.

### The Look Spec: the locked look as entries

Once the user has chosen and the bible is 🟢, the same session (in a pipeline, the plan step) writes
`design/LOOK.json`: one entry for each character, creature, prop and place, and for the palette,
light and screens they share, each with an id, its key details and its pictures. Anticrunch gives it
to every session that builds or reviews, and passes no plan while an entry has no item. Follow
[the Look Spec](references/look-spec.md). Never write it while the bible is 🔴.

### Concept lock: one canonical picture per subject

Art cannot match a concept exactly; what keeps it close is passing the concept as a reference on
**every** picture of that subject. So each character, creature or prop the user approves gets one
canonical picture in `art/concept/` (at the repo root, outside `Assets/`), listed in
`art/concept/INDEX.md` in the format `unity-concept-turnaround` gives, and every later picture names it.

- **A picture the user gave** ("make the hero look like this") is the concept unless they say it
  is only a mood. With Anticrunch's `generate_image`, pass the path you were given in `references`
  with `subject` set to the subject's name: Anticrunch keeps a copy in `art/concept/` and says
  where; use that path from then on. Otherwise copy it to `art/concept/<name>.png` yourself.
- **A picture agreed in the chat** (a character sheet, a creature design) is copied to
  `art/concept/<name>.png`.
- **Write its line** in `art/concept/INDEX.md` as soon as it is approved. Only approved concepts
  go there: the index is what everything later agrees with.
- **Every later picture of a subject** passes its concept as a reference (`subject: <name>` with
  `generate_image`). Say so in the asset's spec, so a fresh session does too.
- **A subject seen from several sides** (a 3D model, a character that turns) gets a turnaround
  next: `unity-concept-turnaround`.

## Unity CLI commands used

None. This skill writes design documents only and does not touch the Unity Editor. If you need to
check the project's current colour space or PPU to fill the spec block, read it back:

```bash
unity status                   # confirm an Editor is reachable
unity list                     # Editor-registered tools and their parameter schemas
```

See `PACK/references/unity-cli.md`.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status and dimension | `design/STATE.md` |
| Design map | `design/INDEX.md` |
| Mood, audience, pillars | `design/pitch.md` |
| The file being created | `design/art-bible.md` |
| Approved concepts of subjects | `art/concept/INDEX.md` |
| The look step's five pictures | `design/concepts/a.png` to `e.png` |
| The locked look as entries | `design/LOOK.json` ([form](references/look-spec.md)) |
| Template to copy | `PACK/templates/game-design/art-bible.md` |
| Where reference images and placeholders go | `PACK/rules/folder-conventions.md` |
| What a prototype is allowed to use instead | the `design-prototype-plan` skill |
| Colour space and material types | `PACK/references/urp-settings.md` |
| Provider licensing caveats | `PACK/references/asset-licensing.md` |

## Done checklist

- [ ] `design/art-bible.md` exists and has a row in `design/INDEX.md`.
- [ ] At least one reference image, stored in `art-source/reference/` outside `Assets/`.
- [ ] The style prompt is subject-neutral and reusable verbatim.
- [ ] A negative prompt exists.
- [ ] The palette table has hex values and a stated role for each, with the accent reserved.
- [ ] The spec block for the project's dimension is complete; the other is left empty.
- [ ] One project-wide PPU is stated (2D / 2.5D projects).
- [ ] The audio character line is filled.
- [ ] The licensing and provenance table exists.
- [ ] Status is 🟢 only if every item above holds; otherwise what is missing is stated.
- [ ] If this was a prototype request, the placeholder exception was used instead of a rushed lock.
- [ ] Every approved subject concept is in `art/concept/` with its line in `art/concept/INDEX.md`.
- [ ] In an Anticrunch pipeline, after the user's choice: `design/LOOK.json` has an entry for everything
      the player sees, each pointing at pictures that are there.
- [ ] In an Anticrunch look step: five pictures of the same moment, the candidates table, status
      still 🔴, and a reply that ends with the five letters and the recommendation.

## Common mistakes

- Locking the style with adjectives and no reference image, so every generation is a new guess.
- A style prompt that names a subject, making it unusable for the next asset.
- No negative prompt, so watermarks, text and busy backgrounds keep appearing.
- Per-sprite PPU instead of one project value, so nothing is the right relative size.
- Leaving spec fields as placeholders and generating anyway — the set then has to be redone.
- Using the accent colour decoratively, so the player can no longer be picked out at a glance.
- Filling in both the 2D and 3D blocks for a project that is one or the other, leaving later agents
  unsure which applies.
- Changing the style prompt without saying so, so old and new assets quietly stop matching.
- Skipping the licensing table, leaving the project unable to prove it can ship commercially.
- Blocking a prototype on a style lock it does not need, which delays the test that matters.
- Rushing a lock so one prototype asset can be generated, so the whole game's look is decided by a
  placeholder nobody was thinking about.
- Letting a `PH_` placeholder survive into the shipped build because it was never recorded.
- Locking the bible in an Anticrunch look step. The user chooses at the gate, after the session
  has ended.
