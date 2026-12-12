# What makes feel, in Unity

Part of the `unity-game-feel-review` skill.

## The forgiveness layer

Players are imprecise, and a game that punishes that reads as unresponsive, not as hard. Each
of these is a few lines:

- **Input buffering.** A jump pressed slightly before landing fires on landing instead of being
  dropped. Keep the time of the press (`Time.time` when `jump.WasPressedThisFrame()`) and jump
  when grounded if it is within about 0.1 to 0.15 s.
- **Coyote time.** Allow a jump for about 0.1 s after walking off a ledge: keep the last time the
  player was grounded (`CharacterController.isGrounded`, or a `Physics2D.OverlapBox` under the
  feet) and accept a press within that window. Players never notice it; they notice its absence.
- **Corner correction.** Nudge the player around a ledge corner it clipped by a few pixels
  instead of stopping it dead. The difference between "tight" and "sticky".
- **Sticky targeting.** A small snap toward the obvious target beats demanding exact aim.

If a movement system has none of these, add them before tuning any number.

## Impact

- **Hitstop.** Freeze both sides for 3 to 8 frames on a heavy hit. Pause the two objects (their
  Animator speed and Rigidbody velocity) for that time; if `Time.timeScale` is used, set it back
  in a `finally` and with unscaled time, or the game stays frozen.
- **Screenshake.** Small, short and decaying, with a global multiplier players can lower
  (Cinemachine's impulse, or an offset on the camera).
- **Knockback and hit flash.** The target visibly reacts: a white flash for 2 to 3 frames (a
  material property or a `SpriteRenderer.color`) is cheap and very effective.
- **Layered sound.** A whoosh, a thud and a material layer, through `AudioSource.PlayOneShot`.

## Response curves

Instant acceleration feels robotic; slow acceleration feels floaty. Good-feeling characters
have asymmetric values:

- acceleration and deceleration that differ, by genre;
- stronger gravity on the way down than up (`Rigidbody2D.gravityScale` raised while falling, or
  an extra downward force in 3D), so a jump is snappy, not mushy;
- variable jump height: let go early, rise less.

Keep them in a tuning ScriptableObject (`core-scriptable-object-data`): feel is found by
playing, and a value that needs a recompile per try will not get tried enough.

## Camera

Camera problems are often mistaken for character problems. Check that it:

- leads the direction of movement rather than trailing it (Cinemachine's lookahead);
- has a dead zone, so a small move does not shake the screen;
- follows with damping rather than locked hard to the player;
- pulls back at speed, so the player can see what is ahead (`3d-cinemachine-camera`).

## Animation and commitment

- **Cancel windows.** When can a recovery be interrupted? Too rigid feels unfair; too loose
  takes the weight out of committing.
- **Anticipation frames.** A wind-up before an attack makes it readable.
- **Animation must not gate logic.** The hitbox follows the state, not an Animator clip event
  alone; coupling them makes both harder to tune.

## Mapping a complaint

| Complaint | Usually |
| --- | --- |
| "Floaty" | Gravity too low, or no stronger gravity on the way down |
| "Unresponsive" | No input buffer, or an animation gating input |
| "Weightless hits" | No hitstop, no hit flash, thin sound |
| "Sticky" / "clunky" | No corner correction, too much deceleration |
| "Hard in a bad way" | No coyote time, no forgiveness layer at all |

Change one value at a time and have the user play it. A plausible argument for a value is worth
less than ten seconds of playing it.
