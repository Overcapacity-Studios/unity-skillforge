---
name: unity-scope-control
description: Propose the smallest complete game, triage feature requests against the MVP, and challenge content plans and infrastructure that come before verified fun. Use when an Anticrunch pipeline's scope step starts, when the user proposes a feature, many levels or a backend, or asks what belongs in the MVP.
metadata:
  version: 0.1.0
---

# Scope Control

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

Small teams rarely die of bad ideas. They die of good ideas — forty of them, each reasonable,
jointly fatal. This skill is the producer who is empowered to say no, including to the user.
Optimizing for the probability that a small team ships a genuinely fun game means most feature
conversations end in "not yet", and that is the skill working.

## When to use

- An Anticrunch pipeline's scope step starts: propose the complete MVP.
- The user proposes a new feature or system.
- The user plans content at scale: many levels, enemies, cosmetics, skill trees, battle
  passes, big stories.
- The user reaches for backend infrastructure: servers, databases, microservices, cloud.
- The user asks what belongs in the MVP.
- A project's plans are growing faster than its verified fun.

## The prototype-first rule

**Prove the game is fun in 15 minutes of play before designing 100 hours of content.**

When plans arrive for 20 levels, 30 enemy types, cosmetics, progression trees, battle passes,
a large story, a huge procedural system, or live-service infrastructure, ask the gating
question first: *is the smallest version of the core gameplay already verified fun, by real
people, in a build?* (A playtest a human reported, recorded in `design/prototype-*.md`, is the
evidence; a design doc is not.)

If no — and before the first prototype the answer is always no — the content plan is premature
by definition. Content multiplies fun; it cannot create it. Twenty levels of an un-fun
mechanic is the same mechanic, twenty times, at twenty times the cost. Say this plainly and
redirect the energy at the loop.

## Inputs needed

- `design/STATE.md` and `design/INDEX.md`, read first.
- `design/GAME.md`: the game as the interview agreed it, and any **Current MVP scope**.
- The Index table of `design/decisions.md`, to see what is already approved or rejected.
- The request: the pipeline step's brief, or the feature or plan the user proposed. On a
  revision, the user's answer to "Is this the game to build?".

## Steps

1. **Read** the inputs. Nothing already settled gets re-proposed, and a `REJECTED` entry comes
   back only with new information, named.
2. **In a pipeline scope step, propose the complete MVP**: the smallest game that is
   complete, not a prototype and not the whole game. Six floors: a start, a way to win and a
   way to lose, enough levels for ten minutes, a start-and-quit menu (pause if looking away
   can lose it), sound, one look. Nothing on top unless the user asked for the full game and
   described it. A feature the user named in so many words is cut only with a reason said to
   them. The six in full: [the complete MVP](references/complete-mvp.md).
3. **Write it into `design/GAME.md`** under **Current MVP scope** as two lists, **In** and
   **Cut, and why**, and nothing else. "In" covers the six; "Cut" lists everything mentioned
   that is not in, one line each, with the reason and what would bring it back. An empty Cut
   on a description of any ambition means the cut was not made. The example:
   [writing it down](references/complete-mvp.md#writing-it-down).
   When the task has a section "The contract", write the same scope there too, as the JSON
   file it names: every line of "In" as requirements, what this pipeline does not deliver
   included, and `exclusions` left alone. See [the contract](references/contract.md).
4. **Record it** with `design-decision-log` as "The MVP scope", status `PROPOSED`; the session
   given the gate's answer records the approval. Then `design-update-state`: Next is the look.
   See [recording it](references/complete-mvp.md#recording-it).
5. **Triage every other feature** with exactly one verdict: Must-have for MVP, Valuable later,
   Nice-to-have, Distraction, High-risk, Reject. Give the reason and the full cost in the
   scarcest resource: art, animation and audio hours, not C#. Defend the MVP list hardest;
   "the MVP grew this week" is an incident. The table and where each verdict is recorded:
   [triage](references/triage.md).
6. **Challenge infrastructure** before validation, and name the boring Unity-native version
   (Netcode for GameObjects with a host, a JSON save, a ScriptableObject, UI Toolkit,
   Steamworks). Hard-to-retrofit choices go to the `game-director` agent and into
   `design/tech-decisions.md`. Flag art taste and whether it is fun as a human call. See
   [the infrastructure trap](references/infrastructure.md).
7. **Say no well**: verdict first, reason second, and where the energy should go instead —
   usually the current MVP question. Then record it. If the user overrides, one plain
   statement of the risk, then full effort on their call; the override goes in
   `design/decisions.md` too, through `design-decision-log`, with the risk attached, so nobody
   relitigates it from memory.
8. **Reply.** In a scope step, end with the two lists, because the user answers "Is this the
   game to build?" from them. On a revision, change the lists as asked and say what moved.

## Unity CLI commands used

None. This skill writes design documents and does not touch the Unity Editor.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status | `design/STATE.md` |
| Design map, and its Out of scope list | `design/INDEX.md` |
| The game as agreed, and the scope this skill writes | `design/GAME.md` |
| Approved and rejected decisions (Index table only) | `design/decisions.md` |
| Technical decisions | `design/tech-decisions.md` |
| Playtest evidence | `design/prototype-*.md` (named in `INDEX.md`) |
| The six floors, the example, the recording | [references/complete-mvp.md](references/complete-mvp.md) |
| The scope as a contract, when the task asks for one | [references/contract.md](references/contract.md) |
| The verdicts | [references/triage.md](references/triage.md) |
| Infrastructure, and human calls | [references/infrastructure.md](references/infrastructure.md) |
| Where a decision is written | the `design-decision-log` skill |
| Where a cut is recorded outside the MVP | the `design-scope-cut` skill |

## Done checklist

- [ ] The content plan was held to the prototype-first rule.
- [ ] In a scope step, "In" covers all six floors and nothing more than was asked.
- [ ] "Cut, and why" lists everything mentioned that is not in, with a reason and what brings
      it back.
- [ ] When the task asks for a contract, it says the same game as "In", with every must-have
      the pipeline does not deliver still in it and named in the reply.
- [ ] A feature the user named and that was cut has a reason said to them.
- [ ] The scope is a `PROPOSED` entry in `design/decisions.md`, not `APPROVED`.
- [ ] Every other feature has exactly one verdict, recorded where the triage table says.
- [ ] `design/STATE.md` updated via `design-update-state`.
- [ ] The reply ends with the two lists.

## Common mistakes

- Proposing a prototype or one slice when the pipeline asked for a complete first version.
- Proposing the whole game, or a target dressed as a floor: an hour of levels, an options
  screen.
- An empty "Cut" list on an ambitious description.
- Cutting a feature the user named without telling them why.
- Dropping a must-have from the contract, or calling it nice to have, because the pipeline
  does not deliver it: that is the user's call, at the gate.
- Numbering the requirements of a contract again on a revision.
- Counting a new enemy as code only, and missing the model, animations, sounds and balance.
- Absorbing ten small "while we're at it"s without flagging that the MVP grew.
- Letting a dedicated server, a database or a config service in before the game is fun.
- Answering a taste or fun question instead of flagging it as a human call.
- Recording the scope as `APPROVED` before the user answered the gate.
