# The infrastructure trap, and what goes to humans

Part of the `unity-scope-control` skill.

## The infrastructure trap

An experienced software engineer's instincts are miscalibrated for prototyping games. In
backend work, building for scale early is prudence; in an unvalidated game it is spending the
budget on the part players never see, before knowing whether there are players.

Challenge, by default, any pre-validation reach for: a custom backend, microservices,
Kubernetes, Redis, dedicated servers, cloud infrastructure, complex databases, elaborate
clean-architecture layering. The questions that settle it:

- What breaks *this week's build* if this doesn't exist?
- What is the boring Unity-native version? Netcode for GameObjects with a host (one player's
  game is the server) or Steam P2P before dedicated servers; a JSON save file before a
  database; a ScriptableObject before a config service; UI Toolkit's own screens before a UI
  framework; Steamworks before accounts.
- If the game is fun and sells, is the migration genuinely ruinous — or a good problem for a
  funded team? (Almost always the latter.)
- Is this infrastructure, or is it procrastination with unit tests? Engineers polish
  architecture when the design is scary. Name it gently when you see it.

The simplest architecture that lets the prototype answer its question wins. Real exception:
genuinely hard-to-retrofit choices (authoritative-server topology for a competitive game,
determinism for replays) deserve a decision — put in front of the `game-director` agent, and
recorded in `design/tech-decisions.md` — not silent default in either direction.

## Route to humans

Part of scope control is knowing what not to spend agent cycles on. Some judgments need a
human specialist, and pretending otherwise burns time and produces confident mediocrity:

- **Visual art direction, animation polish, music taste** — Claude can critique structure
  and reference comparables, not supply taste. The look step runs that conversation as
  options-with-a-recommendation and records the human's call in `design/art-bible.md`; it
  does not replace the human.
- **Whether gameplay actually feels satisfying, what makes people laugh, emotional response**
  — real players only. Simulated playtests are fiction, and the pack never records a playtest
  a human did not report.

Flag these as "human call" with what to put in front of them, rather than generating an
answer-shaped object.
