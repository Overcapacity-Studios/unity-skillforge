---
name: unity-build-loop
description: Run an implement-verify-fix loop, one change per verification, instead of writing a large batch of unverified code. Use when an Anticrunch pipeline's build step starts a code or level item, for any multi-step change, when a fix did not work, or when several things fail at once.
metadata:
  version: 0.1.0
---

# Build Loop

Paths written as `PACK/` mean wherever this pack's shared files live: `.unity-skillforge/` in a
game repo (`install.sh`), the sibling `unity-skillforge-pack` folder (`npx skills add`), the
plugin's root directory (plugin install), or `skills/unity-skillforge-pack/` in this repo.

The failure mode this prevents: write four hundred lines, run it, get six errors, fix all six speculatively, run again, get four different errors, and no longer understand the system. Recovery from that state costs more than the original task.

## When to use

- An Anticrunch pipeline's build step starts a `code` or `level` item.
- Implementing any multi-step change.
- A fix did not work on the first try.
- Several things are failing at once.
- Whenever you are tempted to write a lot of code before running anything.

It enforces one change per verification cycle, so failures stay attributable.

## Inputs needed

- The change to make: in an Anticrunch build, the item's spec and its acceptance lines.
- `design/STATE.md`. If **Blocked / broken** already lists a failure, fix that first.
- Whether the user's Editor has the project open (`unity status`). It decides how you verify.

## Steps

The loop:

```
1. Pick the smallest next increment that is independently verifiable
2. Implement only that
3. Run the verification
4. Read the actual output
5. Pass → commit-sized checkpoint, next increment
   Fail → one hypothesis, one change, back to 3
```

The whole discipline is step 5's failure branch. **One hypothesis, one change.** Making three speculative fixes at once means a pass teaches you nothing about which one mattered, and a failure teaches you nothing about which one broke it.

### Sizing an increment

Right-sized: "player moves left and right", "damage reduces health and raises the event", "the save file writes and reads back". Each has an obvious pass/fail.

Too big: "combat system". Too small: "add one field" — the verification overhead exceeds the work.

The test is whether you can state the pass condition in one sentence before you start. If you cannot, the increment is too big.

### Verification is not optional

Every increment ends with something actually executed. In a Unity project, from the project folder:

- **It compiles.** When the user's Editor has the project open with the Pipeline package, `unity recompile --strict`. It is fast, and a warning fails it as an error would.
- **It plays.** The play check, which is also every item's done-check in an Anticrunch build. It plays the first scene of the build's scene list for twenty seconds of game time with scripted input, and fails on a compile error, a scene that does not load, an exception or a `Debug.LogError`. Add `-- -anticrunchScene <scene path>` to play one level: a level the first scene never reaches is not covered otherwise.
- **The tests pass**, when the increment is logic that has them or should: the `qa-run-tests` skill.

Read the exit code of `unity test`, then the report in `Logs/`: `0` all passed, `8` tests failed, `6` no verdict (a compile error, no Unity licence, an Editor crash), `14` timeout. A `6` is not a pass and not a test failure: read the output for which of the three it is.

`unity test` starts its own Editor in batch mode, so it refuses (exit `6`, "already open in a running Editor") while the project is open in the user's Editor. **Never close the user's Editor.** While it is open, use `unity recompile --strict` for compile errors, and say that the play check could not run. An item is not done until the play check has passed: if it cannot run, say so and stop, rather than report the item as working.

If you genuinely cannot run it — no Unity licence on the machine, no `unity` on the path, the Editor open — say so explicitly at that point in the conversation. Do not substitute reading the code carefully for running it and then report the same confidence. Careful reading and passing tests are different claims and the user is entitled to know which one they got. Nothing in this pack has yet run in a licensed Editor: a result you did not see is not a result.

### When stuck

If three cycles pass with no progress, stop looping and change strategy:

- **Re-read the actual error text.** Not your summary of it from two cycles ago. Errors get paraphrased into something more convenient with each retelling.
- **Check the assumption underneath.** Is the file being edited the one being compiled? Is the change actually saved? Is the scene you changed the one in the build's scene list? Is the failing line even reached?
- **Shrink the reproduction.** Strip it to the smallest thing that still fails. The cause is usually obvious at that size.
- **Say you're stuck.** Three failed cycles and a clear description of what you tried is more useful to the user than a fourth guess. It is not a failure to report; it is the correct output of a loop that is not converging.

### Checkpoints

At each passing increment, state what now works and what is next in one line. This gives the user a place to redirect before more is built on a direction they did not want, and it means an interrupted session has a clear resume point.

## Unity CLI commands used

```bash
unity status                 # is the project open in a running Editor?
unity recompile --strict     # compile only, fast; needs the user's Editor open with the Pipeline package
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml -- -anticrunchScene Assets/_Project/Scenes/Level2.unity
```

`unity test` exit codes: `0` all passed, `8` tests failed, `6` no verdict, `14` timeout. It refuses while the project is open in an Editor. A Unity licence must be active on the machine. Running the test suite is the `qa-run-tests` skill.

## Files to read (exact paths)

| Need | Path |
| --- | --- |
| Project status and known failures | `design/STATE.md` |
| The play check's report | `Logs/anticrunch-playcheck.xml` |
| The build's scene list, which the play check starts from | `ProjectSettings/EditorBuildSettings.asset` |
| The play check itself, installed by the plan step | `Assets/Anticrunch/` |
| Running the test suite | the `qa-run-tests` skill |

## Done checklist

- [ ] Each increment had a one-sentence pass condition before it was started.
- [ ] Each increment ended with something executed, and its output was read.
- [ ] Every fix was one hypothesis, one change.
- [ ] The play check passed before the item was called done, or the report says it could not
      run and why.
- [ ] The user's Editor was not closed.
- [ ] No test was disabled to get green.
- [ ] Each passing increment was stated in one line: what works, what is next.

## Common mistakes

- Reporting "should work now" — run it or say you could not.
- Fixing an error you have not read in full.
- Silently expanding scope mid-loop. If you find a second problem, name it and ask whether it is in scope now.
- Disabling a failing test to make the loop green. That is not a pass.
- Closing the user's Editor to make `unity test` run.
- Reading exit `6` as a test failure, or as a pass.
- Treating a clean `unity recompile --strict` as proof that the game plays.
