# The complete MVP

Part of the `unity-scope-control` skill.

The prototype-first rule answers "is this fun?". A different question is sometimes the one
asked: the user has described a game and wants **a first version to play**, start to finish.
That is what Anticrunch's `game-mvp` pipeline asks for. The answer to it is not a prototype, a
mini game or one slice of a game, and it is not the whole game either. It is the smallest
game that is **complete**:

- **A start.** The game opens on something, and the player gets into play without help.
- **A way to win and a way to lose**, both reachable, both shown to the player when they
  happen.
- **Enough levels to play for ten minutes.** Real ones, in an order, the later ones asking
  more than the first. Not one test room.
- **A menu**: start, and quit. Pause if the game can be lost by looking away.
- **Sound**: the player's main actions are heard, and there is music or a reason there is
  none.
- **One look.** Everything on screen belongs to the same game. Which look is not this
  skill's call.

Propose that, and nothing on top of it, unless the user asked for the full game and
described it. Each of the six is a floor, not a target: ten minutes, not an hour; a start
and quit menu, not an options screen. Everything the description asked for beyond the six
gets a triage verdict ([triage](triage.md)), and most of it is **Valuable later**. A feature
the user named in so many words is the exception: cutting it needs a reason they would
accept, said to them, not a quiet omission.

## Writing it down

Write the proposal into `design/GAME.md` under **Current MVP scope**, as two lists and
nothing else:

```markdown
## Current MVP scope

### In
- 5 levels of about two minutes, each adding one hazard
- Run, jump, throw the lantern
- Moths and pits
- Reach the lighthouse door to win a level; falling restarts it
- Title screen with Start and Quit; pause
- Jump, throw, hit and pick-up sounds; one music loop

### Cut, and why
- The shop between levels — nothing to spend on until there are upgrades; later, once the five levels are fun
- A second playable character — doubles the animation work for the same ten minutes
```

"In" must cover the six. "Cut, and why" lists everything the description or the interview
mentioned that is not in, one line each, with the reason and what would bring it back: it is
the list the user reads to see what they are not getting. An empty "Cut" on a description of
any ambition means the cut was not made. End your reply with the two lists, because the user
answers "Is this the game to build?" from them. When the answer comes back as a revision,
change the lists as asked and say what moved.

## Recording it

Record the proposal with `design-decision-log` as one entry, "The MVP scope", status
`PROPOSED`: you proposed it, and an agent never approves its own proposal. The user's answer
at the gate approves it, and the session given that answer records it. If the interview's
entry is still `PROPOSED`, the same answer settles it, and the same session records that too.
Then `design-update-state`: **Next** is the look, and the MVP scope is the first line under
**Decisions that constrain new work**, naming the entry.
