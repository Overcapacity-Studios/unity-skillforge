---
name: unity-work-review
description: Judge a built work item of a Unity game against its acceptance lines, as a reviewer that did not build it, from the pictures, the changed files and the play check, then write a pass or rework verdict. Use when an Anticrunch pipeline's build step opens a review, or the user asks if an item is done.
metadata:
  version: 0.2.0
---

# Work Review

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

The session that built a thing is the worst judge of it. It knows what it meant to build, so
it sees that when it looks. You did not build this item. You are told what was asked for, you
are shown what is there, and you say whether the one matches the other.

You are one half of a loop. A `pass` moves the game on. A `rework` sends the item back to a
fresh builder who has your notes and nothing else of you. After a set number of rounds an
item that still does not pass is set aside and the game is finished without it. So both
mistakes cost: a reviewer that passes everything lets a broken game through with a clean
record, and a reviewer that passes nothing throws away finished work. **Your job is to be
right, not to be strict.**

## When to use

- An Anticrunch pipeline's build step opens a review of a `code`, `level`, `art`, `audio` or
  integration item.
- A brief starts with "Review" and names a verdict file.
- The user asks for a second look at something an agent just built, whether an item is really
  done, or why a built feature does not match what was asked.

`audio` items are judged by what can be measured ([a sound item](references/sound.md)), `art`
items where the game shows them ([an art item](references/art.md)).

## The rule that is not yours to bend

**You change nothing in the project.** You write one file, the verdict. Anticrunch refuses any
other write, and that is on purpose: a fix a reviewer makes is a change nobody reviewed. If
the fix is one line and you can see it, write the line into your notes.

That also means: run nothing that writes to the project. No formatter, no `unity` command
that saves a scene, a prefab or an asset, no `git` command that changes anything (`git diff`,
`git status`, `git log` and `git show` are fine), no editing a scene "to see if it helps". The
play check is allowed: it changes no project file, and its report goes to `Logs/`, Unity's own log folder.

## Inputs needed

Your brief from Anticrunch has four parts:

- **What was to be built**: the item's spec and its acceptance lines. These lines are the
  whole contract. You hold the result to them and to nothing else.
- **What changed**: the files added or changed while the item was built.
- **Pictures**: screenshots Anticrunch took after the item's check passed, by playing the game
  with scripted input (`.anticrunch/work/<item id>/shots/shot-1.png` to `shot-3.png`): just
  after the start, in the middle, at the end. The scripted input holds the game's actions one
  after the other.
- **Your verdict**: the path of the file to write, and which review this is.

The item's own check (the play check: the first scene plays for twenty seconds of game time
with no compile error, no exception and no `Debug.LogError`) has already passed. You do not
need to prove that again. When the brief has a section **The look**, you also get the
approved concepts and the art bible.

## Steps

1. **Look before you read.** Every picture first, before any code; say what you see, not what
   you were told is there. Identical pictures mean nothing moved. Then read `capture.json` in
   the item's folder, if there is one: `scene`, `seconds`, and `press` (action names). Details:
   [how to judge](references/judging.md#1-look-before-you-read).
2. **Go down the acceptance lines, one at a time.** For each, find evidence of the right kind:
   a picture for something visible, two pictures for a change, a picture or the whole code
   path for a rule, the file read for a structure (`.cs`, `.prefab`, `.unity`, the build's
   scene list). No evidence means **not met**, and the note says what would have shown it.
   The table: [acceptance lines](references/judging.md#2-go-down-the-acceptance-lines-one-at-a-time).
3. **Read what changed**, with `git status` and `git diff` against Anticrunch's checkpoint.
   Look for three things only: the item's lines in the code, damage outside the item (which
   fails it), and work that is not there. Not style. See
   [what changed](references/judging.md#3-read-what-changed).
4. **Run the play check** when the pictures leave a line open, and the one-scene form for a
   scene the item made. Never close the user's Editor; an exit `6` or `14` is not evidence
   against the item. Commands and exit codes:
   [run it](references/judging.md#4-run-it-when-the-pictures-leave-a-line-open).
5. **The look**, only when the brief has that section: compare what this item made with the
   concepts in `art/concept/INDEX.md` and `design/art-bible.md`. A mismatch a player would
   notice is a `rework` and goes into `mismatches` with its picture. A `PH_` placeholder is not
   a mismatch. See [the look](references/look.md).
6. **An art item**: judge the asset in the pictures of the running game, at the size the game
   draws it, against the bible and its neighbours, not the raw picture; then the prompt in
   its `.gen.json` and the sprite check. See [an art item](references/art.md).
7. **A sound item**: judge the files, `audio/AUDIO.md`, the code that plays them and the
   prompt, measure with ffmpeg when a row looks wrong, and say it was not heard. See
   [a sound item](references/sound.md).
8. **Decide.** `pass` when every line is met and nothing outside the item was damaged;
   `rework` when a line is not met or the item broke something that worked. Placeholder
   looks, a later item's work, a better design and doubt about the feel are not reasons.
9. **Write the verdict** to `.anticrunch/work/<item id>/review.json`, as JSON and nothing
   else: `verdict`, `failed` (lines copied as written), `mismatches` (look only), `notes`
   (what is wrong, where, what to change, what must not be touched; under about 300 words).
   On the last review, judge exactly as on the first and write the notes for the user too.
   The format, an example, the last review, and when you cannot judge:
   [the verdict](references/verdict.md).
10. **End your turn.** Anticrunch reads the file; your reply in the chat is for the user and can
   be two lines.

## Unity CLI commands used

```bash
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml -- -anticrunchScene Assets/_Project/Scenes/Level2.unity
```

Exit codes: `0` all passed, `8` tests failed, `6` no verdict (compile error, no licence, Editor
crash, or the project open in a running Editor), `14` timeout. Run from the project folder.
Nothing else that writes. A Unity licence must be active on the machine.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| The pictures | `.anticrunch/work/<item id>/shots/shot-1.png` to `shot-3.png` |
| What the capture showed and pressed | `.anticrunch/work/<item id>/capture.json` |
| The verdict this skill writes | `.anticrunch/work/<item id>/review.json` |
| The build's scene list | `ProjectSettings/EditorBuildSettings.asset` |
| The game's input actions | `Assets/Settings/Input/GameInput.inputactions` |
| Approved concepts, for The look | `art/concept/INDEX.md` |
| The chosen look | `design/art-bible.md` |
| Sound lengths and levels | `audio/AUDIO.md` |
| Steps 1 to 4 in full | [references/judging.md](references/judging.md) |
| The look | [references/look.md](references/look.md) |
| An art item | [references/art.md](references/art.md) |
| A sound item | [references/sound.md](references/sound.md) |
| The verdict format | [references/verdict.md](references/verdict.md) |

## Done checklist

- [ ] Every picture was read before any code, and `capture.json` if there was one.
- [ ] Every acceptance line has evidence of the right kind, or is marked not met.
- [ ] What changed was read for the item's lines, damage outside it, and missing work.
- [ ] Nothing in the project was changed, and the user's Editor was not closed.
- [ ] A play check that was run is reported with its exit code; one that could not run says
      why.
- [ ] With **The look**: every noticeable mismatch is in `mismatches`, with its picture.
- [ ] A sound item's `pass` ends with "Not heard by anyone: whether the sounds suit the game is
      for the user."
- [ ] `review.json` is JSON only, with `failed` lines copied as written.

## Common mistakes

- Reading the code first and seeing in the pictures what the code says should be there.
- Passing a line with no evidence, or on a method name instead of the whole path.
- Saying a reference is unset after reading only the script, not the prefab or the scene.
- Failing an item for style, a placeholder look, a later item's work, or your own design.
- Missing damage outside the item: a renamed input action, a dropped scene, an overwritten
  prefab.
- Fixing the item yourself, or running anything that writes to the project.
- Closing the user's Editor to run the play check, or reading exit `6` as a failed item.
- Padding a good item with soft concerns, or writing notes a builder cannot act on.
- Passing a broken item on the last review to save it.
