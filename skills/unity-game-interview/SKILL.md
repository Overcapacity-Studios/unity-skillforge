---
name: unity-game-interview
description: Ask the user only what a game's description left open (camera, controls, verbs, win and lose, levels), one question at a time with a recommendation, then write design/GAME.md. Use when an Anticrunch pipeline's interview step starts, or when the user says "make me a game about" or "build this game".
metadata:
  version: 0.1.0
---

# Game Interview

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

A two-sentence description of a game leaves most of the game undecided. Somebody decides the
camera, the controls and how the player loses, and if nobody asks, the builder decides
silently and the user meets those decisions for the first time in the finished build, where
changing them costs hours. This skill moves those decisions to the front, where each one
costs a click.

It is the opposite of a design questionnaire. The user described a game because they want a
game, not a meeting: ask what you cannot settle yourself, recommend an answer every time, and
stop. A good interview is short, and an interview of zero questions is a good interview when
the description already said everything.

## When to use

- The user describes a game and wants it built: "make me a game about", "build this game",
  "interview me about my game", "ask me what you need to know".
- An Anticrunch pipeline's interview step starts.
- A build is about to begin from a brief that leaves the camera, the controls or the win
  condition unsaid.

This skill settles **what the game is**. It does not judge whether it should be built
(`design-idea-discovery`), how big the first version is (`unity-scope-control` does that next), or
how it looks (the look step, which writes `design/art-bible.md`). Do not ask about any of
those here.

## Inputs needed

- **The brief**: what the user wrote. In an Anticrunch run it is under "What the user asked
  for".
- **`design/STATE.md` and `design/INDEX.md`**, the two files every skill in this pack reads
  first.
- **`design/GAME.md`** and the **Index table** of `design/decisions.md` (never the whole log),
  if they exist. A project that already has a record is not interviewed from the start.
- **Answers already given.** A session that takes this step over from an earlier one is handed
  the user's earlier answers in its context. Those questions are closed: never ask one of them
  again.

## Steps

1. **Read before asking**, in the order of Inputs needed. Ask only about what the record and
   the brief together still leave open.
2. **Sort the nine rows**: camera, controls, verbs, enemies and hazards, win and lose, levels,
   progression, mood, music. Each is **said** (the brief states it), **follows** (only one
   answer fits what the brief states: record it as inferred by you, and do not ask) or
   **open** (your questions). When two answers fit, it does not follow. Be honest about
   "follows": calling everything open feels careful and is the questionnaire this skill
   exists to prevent. The table of the nine rows with typical answers, why genre is not one
   of them, and how the camera settles 2D, 2.5D or 3D: [the nine rows](references/nine-rows.md).
3. **Ask, one question at a time**, through `mcp__anticrunch__ask_user` in an Anticrunch step
   that may ask, and in plain text in the same shape outside it. One question per call; wait
   for the answer. Each question has a plain sentence with one line of reason, two to four
   options that exclude each other, and always a `recommended` option. Add `You decide` when
   the answer plausibly does not matter to this user. Ask camera, then verbs, then win and
   lose, and choose the next question after each answer. The limit is twelve; three to eight
   is normal. When everything is said or follows, ask nothing or one closing question. The
   full rules, the fields, and what not to ask (the engine, anything technical, the art style,
   the scope, sales, names): [how to ask](references/asking.md).
4. **Write `design/GAME.md`**: Vision, Pillars, The game as agreed (one line per row, saying
   where each answer came from), Open questions. Leave Current MVP scope for `unity-scope-control`.
   Every answer the user gave must be on a line, in their words. The sections, the example
   and the rules: [writing GAME.md](references/game-md.md).
5. **Record one decision** with `design-decision-log`, "The game as interviewed", not nine.
   It is `APPROVED` only for what the user said or chose. If you settled any line alone, it is
   `PROPOSED` and names those lines. See [the decision entry](references/game-md.md#the-decision-entry).
6. **Hand off** with `design-update-state`: set **Dimension** in `design/STATE.md` from the
   camera line, add a `design/INDEX.md` row for `design/GAME.md`, and say that the interview
   is done and that scope comes next.
7. **Say what was settled.** End with a short reply the user can check at a glance: the nine
   lines, the ones you decided yourself marked as such, and one sentence saying they can
   change any of them at the next step. No recap of the conversation.

## Unity CLI commands used

None. This skill asks questions and writes design documents. It does not touch the Unity
Editor.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status, and the Dimension field to set | `design/STATE.md` |
| Design map | `design/INDEX.md` |
| The game as recorded so far, and the file this skill writes | `design/GAME.md` |
| Decisions already made (Index table only) | `design/decisions.md` |
| The nine rows, and 2D, 2.5D or 3D | [references/nine-rows.md](references/nine-rows.md) |
| The tool, the question shape, the limit | [references/asking.md](references/asking.md) |
| The sections of GAME.md, the decision entry, the handoff | [references/game-md.md](references/game-md.md) |
| Where the decision is written | the `design-decision-log` skill |
| Where the handoff is written | the `design-update-state` skill |

## Done checklist

- [ ] The brief, `STATE.md`, `INDEX.md` and any existing record were read before the first
      question.
- [ ] No question asked what the brief said, what followed from it, or what an earlier session
      already asked.
- [ ] Every question went through `ask_user` one at a time, with options and a recommendation.
- [ ] Twelve questions at most; rows left open at the limit were settled and marked as yours.
- [ ] `design/GAME.md` has Vision, Pillars, The game as agreed and Open questions, and every
      answer the user gave is on a line in their words.
- [ ] One entry in `design/decisions.md`, with an honest status.
- [ ] Dimension set in `design/STATE.md`, and `design/GAME.md` has an `INDEX.md` row.
- [ ] The reply lists the nine lines, with yours marked.

## Common mistakes

- **Asking what the brief said.** The user wrote "top-down" and is asked for the camera. Read
  again before each question.
- **Asking everything at once.** A wall of text with nine questions. The tool takes one.
- **Options that do not exclude each other**, or that only differ in wording. Each option is
  a different game, or it is not an option.
- **No recommendation**, or a recommendation with no reason. The reason is what lets a user
  who does not know the craft disagree with you usefully.
- **Design by interview.** Inventing features to have something to ask about ("should there
  be a crafting system?"). Ask about what the nine rows need; the brief decides what is in
  the game, and `unity-scope-control` what is in the first version.
- **Answers left in the chat.** The step is done when `GAME.md` holds every answer, not when
  the last question is answered.
- **Turning a 3D brief into a platformer** without saying so.
- **Writing `APPROVED`** for a line you settled yourself.
