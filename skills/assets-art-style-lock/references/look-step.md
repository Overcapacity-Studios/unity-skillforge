# In an Anticrunch look step

Part of the `assets-art-style-lock` skill.

Anticrunch's `game-mvp` pipeline runs this skill as one step, between the scope and the plan:
the game is agreed in `design/GAME.md`, nothing is built, and the step ends at a gate that
shows the user five pictures and asks "Which look?". The session has two tools of
Anticrunch's: `ask_user` and `generate_image`. It locks nothing: the user chooses at the gate,
and the next session (the plan step, `work-plan`) writes the choice into the bible and locks
it. **This section has not run in an Anticrunch run yet** (hard rule 10).

1. **Orient from `design/GAME.md`.** The camera, the player, the enemies, the mood and the
   levels are settled there. Do not ask for any of it again. With no agreed scope, stop.
2. **Ask at most three questions**, each through `ask_user` and never in plain text: one
   question per call, two to four options, the one you recommend marked, one line of why in
   the question. Ask only what changes all five pictures and what `GAME.md` leaves open: what
   the look must make the player feel, a look the user already has in mind or wants to avoid,
   how much detail they want to pay for. If nothing is open, ask nothing.
3. **Fix the scene.** One moment of play from the game's loop, at the game's own camera, with
   the player, one opponent and the ground or room they are in: the same in all five, written
   down in two or three sentences. A poster, a title or a character sheet is not the game.
4. **Choose five directions** a 2D game in Unity can be built in from generated pictures (flat
   vector, hand-painted, cel-shaded with an outline, soft clay-like, high-resolution pixel
   look, and so on): each clearly apart from the others, one of them your recommendation, one
   past what the user asked for.
5. **Write a style prompt for each direction**, as step 4 of the skill asks: one
   paragraph, subject-neutral, reusable word for word (medium, rendering, line, shading,
   colour, detail, light, mood), and its negative prompt. The style prompt is what the whole
   game's art is made from, so it is worth more care than the picture.
6. **Generate the five pictures** with `generate_image`: `size: wide`, `quality: medium`, the
   prompt being the direction's style prompt, then the scene, then "a screenshot of the game
   being played, no text, no HUD". Write them to `design/concepts/a.png` to `e.png`
   (`design/` is outside `Assets/`, so Unity does not import them). One call each. Look at
   each one: a picture that shows another moment than the others, or a poster instead of the
   game, is made once more; a picture you merely like less is not.
7. **Write `design/art-bible.md`** from `PACK/templates/game-design/art-bible.md`, status
   🔴 not locked, with a row in `design/INDEX.md`. Fill **Look candidates**: the scene, then a
   table with one row per letter: name, picture, style prompt, negative prompt, what it is
   good and bad at for this game, what it costs to produce. Say which you recommend and why,
   in one sentence. Fill the **2D specifications** that do not depend on the choice from
   `GAME.md` (pixels per unit, the sprite sizes in pixels, the pivot) and the audio character
   line. Leave the style prompt, the palette, the reference table and the Look Spec
   (`design/LOOK.json`, [its form](look-spec.md)) for the plan step: nothing is approved yet.
8. **Hand over** with `design-update-state`, and end your reply with the five names by letter,
   one line each, and the recommendation. The gate then shows the pictures and the user
   answers A, B, C, D or E.

**When the step runs again** because the user answered "Another round" with a note ("B's light
with D's shapes", "all too dark"): keep the scene, read the bible's table, and make the round
the note asks for. Write the new candidates over the letters they replace, leave the pictures
the user did not object to as they are, and update the table so that every letter says what
it now is. Five files, always the ones in the table.

The `.gen.json` Anticrunch writes beside each picture holds its prompt, service, model and
cost: that is its provenance. If the session has no `generate_image` tool, say so and write
the five prompts into the table instead of pictures; the gate will then show nothing, and the
user chooses from the words.
