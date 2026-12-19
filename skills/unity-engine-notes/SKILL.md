---
name: unity-engine-notes
description: Unity's part of the engine-blind reviewers of game-agent-skills - where a Unity game's pictures and measures are, what they hold, and what in its code is the forbidden way. Use when ui-review or game-ui-design asks for the engine's notes and the game is a Unity one.
metadata:
  version: 0.1.0
---

# Unity engine notes

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

Some skills of `game-agent-skills` name no engine: `ui-review` judges a built screen,
`game-ui-design` writes the interface's style sheet. What only the engine can say (where Anticrunch
put the pictures, what was measured, how an interface is drawn the forbidden way) they read here, in
a note named after them beside this file. The other engines' repos call their skill `engine-notes`;
this pack's skills carry the engine's name, as this one does.

## When to use

- `ui-review` or `game-ui-design` tells you to load the engine's notes, and the game is a Unity one.
- You review or plan a Unity game's interface for Anticrunch and want the facts of its checks.

## Inputs needed

- The name of the skill that sent you here: read the note of that name, and only that one.

## Steps

1. Read the note beside this file that has the name of the skill you came from:
   [ui-review.md](ui-review.md) or [game-ui-design.md](game-ui-design.md).
2. Go back to that skill and follow it, with the note's facts in place of its engine-blind words.
3. Run nothing the note says not to run: a reviewer judges what was taken for it.

## Unity CLI commands used

None. The notes name the commands Anticrunch runs, so that you know where a picture came from; you
do not run them.

## Files to read (exact paths)

| What | Path |
| --- | --- |
| A ui item's pictures and measures, and the forbidden way | [ui-review.md](ui-review.md) |
| The style sheet's Unity side | [game-ui-design.md](game-ui-design.md) |
| How the screens are built | the `core-ui-toolkit` skill, and its `references/anticrunch-ui.md` |

## Done checklist

- [ ] The note of the skill that sent you here is read.
- [ ] Nothing was run, and no file of the project was changed.

## Common mistakes

- Reading every note: each skill needs its own.
- Taking a picture again: what you judge is what Anticrunch took just before.
