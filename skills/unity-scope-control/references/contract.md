# The contract

Part of the `unity-scope-control` skill.

When a pipeline step's task has a section "The contract", the scope is written twice: as the
two lists in `design/GAME.md`, for the user to read, and as the JSON file the task names
(`design/CONTRACT.json`), which the run is held to. The task gives the file's form, the tier
to take and what the pipeline delivers. With no such section, write no contract.

The two say the same game: every line of "In" is one or more requirements, and nothing is in
one and not in the other.

- **One requirement, one thing**, in the user's words where they had words for it. Split
  "jump, throw, hit and pick-up sounds; one music loop" into sounds and music: they need
  different capabilities, and one may be left out without the other.
- **`mustHave`** is true for the six floors and for what the user named in so many words. It
  is their list, not a place to look safe in.
- **`capability`** is what the thing really needs. A hero the user wants as a 3D model needs
  `art-3d`, whatever this pipeline can make.
- **`accept`** is what somebody could check in the running game: "falling restarts the level",
  not "the restart feels good".
- **`tier`** is how finished the game is to be, not how big. A `prototype` is still the
  complete game of the six floors; its looks are not held to the approved picture.
- **What the pipeline does not deliver stays in**, as the must-have it is. Say in your reply
  that it is not delivered, and what you would do: go without it, or change it into something
  that is. Anticrunch lists it at the question, and the user decides there. Dropping it,
  calling it nice to have or giving it another capability takes that decision from them.
- **`exclusions` is never yours to write.** It holds what the user agreed to leave out. "Cut,
  and why" is your proposal and stays in `design/GAME.md`.
- **On a revision**, change what was asked and keep every other requirement as it is, id and
  all. Never number them again: the plan and every later check name them by id.

Anticrunch checks the file when the step ends. When something in it is wrong the session is
told once, with everything that is wrong, and has one go at putting it right.
