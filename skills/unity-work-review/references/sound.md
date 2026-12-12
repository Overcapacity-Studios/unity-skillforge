# A sound item

Part of the `unity-work-review` skill.

An `audio` item comes with no pictures: there is nothing to see, and you cannot hear. Nobody
in the run can. So you do not judge whether a sound is right; you judge what can be measured
and read, and you say plainly that it was not heard.

- **The files.** Each sound the spec lists exists where the acceptance lines say, in the
  format the game wants: a short sound is a mono WAV under `Assets/_Project/Audio/SFX/`, music
  an Ogg Vorbis under `Assets/_Project/Audio/Music/`. An MP3 under `audio/source/` is the
  generator's original, not the game's sound.
- **`audio/AUDIO.md`.** One row per sound with its length and level, and the command that
  made it. Hold the numbers to the acceptance lines and to sense: a jump sound of four
  seconds, a sound at -30 dB, music that says "loops: no".
- **Measure one yourself** when a row looks wrong or is missing. This writes nothing:

  ```bash
  "$FFMPEG_BIN" -hide_banner -nostats -i Assets/_Project/Audio/SFX/Jump.wav -af volumedetect -f null -
  ```

  `Duration`, the `Stream` line (mono or stereo, 44,100 Hz) and `max_volume` are the facts.
- **A loop loops.** In Unity a clip does not loop by itself: the `AudioSource` that plays the
  music does. Read the code or the scene: `loop` is set on that source.
- **It is played.** Read the changed code: the clip is referenced (a serialized field set in
  the prefab or the scene, or a ScriptableObject) and played on the event the spec names. A
  file nothing plays fails the line that says it is heard in the game.
- **What it was asked to be.** The `.gen.json` beside each original under `audio/source/` has
  the prompt. A prompt for a "deep cinematic boom" in a game `design/GAME.md` calls gentle is
  a finding you can make without ears.

End the notes of a `pass` with "Not heard by anyone: whether the sounds suit the game is for
the user." That sentence is true of every sound item and the user needs to read it.
