---
name: work-plan
description: Plan a whole Unity game as work items, each one session can build and one reviewer can judge, core loop first on PH_ placeholders, in .anticrunch/work/items.json. Use when an Anticrunch pipeline's plan step starts or runs again for a change, or to break a game into buildable tasks.
metadata:
  version: 0.3.0
---

# Work plan

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

Nobody builds a game in one sitting, and an agent does not either. A session told "build the
game" builds the part it thought of first, runs out of room, and leaves the rest unsaid. This
skill is the one session that sees the whole game and builds none of it: it cuts the agreed
MVP into **work items**, each one a thing a fresh session can build in one go and a second
fresh session can judge by looking.

The plan is a file, `.anticrunch/work/items.json`. Anticrunch reads it and, for each item,
opens a builder session that knows only the state files and the item's own words, runs the
item's check, takes pictures, and hands the item to a reviewer that did not build it. So
everything a builder and a reviewer need is in the item. They cannot ask you, and they do not
see the other items. This skill writes no game code, no scene and no asset. (The
`game-director` agent judges one feature against the game; this skill plans all of them.)

**This skill has not run in an Anticrunch run yet** (hard rule 10). Its checks have, by hand, in
Unity 6.3 (URP 3D, URP 2D and the Built-in pipeline); how a session follows the steps below is
what the first run will tell.

## When to use

- An Anticrunch pipeline's plan step starts: `design/GAME.md` has an agreed MVP scope and the
  build is next.
- The plan step runs again because the user asked for a change, at the build gate or in the
  composer. Your brief then has a section **"The change asked for"**: follow
  [Planning a change](references/change.md) instead of the steps below.
- The user asks to break the game into buildable tasks, or what should be built first.

## Inputs needed

- `design/STATE.md` and `design/INDEX.md`, first (hard rule 3).
- `design/GAME.md`: "The game as agreed" and "Current MVP scope". "In" and "Cut, and why" are
  the contract. With no agreed scope, stop and say so: do not invent one.
- The Index table of `design/decisions.md`; open an entry only when its title touches the plan.
- `design/CONTRACT.json`: the scope as data, with the ids your items name.
- `design/art-bible.md`, if it is there. After a look step it holds five candidates and is
  not locked yet: you lock it first (step 2). Without a bible there is no look, and the whole
  plan is on `PH_` placeholders.
- The kinds your brief lists (`kinds:` under "Inputs"). An item of any other kind fails the
  whole file. With no `art` or `audio` kind, plan no art and no sound, and say so.
- `.anticrunch/work/items.json`, if it is there: then this is a change, not the first plan.

The first plan asks the user nothing, also when your brief says you can ask: the interview and
the scope gate have settled the game.

## Steps

1. **Record the scope answer.** If the answer to "Is this the game to build?" is in your
   context and not yet recorded, record it first with `design-decision-log`: the scope entry
   becomes `APPROVED`, by the user.
2. **Record the look.** When the look step ran before you, the user was shown five pictures
   and asked "Which look?". Their answer, a letter, is in your context, and
   `design/art-bible.md` is still 🔴: the session that made the pictures ended before the user
   chose. Write the choice down, before you plan, and the Look Spec (`design/LOOK.json`), by
   [Record the look first](references/items.md#record-the-look-first). With no bible, skip
   this step.
3. **Check the project.** With no `ProjectSettings/ProjectVersion.txt`, stop and say so: the
   project is made by Anticrunch's New game, with the Editor version of
   `PACK/references/unity-versions.md`. `Packages/manifest.json` must hold the Test Framework
   (`com.unity.test-framework`, in every Unity 6 template) and the Input System
   (`com.unity.inputsystem`); add a missing one at the version that file pins.
4. **Copy Anticrunch's checks into the game.** They sit beside this file in
   `unity/Anticrunch/`: a play check, a capture, the states check and the beauty pictures (Play
   Mode tests), an export check, an items check, the placeholder audit, a turnaround cut, and the
   art tools (the sprite, sound and model fits and checks; Edit Mode tests), with their two
   assembly definitions. Copy the folder into the
   game as `Assets/Anticrunch/` with your file tools, file by file, the same names in the same
   two subfolders (`Checks/`, `Editor/`), word for word: read each file beside this skill and
   write it into the game. A shell `cp` would stop the run on an approval card. Copy it whole
   again when it is there already; never edit it in the game. Unity writes the `.meta` files.
   What each check does: [Anticrunch's checks](references/checks.md).
5. **Cut the game into items**, by [Cutting the game into items](references/items.md): one
   item is one system, one screen, one level, one enemy, three to six acceptance lines a
   person checks from three pictures and a twenty-second run; 15 to 40 items, 80 at most.
   Milestone `core-loop` first (the project setup with the first scene and every input action
   by name, then the player, the main verb, one opponent, win and lose, an integration item),
   then `levels` (each screen and the HUD a `ui` item when your brief lists that kind), then
   `look-and-sound` when your brief lists the kinds `art` and `audio` (art only when the bible
   has a look), then `finish`. Every item leaves the game running and
   names what it makes (`reqs`, `look`, `assets`): every must-have of `design/CONTRACT.json` and
   every entry of `design/LOOK.json` has an item, or Anticrunch sends the plan back.
6. **Write the file and check it.** Write `.anticrunch/work/items.json` as
   `{ "items": [ ... ] }`, in build order, then run the items check with the kinds from your
   brief:

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.ItemsCheck --output Logs/anticrunch-items.xml -- -anticrunchKinds code,level,ui,art,audio
   ```

   Exit 0: the file can be built. Exit 8: every problem at once, in the failure message and in
   `Logs/anticrunch-items.xml`; fix and run again. Exit 6 (no licence, the project open in an
   Editor): read the file against the table in the items reference yourself, and say in your
   reply that the check did not run. Never close the user's Editor.
7. **Read the list once more as its reviewer would**: every line under "In" has an item,
   nothing under "Cut" is planned, the game can be played after the last `core-loop` item,
   each milestone ends in an integration item, and a builder who reads one item knows which
   files to touch.
8. **Hand over.** With `design-update-state`: under Status, the items per milestone; under
   Next, that the build step builds them in order. Add a row for
   `.anticrunch/work/items.json` to `design/INDEX.md`. End your reply with the milestones and
   their item titles, so the user can read the plan in the chat.

## Unity CLI commands used

```bash
unity test . --mode EditMode --filter Anticrunch.Checks.ItemsCheck --output Logs/anticrunch-items.xml -- -anticrunchKinds code,level,ui,art,audio
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml   # every item's check; Anticrunch runs it
unity test . --mode PlayMode --filter Anticrunch.Checks.Capture --output Logs/anticrunch-capture.xml -- -anticrunchItem ITEM-ID   # Anticrunch runs it
```

`unity test` starts its own Editor in batch mode: it needs a Unity licence on the machine, and
refuses a project open in an Editor (exit 6). Exit codes: `0` passed, `8` failed, `6` no
verdict, `14` timeout.

## Files to read (exact paths)

| What | Path |
| --- | --- |
| The size, order and fields of an item; art and sound items | [references/items.md](references/items.md) |
| Planning a change after the build | [references/change.md](references/change.md) |
| What each of Anticrunch's checks does, and how it is run | [references/checks.md](references/checks.md) |
| The checks themselves, to copy | `unity/Anticrunch/` beside this file |
| What the approved look is, entry by entry | `design/LOOK.json` (form: `assets-art-style-lock`, `references/look-spec.md`) |
| Editor and package versions | `PACK/references/unity-versions.md` |
| Where scenes, scripts and input actions live | `PACK/rules/folder-conventions.md` |

## Done checklist

- [ ] The scope answer is recorded, when it was in the context.
- [ ] After a look step: the chosen look is in `design/art-bible.md`, which is 🟢 locked, and in
      `design/decisions.md`.
- [ ] `Assets/Anticrunch/` in the game is a word-for-word copy of `unity/Anticrunch/`.
- [ ] `.anticrunch/work/items.json` holds the whole MVP in build order, `core-loop` first on
      `PH_` placeholders, and nothing that `GAME.md` cut.
- [ ] Every must-have of the contract and every entry of `design/LOOK.json` is named by the item that
      makes it, and every art and audio item lists its `assets`.
- [ ] The first item puts the first scene at index 0 of the scene list and names every input
      action; later items use those names.
- [ ] The items check passed, or the reply says it could not run and why.
- [ ] `design/STATE.md` and `design/INDEX.md` are updated; the reply lists the milestones and
      item titles.

## Common mistakes

- Building. A planner that fixes one thing "while it is here" has made a change no reviewer saw.
- Planning what `GAME.md` cut, however small.
- Acceptance lines about taste ("the jump feels good"). Whether the game is fun is the user's
  to say, at the gate.
- Art or sound in the core loop, or in a pipeline whose kinds have none.
- A style described in an art item. The builder takes the style prompt from the bible, and a
  second description of the look is a second look.
- Chaining every art item on the one before: one that is set aside then takes all the others
  with it. An art item names the item that made its placeholder, and nothing else.
- An item that leaves the game broken "until the next item".
- A title screen that starts the game on a key other than Enter or Space: the play check
  presses those two to get past it.
- Editing `Assets/Anticrunch/` in the game, or closing the user's Editor to make a check run.
