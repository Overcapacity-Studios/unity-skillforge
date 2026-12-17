# The Look Spec

Part of the `assets-art-style-lock` skill. Written by the first session after the look gate, as soon
as it has locked the bible on the user's choice: in an Anticrunch pipeline that is the plan step
(`work-plan`). **This has not run in an Anticrunch run yet** (hard rule 10).

The bible says how the whole game looks, in prose. The Look Spec says the same as a list of
**entries**, each of which can be planned, built and judged by itself. Anticrunch gives the file and
its pictures to every session that builds or reviews, and no plan passes while an entry has no item.
At the end a reviewer of the whole game gives each entry one verdict.

It is `design/LOOK.json`:

```json
{
  "entries": [
    {
      "id": "LOOK-CHAR-hero",
      "kind": "character",
      "spec": "The player: a small fox child in a teal hooded cloak with a brass clasp, holding an amber lantern. Big head, small feet.",
      "refs": ["art/concept/hero.png"],
      "reqs": ["R-001"]
    },
    {
      "id": "LOOK-ENV-yard",
      "kind": "environment",
      "spec": "A yard at dusk: cobbles with moss between them, a plank fence, one warm lamp. Every surface is painted; none is one flat colour.",
      "refs": ["design/concepts/b.png"],
      "reqs": ["R-002"]
    }
  ]
}
```

| Field | Rule (Anticrunch refuses the whole file on any breach) |
| --- | --- |
| `id` | `LOOK-<KIND>-<name>`: capitals, then lower-case letters, digits and dashes. Once, and for good: an entry keeps its id when its words change, and is never taken out to make a plan pass. |
| `kind` | `character` (CHAR), `creature` (CREATURE), `prop` (PROP), `environment` (ENV), `palette` (PALETTE), `shape` (SHAPE), `material` (MAT), `lighting` (LIGHT), `camera` (CAMERA) or `ui` (UI); in brackets, the word its ids start with. |
| `spec` | What it must look like, at most 1,200 characters. |
| `refs` | Its concept pictures: paths in the project of pictures that are there, at most 8. May be empty. |
| `reqs` | The requirements of the contract (`design/CONTRACT.json`) it is the look of. May be empty. |

There are no other fields, and at least one entry.

## What gets an entry

- Every character, creature and prop the player sees and the scope names: one entry each, or one for
  a family that is told apart by nothing but size or colour.
- Every place of play: one entry for each that looks unlike the others.
- What they share: `palette` (the colours and what each is for), `lighting`, and `material` or
  `shape` where the chosen look has a rule for them. `camera` when the look depends on it.
- The screens: `ui` for the HUD, and one for the title and the menus.

Ten to twenty entries are usual for a small game. Nothing that the scope cut has one.

## How to write one

- **Name the three to five details that make it this thing** and not another of its kind: "a striped
  hull, a raised bow, rope over the side, two worn oars", not "a nice boat". Those are what a
  reviewer looks for in a picture of the game, so each must be something that can be seen at the
  size the game shows it.
- Say how it is drawn only where it differs from the bible's style prompt.
- **Point at pictures that are there.** A subject with a canonical picture in `art/concept/` points at
  that. Before there are any, a place, the palette and the light point at the picture the user chose
  at the look gate (`design/concepts/<letter>.png`). Never point at a candidate the user did not choose.
- Write what was approved, not what will be easy to build.

## When the look changes

The user asks for another look of something: change the `spec` of its entry, and its `refs`, keep the
`id`, and plan an item that makes it so. Something new gets a new entry and an item. Only the
planning step writes this file: Anticrunch sends back an item that changes it.
