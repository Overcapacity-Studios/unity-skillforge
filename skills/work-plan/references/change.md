# Planning a change

Part of the `work-plan` skill: how the plan step runs again for a change the user asked for.

The user has played what was built and asks for something else, in their own words. Your
brief then has a section **"The change asked for"** with those words, and
`.anticrunch/work/items.json` is there with the items built so far. This is change mode. You
plan the change and nothing else; copy the checks again (step 4) only when
`Assets/Anticrunch/` is missing.

## Read first

1. **The request**, every sentence of it. One message often holds several changes ("make the
   jump higher and add a second enemy that flies" is two).
2. **`design/GAME.md`** and the Index of **`design/decisions.md`**: what was agreed, and what
   was cut and why. A request can ask for something that was cut.
3. **`.anticrunch/work/items.json`**: every item so far, with its id. You name them in
   `after`, and you must not repeat one.
4. **The answers in your context.** One may say that an earlier change was **rolled back**:
   that change is not in the game and its items are gone from the file. Do not plan it again
   unless this request asks for it, and record with `design-decision-log` that it was
   withdrawn.

## Ask only when you must

When your brief says you can ask the user (it names the `ask_user` tool), ask before you plan,
one question at a time, each with options and the one you recommend, in two cases only:

- **The request can be read in two ways that are built differently.** "Make it harder": more
  enemies, faster ones, or fewer lives? Offer the readings as options.
- **The request contradicts an agreed decision or brings back something that was cut.** Say
  which decision, and ask whether it is changed. "Yes, change it" is then a new decision.

Do not ask what you can settle yourself, and do not ask whether to go ahead. Three questions
are many. When you cannot ask, plan the reading you would have recommended, and say in your
reply what you assumed.

## Record what changes the design

A request that changes the game as agreed (a new enemy, a rule that is different, a level
more, something that was cut and is now in) goes into `GAME.md` **before** you plan it: the
new thing under "The game as agreed" or under "In", by name, and an entry in
`design/decisions.md` with `design-decision-log` that says what the user asked for and when. A
builder knows the game only from those files. A request that only tunes what is there ("the
jump is higher") needs no entry.

## Write only new items

Anticrunch builds only items it has not seen:

- **Add new items at the end. Never edit, reorder or remove an item that is there**, and never
  reuse an id, also not the id of an item of a change that was rolled back.
- A change to something built before is a new item that says what to change: "The jump is one
  tile higher" with `after` naming the item that made the jump. Its spec says what is there
  now and what it becomes, in numbers where there are any.
- Several changes in one request are several items, each with acceptance lines of its own.
  End with an integration item when they touch each other.
- Give the new items a milestone of their own, named for the request (`change-higher-jump`).
- Name what each makes ([items](items.md#what-an-item-makes)). Your brief lists what is still to be
  made because its item was skipped or set aside: plan that too, in a new item. A change of how
  something looks changes the `spec` of its entry in `design/LOOK.json`, which keeps its id, and gets
  an item that names it.
- Every new item leaves the game running and able to be won and lost, as every item does.

Check the file again with the items check. Your reply lists the new items by title, what you
recorded in `GAME.md`, and anything of the request you did not plan and why.
