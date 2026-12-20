# Cutting the game into items

Part of the `work-plan` skill: its step 5 in full, and its step 2 (the look).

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
levels, and each screen: title, pause, settings, game over, win. The HUD is an item. Putting a thing into
the levels it appears in is its own item when the thing and the levels are built apart.
When your brief lists the kind `ui`, every screen and the HUD is a `ui` item, as
[Screens and the HUD](#screens-and-the-hud) says; otherwise they are `code` items.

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
  "reqs": ["R-001"],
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
| `reqs` | The ids of the contract the item makes true: requirements (`R-001`) and screens (`STATE-title`). Left out when it makes none. |
| `look` | The ids of the Look Spec it makes (`LOOK-CHAR-hero`). Left out when it makes none. |
| `assets` | On every `art` and `audio` item: the files it is to have made, each `{ "id", "kind", "path" }`, or `[]`. |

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

## What an item makes

Your brief has a section **"What each item makes"**, with the contract's must-haves and the form
of the Look Spec. Anticrunch holds the plan to both, and sends it back once with everything that is
missing:

- **`reqs`**: every must-have requirement and every screen of `design/CONTRACT.json` is named by
  at least one item. The item that names one is the item whose acceptance lines prove it: take the
  requirement's own `accept` lines into them. An item that only clears the way (a project setup, an
  integration) names none.
- **`look`**: every entry of `design/LOOK.json` is named by at least one item, the one that puts
  the finished thing on the screen. The item that makes a placeholder does not make the look.
- **`assets`**: each file an art or sound item is to have made, before it is made. `id` is lower-case
  letters, digits and dashes and says what the thing is, as the placeholder it replaces is called
  (`reactor-core`); `kind` is `image`, `sound`, `music`, `pack` (a
  folder of a free pack) or `other`; `path` is where the
  generator writes the file. Anticrunch lists them in `.anticrunch/assets.json`, and the build report
  says which were made, what each cost and which never were. Never write that file yourself. An
  asset that is made again keeps its id and its path.

Never bend what was agreed to fit the plan: an id is not given to an item that does not make it,
and no entry is taken out of the Look Spec.

## Record the look first

The look step left `design/art-bible.md` 🔴 with a table **Look candidates**, and the user's
answer to "Which look?" is a letter in your context. You are the first session after the
choice:

- Under **Look candidates**: "Chosen: <letter>, <name>, by the user, <date>".
- **Reference images**: the primary reference is that candidate's picture,
  `design/concepts/<letter>.png`, where it is.
- **Style prompt** and **Negative prompt**: that candidate's, copied from the table word for
  word.
- **Palette**: five colours read from the chosen picture, each with its role; the accent is the
  player's.
- **2D specifications**: complete what the look step left open (filter mode and compression:
  Point and None for a pixel look, Bilinear otherwise; the outline). One pixels per unit for
  the whole project: the first item's spec names the same number.
- Set the status to 🟢 locked and the date, and record one entry with `design-decision-log`:
  the look chosen, the four alternatives, and that the user chose it from pictures.
- Write the **Look Spec**, `design/LOOK.json`: the approved look as entries, one for each character,
  creature, prop and place the player sees, and for the palette, the light and the screens they
  share. Its form and what gets an entry are in `assets-art-style-lock`
  (`references/look-spec.md`). Every entry needs an item that makes it, every later session is given
  the file, and only you may change it. Add a row for it to `design/INDEX.md`.

Change nothing else in the bible. If it is 🔴 with candidates and there is no answer to "Which
look?" in your context, say so in your reply, write the recommended candidate's prompts in as
above, leave the status 🔴, and plan the art items anyway: their builders stop at the gate of
`assets-gen-2d-sprite` until the user has chosen.

## Screens and the HUD

With the kind `ui`, each screen the contract lists (`STATE-title`, `STATE-pause`,
`STATE-settings`, `STATE-fail`, `STATE-win`; `STATE-retry` is the lose screen's way back to play)
and the HUD is a `ui` item, named by those ids in its `reqs`. Its builder follows `core-ui-toolkit`
in an Anticrunch run (`references/anticrunch-ui.md`): a UI Toolkit document whose root element has
the state's name (`pause-screen`), never IMGUI, held to the Look Spec's `LOOK-UI-style`, and the
steps that reach it added to the play-through `Assets/_Project/States/playthrough.json`. Say both
in its acceptance lines. The first `ui` item writes that file; the code item that makes the game
lost or won adds a static method the play-through can call to lose or win on cue. Anticrunch
photographs each `ui` item at 1920 x 1080 and 1280 x 720 for `ui-review`, and once the build has
ended plays the whole flow (title, play, pause, settings, lose, retry, win) in its states check.

## Art and sound items

Plan these only when your brief lists the kinds `art` and `audio`, and art only when the bible
has a look. They are a milestone of their own, **`look-and-sound`**, after `core-loop` and
`levels` and before `finish`, so that the last integration item plays the game as the user will
see and hear it. An art item must not change a level's layout.

An `art` item's builder generates pictures with a tool that costs money for each one, cuts them
to the game's sizes, and puts them into the game in place of a `PH_` placeholder. An `audio`
item's builder does the same for sounds. Each such item:

- **makes one thing or one family**: the player; one enemy; the ground and its platforms; the
  background; the pickups; the interface pieces; the game's sound effects; the music. A
  complete small game is 5 to 10 art items and 2 or 3 audio items, not one per sprite.
- **names what it makes**: its entries of the Look Spec in `look`, and in `assets` each file it is to
  have made (`{ "id": "player", "kind": "image", "path": "art-source/generated/player.png" }`).
- **names the placeholder it replaces**, by GameObject, prefab and scene, with the size it is
  drawn at: "replaces the `PH_Player` sprite of `Assets/_Project/Prefabs/Player.prefab`, a
  0.9 x 1.4 unit rectangle #e8693a; the character stands 1.4 units tall, 45 px at 32 pixels
  per unit". The size is the game's, from the earlier item, never the picture's.
- **says what the thing is in the game's own terms**, from `GAME.md`: who the character is, what
  the enemy does, which states it has to show (idle, walk, jump; nothing the code does not
  have). Do not write a prompt and do not describe a style: the builder takes the style prompt
  from the bible.
- **says which method**, when it matters: a character that only stands is one picture; one that
  walks is a sheet of four frames in one picture (`-anticrunchGrid 4x1`); a background is one
  whole picture at the camera's size; the ground is one picture per piece, not a tile atlas
  (the tools here cut no atlas).
- **changes nothing about how the game plays**: "the colliders, sizes and speeds are as they
  were" is an acceptance line of every art item.
- **has `after`** naming the item that made the placeholder, and nothing else. Do not chain
  an art item on the art item before it: an item set aside takes every item that names it in
  `after` with it, and one difficult picture then leaves the whole game on placeholders. The
  builder finds its neighbours in the bible's provenance table without being told.

Order the art so that what sets the look comes first: the player, then the ground it stands
on, then what stands beside them, then the background, then interface pieces.

Acceptance lines for art are about what a picture of the running game shows: "The player is no
longer a rectangle: a character with a head, a body and legs stands on the ground", "Its feet
touch the top of the ground in every picture", "The legs are in a different pose in the second
picture than in the first", "The enemy is clearly not part of the background: it can be found
at a glance", and one that can be read: "`Assets/_Project/Art/Sprites/Player/` passes the
sprite check at the project's pixels per unit". Not "it looks good", and not "it matches the
bible": the reviewer holds every asset to the bible without being told.

An `audio` item's spec lists each sound by what happens in the game (the jump, a hit, a pickup,
winning a level) and where it is played from (which script, on which event, which prefab holds
the `AudioSource`), and for music the mood, the tempo in beats a minute and the length of the
loop in bars, from `GAME.md`. Nobody in the run can hear, so its acceptance lines are what can
be measured and read: "`Assets/_Project/Audio/SFX/Jump.wav` exists, is mono and shorter than
0.6 s", "`audio/AUDIO.md` has a row for each of the four sounds", "`Assets/_Project/Audio/`
passes the sound check: every sound is referenced by an object of the game", "The music's
`AudioSource` has `loop` set".
