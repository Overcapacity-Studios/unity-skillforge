# How to ask

Part of the `unity-game-interview` skill.

## The tool

In an Anticrunch step that may ask, the session has the tool `ask_user` (it is called as
`mcp__anticrunch__ask_user`). Every question goes through it, one question per call, and you
wait for the answer before the next. Never put a question in plain text there, and never ask
several at once: the user answers on a card with buttons, and a paragraph of five questions
has no buttons. Outside Anticrunch, where that tool does not exist, ask in plain text in the
same shape, still one at a time.

## The shape of a question

- `question`: the question in one plain sentence, then one line of why you recommend what you
  recommend. "Which view is the game played from? Side view is the usual one for running and
  jumping, and the easiest to make read well."
- `options`: two to four concrete answers that exclude each other, in the user's words where
  the brief has any. Not "Option A". Short enough for a button: under 25 characters where
  you can.
- `recommended`: one of the options, written exactly as in `options`. Always set it. A
  question without a recommendation hands the user your job.
- `kind`: leave it out for a choice of one. `multiple` when several can hold at once (which
  hazards). `text`, with no options, only for something no list can hold: a name, a
  setting. Prefer a choice: it is one click, and a text field is homework.

## Let the user hand a choice back

When an answer plausibly does not matter to this user, add a last option `You decide`. If they
pick it, take your recommended answer and record it as decided by you. Do not add it to a
question whose answers lead to different games.

## Order

Ask what the other answers depend on first: camera, then verbs, then win and lose. Each answer
may close later questions (a game with no enemies has no question about them) or change their
options, so decide the next question after each answer, not all of them up front.

## The limit is twelve, and the target is far below it

Three to eight questions is a normal interview for a two-sentence brief. If you reach twelve
with rows still open, settle the rest yourself with the answer you would have recommended, and
record each as decided by you.

## When everything is said or follows

Ask nothing, or ask one closing question that states the game in three lines and offers
`Yes, build this` (recommended) and `Something is off`. If the user picks the second, ask
what, as a `text` question, and take it from there.

## What not to ask

The engine and anything technical: packages, the render pipeline, the input system. The art
style, the palette, flat or painted: the look step shows pictures for that, and a question in
words is the worse tool. How much of it to build first: `unity-scope-control` proposes that next.
Whether it will sell. Names of things, unless the brief turns on one.
