# Cutting the game into items

Part of the `work-plan` skill: its Step 2 in full.

## The size of an item

One item is what one session builds and proves in one go: one system, one screen, one level,
one enemy. "The player runs and jumps" is an item. "Combat" is three. "Add a field" is none.
The test: can you write three to six acceptance lines that a person could check from three
pictures and a twenty-second run? If you need fifteen lines, it is several items. If you can
only write "it works", you do not know what the item is yet.

A complete small game is usually **15 to 40 items**. Anticrunch takes at most 80.

## The order

Items are built in file order, one at a time. Order them so that the game runs after every
single one, and so that the expensive mistakes are found first.

**Milestone 1, `core-loop`: the game is playable on `PH_` placeholders.** Nothing else is
planned before this, and nothing in it waits for art.

1. **The first item sets the project up**: the first scene, in the build's scene list at
   index 0, under `Assets/_Project/Scenes/`; the camera (orthographic for 2D, per the
   **Dimension** in `design/STATE.md`); the Game view and Player resolution; and the input
   actions file with every action the game will ever use, by name (`Move`, `Jump`, `Shoot`,
   `Pause`), each with a keyboard binding, set as the project-wide actions (`core-input-setup`).
   Name the actions in its spec and reuse those exact names in every later item: builders,
   the play check and the capture all press by them.
2. The player and how it moves.
3. The main verb beyond movement, if there is one.
4. One of what opposes the player: one enemy, one hazard.
5. How a level is won. How it is lost. What happens then (restart, next level).
6. **An integration item** that plays the loop from start to win and from start to lose, and
   fixes what does not join up.

**Milestone 2, `levels`: all of the game.** Each level is an item of its own, a scene of its
own added to the scene list. So is each further enemy or hazard, the progression between
levels, and each screen: title, pause, game over, win. The HUD is an item. Putting a thing into
the levels it appears in is its own item when the thing and the levels are built apart.

**Milestone 3, `finish`:** what makes it a whole: the full run from the title screen through
every level to the end screen as one integration item, then the game's own rough edges (a
restart that keeps state, a pause that leaks input).

A title screen comes first in the scene list once it exists: the play check presses Enter
and then Space to get past it, so a title screen must start the game on one of them.

## What an item says

```json
{
  "id": "player-move",
  "title": "The player runs and jumps",
  "kind": "code",
  "milestone": "core-loop",
  "after": ["project-setup"],
  "spec": "Add the player to Assets/_Project/Scenes/Main.unity as a GameObject named Player with a Rigidbody2D, a BoxCollider2D and a script Assets/_Project/Scripts/Player/PlayerMotor.cs. It moves left and right with the Move action at 7 units/s and jumps with Jump, about three tiles high (a tile is 1 unit), with gravity pulling it back to the Ground that project-setup made. Draw it as a PH_Player sprite, a 0.9 x 1.4 unit rectangle, colour #e8693a: placeholder art, a later item replaces it. Not in this item: enemies, a camera that follows, any animation.",
  "accept": [
    "An orange #e8693a rectangle stands on the ground in the first picture",
    "The rectangle is further right in a later picture than in the first: Move moves it",
    "The play check passes: the first scene plays for 20 s with no error",
    "Releasing every key leaves the player standing still on the ground"
  ]
}
```

| Field | Rule (Anticrunch refuses the whole file on any breach) |
|---|---|
| `id` | Lower-case letters, digits and dashes. Unique. Not starting with `playtest-`. It names the item's folder, so keep it short. |
| `title` | What exists when the item is done. At most 120 characters. |
| `kind` | One of the kinds your brief lists. |
| `spec` | What to build, in plain words. At most 4,000 characters. |
| `accept` | At least one line, each at most 500 characters. |
| `after` | Optional. Ids of **earlier** items this one builds on. |
| `milestone` | Optional short name. |

**The spec** is everything the builder knows about this item beyond the state files. Say what
to build, in which scene and under which GameObject, prefab and script names (under
`Assets/_Project/`), with which input actions, with which numbers where the feel depends on
them (speeds, sizes, counts), what the placeholder looks like (a `PH_` primitive or sprite, a
size, one colour per role, the same colour for the same role in every item), and what is
**not** in this item. Values a designer tunes go in a ScriptableObject or a serialized field,
not a constant (`core-scriptable-object-data`). If the result is not seen in the first scene,
say which scene shows it, so that the builder writes `capture.json` for it.

**The acceptance lines** are what the reviewer holds the result to, and all it holds it to.
Each line must be checkable from a picture, from the run, or from the files:

- Good: "Three platforms are visible above the ground", "The score label reads 0 at the
  start", "Touching the spike reloads the level: the player is back at the start position in
  a later picture", "`Assets/_Project/Scenes/Level2.unity` exists, is in the scene list, and
  is loaded after level 1 is won".
- Useless: "The jump feels good", "The code is clean", "It works". A reviewer can only guess
  at these, and a guess either passes everything or nothing.

**`after`** is for a real dependency: this item cannot be built without that one. Anticrunch
sets an item aside when a reviewer does not pass it in its rounds, and every item that names
it in `after` goes with it. So do not chain everything to everything: an item that only comes
later in the order needs no `after`.

## Art and sound items

Plan these only when your brief lists the kinds `art` and `audio`. This pipeline lists neither
yet: its game is built and played on placeholders, and the look comes in a later version of
it. Say so in your reply when `GAME.md` asks for art or sound.
