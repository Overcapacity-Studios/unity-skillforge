# Characters that move, in Unity

Unity's notes for the shared `character-motion` skill (`game-agent-skills`), which says which of
three ways a game's characters get their motion. Unity's first target is 2D, so here:

| Way | In Unity | Status |
| --- | --- | --- |
| (b) A sprite sheet made by `generate_image` | the default for a 2D character | built, run in Unity 6.3 |
| (c) A free CC0 pack, through Anticrunch's `get_asset_pack` | the fallback when (b) fails twice, and for tilesets | the tool is Anticrunch's; the import is `2d-sprite-import` |
| (a) A rigged 3D model, `generate_model` with `rig: true` | not for Unity yet: its first target is 2D | not built here |

## (b) The sheet

One call, never one per frame. The prompt that was proven (phase 10 of Anticrunch's full-game
plan: the character held in all eight frames) is, with the character named by `subject`:

> The same character as in the reference picture, drawn eight times as the eight frames of one
> smooth walk cycle, seen exactly from the side and facing right, in a grid of four columns and
> two rows read left to right, top row first: 1. contact, right foot forward touching the
> ground, left foot behind; 2. down, weight on the right foot, body at its lowest, knees bent;
> 3. passing, left leg swinging past the right, body rising; 4. up, on the toes of the right
> foot, body at its highest, left leg reaching forward; 5. contact, left foot forward touching
> the ground, right foot behind; 6. down, weight on the left foot, body at its lowest;
> 7. passing, right leg swinging past the left; 8. up, on the toes of the left foot, right leg
> reaching forward. Arms swing opposite to the legs. Each frame differs from the one before by
> a small, even step, so that played in a loop the walk is smooth. The same size, proportions,
> colours and clothes in every frame, each frame whole and centred inside its own cell of the
> grid, the feet of every frame on the same height within its cell, wide empty gaps between
> cells. No ground, no shadow, no text, no numbers, no border, no grid lines.

`size: wide`, `quality: high`, `transparent: true`, `subject: <the character>`; about $0.05.
Then the sprite clip (`2d-sprite-animation`, "From a generated sheet") with `-anticrunchGrid 4x2`
and `-anticrunchFps 12`. A run is the same prompt with "run" and a longer stride; a jump or an
attack is a sheet of its own, not looping.

Judge the sheet by what the clip prints and draws (`-anticrunchShots`): every frame the same
character, the legs alternating, heights within a few pixels (the down and up poses differ, as
they should). A frame drawn at another size, a missing limb or two frames that are the same
picture: make it again once, then fall back to (c).

## (c) A pack

`mcp__anticrunch__get_asset_pack` downloads only from sites whose every asset is CC0 (Kenney,
Poly Haven, ambientCG) and lists each pack in `LICENSES.md` at the project's root. For a 2D
game, Kenney's character and platformer packs (its 2D character sprites, Pixel Platformer,
Platformer Pack Redux) have animated characters and tilesets in one style. Give `keep`: the
pack's PNG folder the game needs, not the whole pack. Unpack outside `Assets/` (as
`art-source/packs/<pack>/`) and bring the sprites in with `2d-sprite-import` or, for frames of
one animation, `SpriteFit` with `-anticrunchGrid` and then a clip by `2d-sprite-animation`. A
pack's frames are already one style, so they need no prompt; they are not the game's own look,
so the art bible says whether the game takes them. Add the provenance row of
`asset-licensing.md` too: CC0, the pack's page, the date.
