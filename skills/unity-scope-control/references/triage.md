# Feature triage

Part of the `unity-scope-control` skill.

Every incoming feature gets exactly one verdict:

| Verdict | Meaning |
|---|---|
| **Must-have for MVP** | The core question of "is this fun?" cannot be answered without it. This list should be brutally short — single digits. |
| **Valuable later** | Real value, wrong time. Goes under "Cut, and why" in `design/GAME.md`, or under **Out of scope** in `design/INDEX.md` the way `design-scope-cut` records a cut, with the condition that unlocks it. |
| **Nice-to-have** | Would not change a purchase or retention decision. Recorded the same way, last. |
| **Distraction** | Costs attention now and contributes nothing to the current question. Named as such, out loud. |
| **High-risk** | Might be great, could sink weeks — needs a time-boxed spike before it may even enter the list as anything else. |
| **Reject** | Fights the pillars or the genre, or its cost cannot fit this team in any version. Record it as `REJECTED` with `design-decision-log`, with reasons, so it stays rejected. |

Deliver the verdict with the reason and the cost in the scarcest resource. And count the full
cost: a "simple" feature request is usually code-simple and content-expensive — one new enemy
is a model or a sprite sheet, animations, sounds, balance passes, and a bug surface, not an
afternoon of C#. Art, animation, and audio hours are the binding constraint on a small team
long before programmer hours are.

The MVP list itself is the thing to defend hardest. Scope creep rarely arrives as a big ask;
it arrives as ten small "while we're at it"s. Re-read the must-have list when any of them
lands, and treat "the MVP grew this week" as an incident worth flagging, not a drift to absorb.
