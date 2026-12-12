# With Anticrunch's generate_model

Part of the `assets-gen-3d-model` skill.

When the session has Anticrunch's `mcp__anticrunch__generate_model` tool (a work item or a
task of an Anticrunch run), use it and not the Meshy MCP server: Anticrunch makes the call,
holds the key and counts the cost against the run's budget. The fit and the check below were
run in Unity 6.3 on models of Meshy's; **how a session follows this section in a run has not
been seen yet**, and neither has such a model drawn in a 3D scene (hard rule 10).

1. **The importer first.** Unity reads no `.glb` by itself. `Packages/manifest.json` must have
   `"com.unity.cloud.gltfast"` at the version `PACK/references/unity-versions.md` pins; add
   the line when it is missing, before the model is made. Without it Anticrunch's answer says
   that the project has no glTF importer, and the file is a plain file in the project.
2. **A concept first.** Ask for a model only of a subject with an approved concept on its line
   of `art/concept/INDEX.md`, and for one seen from behind, cut its turnaround into views
   first (`unity-concept-turnaround`): a model made from them agrees with the concept far better.
3. **Make it**: `subject` the name on the index line, `prompt` what it is (kept in the
   record), `path` under `Assets/_Project/Art/Models/<Subject>/<Subject>.glb` (Unity imports
   only what is under `Assets/`), `texture` left at its default. A call takes a few minutes
   and costs far more than a picture: one model a subject, and again only for a fault you can
   name (a missing limb, the wrong design).
4. **Read the answer.** After writing the file Anticrunch has Unity import the project
   without its window and reads the log. "Unity imported it without an error": go on. Errors
   about the file: it is not used as it is; have it made again. Not imported because the
   project is open in the Editor: the Editor imports it itself; go on, and say that the
   import was not checked. No glTF importer: step 1, then run the fit, which imports it.
5. **Make the prefab.** A generated model has a scale of its own, an origin somewhere inside
   it, no collider, no rig and no animation, and a guessed back. The fit sets it on a root at
   the height the game gives it, standing on its origin, with a collider:

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.ModelFit --output Logs/anticrunch-modelfit.xml -- -anticrunchModel Assets/_Project/Art/Models/Crate/Crate.glb -anticrunchTo Assets/_Project/Prefabs/Props/Crate.prefab -anticrunchHeight 1.2
   ```

   `-anticrunchCollider` is `box` (the default), `capsule` (a character), `mesh` (a convex
   mesh collider on each part) or `none` (scenery nothing touches). The game places the
   prefab, never the `.glb`. A body that moves gets its `Rigidbody` and scripts on the
   prefab's root afterwards.
6. **Check it**, and read what it prints (its size in units, its triangles):

   ```bash
   unity test . --mode EditMode --filter Anticrunch.Checks.ModelCheck --output Logs/anticrunch-model.xml -- -anticrunchPrefab Assets/_Project/Prefabs/Props/Crate.prefab -anticrunchHeight 1.2
   ```

   Exit 0: the prefab loads, has a mesh, materials the project can draw, a collider, the
   height asked for, and stands on its origin. Exit 8: the report says which of those failed.
   Add `-anticrunchTriangles <n>` to hold it to the bible's budget: a model of Meshy's has
   about 30,000 triangles, which is a hero prop's count, not a pebble's. Exit 6: the project
   is open in an Editor, or there is no licence; say that the check did not run.
7. **Record it**: a provenance row in the bible ("Meshy on fal through Anticrunch"; the
   `.gen.json` beside the model names the views it was made from, the cost and how the import
   went), and the model on its subject's line of `art/concept/INDEX.md` under "Made from it".
   Say to the user that it is a starting point: no rig, no animation, a guessed back.
