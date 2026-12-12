# The findings of a playtest

Part of the `unity-game-feel-review` skill.

Write the file your brief names, `.anticrunch/work/playtest-<n>/findings.json`, as JSON and
nothing else. Each finding becomes a work item: a fresh builder builds it from its own words,
and a reviewer that did not build it judges it against its `accept` lines.

```json
{
  "items": [
    {
      "id": "jump-buffer",
      "title": "A jump pressed just before landing still jumps",
      "kind": "code",
      "spec": "PlayerMover.cs jumps only when Jump was pressed in the frame the player is grounded (line 41), so a press 50 ms before landing is lost. Keep the time of the last Jump press and jump on landing if it is within 0.12 s. Keep the jump height and the run speed as they are.",
      "accept": [
        "PlayerMover.cs keeps the time of a Jump press and jumps on landing within 0.12 s of it",
        "A jump pressed on the ground still jumps at once, at the same height as before"
      ]
    }
  ]
}
```

- **At most six**, the ones a player would notice most first. Six small findings are not better
  than two that matter.
- **One finding is one item**: one change, in words a builder who cannot ask you can follow. Say
  what is wrong, where you saw it (a frame by its path, or a file and a line), what to change,
  and what must not be touched.
- **`id`**: lowercase words and hyphens, not the id of an item already built.
- **`kind`** is one of the build's kinds your brief lists: `code` for a rule or a value, `level`
  for a layout that makes the camera or a jump fail. A kind the brief does not list fails the
  whole file.
- **`accept`** lines a reviewer can check from a picture or the code, never "it feels good".
- **`{ "items": [] }`** when nothing on the list fails. That is a good result, not a lazy one.

A findings file that cannot be read is asked for once more, then let go: the run never stops
for a playtest. So write it once, correctly.
