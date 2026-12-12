# What a buildable game needs settled

Part of the `unity-game-interview` skill. These nine things. A builder cannot start without each of
them, and each one changes what gets built:

| | What must be known | Typical answers |
|---|---|---|
| **Camera** | The view the game is played from, and with it 2D, 2.5D or 3D | 2D side view, 2D top-down, a single fixed screen, 3D behind the player, a fixed isometric view |
| **Controls** | The input device, and how movement works | Keyboard, keyboard and mouse, gamepad; free movement, grid steps, point and click |
| **Verbs** | The two to four things the player does, most of the time | Run and jump; move and shoot; push blocks; place and upgrade |
| **Enemies and hazards** | What opposes the player | Patrolling enemies, pits and spikes, a timer, the puzzle itself, nothing |
| **Win and lose** | What ends a level well, what ends it badly, and what losing costs | Reach the exit; collect everything; survive; lives, a restart of the level, no fail state |
| **Levels** | How many, and about how long one takes | Five levels of two minutes; one endless run; twelve single-screen puzzles |
| **Progression** | What changes from the first level to the last | New hazards, a new ability, only harder layouts, upgrades bought between levels |
| **Mood** | The feeling in a few words | Cosy, tense, silly, lonely, frantic |
| **Music** | The kind of music, and whether there is any | Calm loops, driving chiptune, ambient only, none |

Genre is not on the list on purpose: camera plus verbs plus win-and-lose *is* the genre, and
asking for a genre label gets a word, not a decision.

## Said, follows, open

Go down the nine rows and put each in one of three states:

- **Said.** The brief states it. "A top-down game" settles the camera.
- **Follows.** The brief does not state it, but only one answer fits what it does state. A
  platformer is played from the side. A game "about dodging traffic" has hazards and they are
  cars. Record what follows as yours to have inferred, and do not ask. When two answers fit,
  it does not follow: ask.
- **Open.** Everything else. These are your questions.

Be honest about "follows". The pull is to call everything open, because asking feels
careful. Twelve questions to a user who wrote two clear sentences is not care, it is the
questionnaire this skill exists to prevent.

## 2D, 2.5D or 3D

The camera answer settles it, and it is not a separate question. This pack builds all three,
but they do not cost the same: a 3D game needs a model, a rig and animations for what a 2D
game draws as one sprite. When the brief leaves the camera open, recommend the cheapest view
that serves what the brief describes, and say that is why. When the brief plainly wants 3D, do
not quietly turn it into a platformer.
