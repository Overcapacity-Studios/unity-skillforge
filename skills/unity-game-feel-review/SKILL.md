---
name: unity-game-feel-review
description: Judge how a Unity game feels to play (input buffering, coyote time, hit feedback, the camera, response curves) and say what to change. Use when a mechanic feels floaty, stiff, mushy or off, or for an Anticrunch playtest, which judges the whole game from frames of play and writes findings as items.
metadata:
  version: 0.1.0
---

# Game feel review

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

"It works but it feels bad" is a real, diagnosable bug class: the code is correct and the game
is unpleasant. The cause is almost always on a short list, and the fix is almost always small.
The list, with what each fix looks like in Unity: [what makes feel](references/feel.md).

This skill has two modes. **Asked by the user**, it diagnoses a complaint and changes one value
at a time with them. **In an Anticrunch playtest**, it changes nothing: it judges the whole game
from frames of it being played and writes what must change as work items, which fresh builders
build and a reviewer judges. A brief that starts with "Playtest" is the second mode.

**This skill has not run in an Anticrunch playtest yet** (hard rule 10). The frames it reads
have been taken, by hand, in Unity 6.3.

## When to use

- The user says a mechanic feels floaty, mushy, stiff, unresponsive, weightless or "off".
- Movement, jumping or combat is being built or tuned and should be checked for feel.
- A system is technically correct and still not fun, and nobody can say why.
- An Anticrunch pipeline's build step opens a playtest: every item of the build (or of a
  change) has ended and the game is to be judged as a whole.

Not for: judging one work item against its acceptance lines (`unity-work-review`), or whether the
game is worth making (the `game-director` agent).

## Inputs needed

- `design/STATE.md` and `design/INDEX.md`, first (hard rule 3). `design/GAME.md` says what the
  game is meant to feel like; its "Cut, and why" list is what was left out on purpose.
- **In a playtest**, the brief also gives:
  - **Frames.** Anticrunch's capture ran the first scene for six seconds with scripted input:
    Enter, then Space, then the keys of the game's own actions held in turn (pause and menu
    actions left out). Twelve frames, evenly spread, are in
    `.anticrunch/work/playtest-<n>/frames/frame-01.png` to `frame-12.png`, and beside them
    `frames.txt`: one line per frame with its time and what was held.
  - **What was built**, by title, and the build's **kinds** (`code`, `level`): a finding is one
    of them.
  - **The findings file** to write: `.anticrunch/work/playtest-<n>/findings.json`.
- **Asked by the user**: what exactly feels wrong, in their words, and where in the game.

## Steps

### In an Anticrunch playtest

**You change nothing.** Anticrunch refuses a write anywhere but your folder
(`.anticrunch/work/playtest-<n>/`). What you find is built by fresh builders, one item each, so
write findings a builder can act on alone.

1. **Read every frame and `frames.txt` first**, before any code; say what you see. Two frames in
   a row that are the same while an action was held is a finding on its own: the input did
   nothing.
2. **Read the code** for what frames cannot show (a timing window, a gravity value): the
   player's scripts, its tuning ScriptableObject, the camera. Run the play check if you need to
   see that the game runs; it writes only to `Logs/`. Never close the user's Editor.
3. **Go down the list** and name the evidence for each, a frame by its path or a file and a
   line:

   | Check | Found in | A finding when |
   | --- | --- | --- |
   | **Input buffering** | the jump or attack code | a press before landing or recovery is dropped (no stored press with a time) |
   | **Coyote time** | the jump code | a jump is allowed only while grounded at the instant of the press |
   | **Hit feedback** | the damage code, frames around a hit | a hit changes only a number: no hitstop, flash, knockback or shake |
   | **Camera** | the camera or Cinemachine setup, frames in motion | it hard-locks or trails the player, jitters on small moves, or the player leaves the frame |
   | **Sound on every action** | the code that plays sounds | an action plays nothing, **only** when the brief lists an `audio` kind |
   | **Response** | the movement values, frames | the player takes long to start or stop, or floats (no stronger gravity on the way down) |

   Leave out what the game does not have: a game with no jump has no coyote time to miss. With
   no `audio` kind the plan has no sound yet, so a silent action is not a finding. Judge feel
   only where the code or a frame shows it: "it might feel floaty" with no value or frame to
   point at is not a finding.
4. **Write the findings** to the file the brief names, as JSON and nothing else: `items`, each
   with `id`, `title`, `kind`, `spec` and `accept`, as in the work-plan items file. At most six,
   the ones a player would notice most first. The format and an example:
   [the findings](references/playtest.md).
5. **End your turn** with two lines for the user: what you checked and what you found.

### Asked by the user

1. Ask what specifically feels wrong, then map the complaint with the table in
   [what makes feel](references/feel.md#mapping-a-complaint).
2. Add the forgiveness layer (buffering, coyote time) before tuning any number: it changes how
   every other value feels.
3. Put the values in a tuning ScriptableObject (`core-scriptable-object-data`), so they can be
   changed in the Inspector during Play Mode without a recompile.
4. Change one value at a time and have the user play it. Never say a change made the game feel
   better: only the user can, after playing it.
5. Record a settled value with `design-decision-log` and hand off with `design-update-state`.

## Unity CLI commands used

```bash
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
unity recompile --strict --format json     # asked by the user, after each change
```

Exit codes of `unity test`: `0` passed, `8` failed, `6` no verdict (compile error, no licence,
or the project open in a running Editor), `14` timeout. The frames are taken by Anticrunch
before the playtest opens; you do not take them. See `PACK/references/unity-cli.md`.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status and dimension | `design/STATE.md` |
| Design map | `design/INDEX.md` |
| What the game should feel like, what was cut | `design/GAME.md` |
| The frames and what was held | `.anticrunch/work/playtest-<n>/frames/` |
| The findings this skill writes | `.anticrunch/work/playtest-<n>/findings.json` |
| The game's input actions | `Assets/Settings/Input/GameInput.inputactions` |
| What makes feel, in Unity | [references/feel.md](references/feel.md) |
| The findings format | [references/playtest.md](references/playtest.md) |

## Done checklist

- [ ] Every frame and `frames.txt` were read before any code (playtest).
- [ ] Each finding names its evidence: a frame by its path, or a file and a line.
- [ ] Nothing the game does not have was reported missing; no sound finding without an `audio`
      kind.
- [ ] At most six findings, each one change a builder can make alone, with `accept` lines a
      reviewer can check from a picture or the code.
- [ ] `findings.json` is JSON only; `{ "items": [] }` when nothing on the list fails.
- [ ] Nothing in the project was changed in a playtest, and the user's Editor was not closed.
- [ ] Asked by the user: one value changed at a time, and no claim that it now feels good.

## Common mistakes

- Reading the code first and seeing in the frames what the code says should be there.
- Reporting "feels floaty" with no value or frame to point at.
- Six small findings where two matter: the builders build all of them.
- A finding that is a redesign, not a change: the user agreed the design.
- Reporting a missing sound in a game whose plan has no sound yet.
- Fixing a finding yourself in a playtest, or writing anywhere but the playtest's folder.
- Tuning numbers before the forgiveness layer exists.
- Hitstop by setting `Time.timeScale` to 0 and never putting it back.
- Mistaking a camera problem for a character problem.
