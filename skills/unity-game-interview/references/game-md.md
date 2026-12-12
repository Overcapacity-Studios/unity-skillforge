# Writing design/GAME.md

Part of the `unity-game-interview` skill.

The pack has no template for `design/GAME.md`; use these sections, in this order:
**Vision**, **Pillars**, **The game, as agreed**, **Open questions**, and **Current MVP
scope**, which `unity-scope-control` fills next. The interview fills the first four:

- **Vision**: the game in a sentence and the experience it is for, from the brief, in the
  user's words where they gave any.
- **Pillars**: two to four, drawn from what the user stressed. If the brief gives no basis
  for a pillar, write two and say they are provisional.
- **The game, as agreed**: one line for each of the nine rows, in the table's order, each
  saying where the answer came from:

  ```markdown
  ## The game, as agreed
  - **Camera**: 2D side view, the camera follows the player — said in the brief
  - **Controls**: keyboard; left and right, jump — follows from the brief
  - **Verbs**: run, jump, throw the lantern — the user chose (asked: "What does the player do besides running and jumping?")
  - **Enemies and hazards**: moths that drift toward light; pits — the user chose
  - **Win and lose**: reach the lighthouse door; falling restarts the level, no lives — the user chose
  - **Levels**: 5, about two minutes each — decided by the interviewer (the user said "You decide")
  - **Progression**: each level adds one hazard — decided by the interviewer
  - **Mood**: quiet, a little lonely — said in the brief
  - **Music**: slow ambient loops — the user chose
  ```

  Every answer the user gave must be on one of these lines, in their words. This section is
  what the later steps build from; an answer that is only in the chat is lost with the
  session.
- **Open questions**: anything the user raised that the nine rows do not hold.

Leave **Current MVP scope** for `unity-scope-control`.

## The decision entry

Add one entry to `design/decisions.md` with `design-decision-log`, not nine: "The game as
interviewed", with the nine lines in short, and which were the user's choices and which were
yours. The single calls are cheap to revisit and do not each earn an entry.

Its status follows that skill's rule: `APPROVED` only for what the user said or chose (a
`You decide` is their choice to take your recommendation). If any line is one you settled
alone, because it followed or because the limit ran out, the entry is `PROPOSED` and names
those lines; the user sees them at the scope gate, and the session given that answer records
it.

## The handoff

Finish with `design-update-state`: set **Dimension** in `design/STATE.md` from the camera line
(it decides which skills later steps load), add a row for `design/GAME.md` to
`design/INDEX.md`, and leave **Status**, **In progress**, **Next** and **Blocked / broken**
saying the interview is done, where the record is, and that scope comes next.
