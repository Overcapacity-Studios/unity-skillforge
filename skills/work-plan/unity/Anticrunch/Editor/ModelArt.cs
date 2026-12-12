// Anticrunch's model tools: a generated 3D model (a .glb) made into a prefab
// the game can place, and the check that the prefab holds up. Copied into the
// game as Assets/Anticrunch/ by the work-plan skill; assets-gen-3d-model runs
// them.
//
// Unity reads no glTF by itself: the project needs the package
// com.unity.cloud.gltfast in Packages/manifest.json. Without it the .glb is a
// plain file and the fit says so.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.ModelFit --output Logs/anticrunch-modelfit.xml -- -anticrunchModel Assets/_Project/Art/Models/Crate/Crate.glb -anticrunchTo Assets/_Project/Prefabs/Props/Crate.prefab -anticrunchHeight 1.2
//
// The model is scaled so that it is -anticrunchHeight units (metres) tall and
// set on a new root with its lowest point at the root's origin and its middle
// above it, so the prefab stands on the ground where it is placed. The root
// gets a collider: -anticrunchCollider box (the default: one box around it),
// capsule (a character), mesh (a convex mesh collider on each part) or none.
// The .glb itself is never changed.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.ModelCheck --output Logs/anticrunch-model.xml -- -anticrunchPrefab Assets/_Project/Prefabs/Props/Crate.prefab -anticrunchHeight 1.2
//
// The check fails on a prefab that does not load, has no mesh with triangles,
// a material that is missing or whose shader this project cannot draw
// (magenta), a missing script, no collider (unless -anticrunchCollider none),
// a height more than a twentieth off -anticrunchHeight, and more triangles
// than -anticrunchTriangles when that is given. Run without their flag, as in
// a run of every test of the project, both do nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Anticrunch.Checks
{
    internal static class Models
    {
        public const string Package = "com.unity.cloud.gltfast";

        public static float Height()
        {
            var value = Args.Value("-anticrunchHeight");
            if (!float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var height) || height <= 0f)
            {
                Assert.Fail("-anticrunchHeight must be the height in units (metres), as in 1.2: the size the game's design gives the thing.");
            }
            return height;
        }

        public static string Collider()
        {
            var kind = (Args.Value("-anticrunchCollider") ?? "box").ToLowerInvariant();
            if (kind != "box" && kind != "capsule" && kind != "mesh" && kind != "none") Assert.Fail("-anticrunchCollider is box, capsule, mesh or none.");
            return kind;
        }

        /// <summary>The box around everything the object draws, in world space; false when it draws nothing.</summary>
        public static bool Bounds(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds();
            var any = false;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (any) bounds.Encapsulate(renderer.bounds);
                else bounds = renderer.bounds;
                any = true;
            }
            return any;
        }

        /// <summary>A mesh's triangles, counted without reading its data (a model's mesh need not be readable).</summary>
        public static int Triangles(Mesh mesh)
        {
            long indices = 0;
            for (var i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
            return (int)(indices / 3);
        }

        public static IEnumerable<Mesh> Meshes(GameObject root) =>
            root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)
                .Concat(root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s => s.sharedMesh))
                .Where(m => m != null);
    }

    public class ModelFit
    {
        [Test]
        public void MakesThePrefab()
        {
            var model = Args.Value("-anticrunchModel");
            if (string.IsNullOrEmpty(model)) Assert.Ignore("No model named (-anticrunchModel <file under Assets/>): nothing to fit.");
            model = ArtFiles.Asset("-anticrunchModel", model);
            var to = Args.Value("-anticrunchTo");
            if (string.IsNullOrEmpty(to) || !to.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) Assert.Fail("Name the prefab to write: -anticrunchTo Assets/_Project/Prefabs/<Folder>/<Name>.prefab.");
            to = ArtFiles.Asset("-anticrunchTo", to);
            var height = Models.Height();
            var collider = Models.Collider();
            if (!File.Exists(ArtFiles.OnDisk(model))) Assert.Fail(model + " does not exist.");

            AssetDatabase.Refresh();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            if (source == null)
            {
                var manifest = Path.Combine(Launch.ProjectFolder, "Packages", "manifest.json");
                var has = File.Exists(manifest) && File.ReadAllText(manifest).Contains("\"" + Models.Package + "\"");
                Assert.Fail(has
                    ? model + ": Unity did not import it as a model. The file is broken or cut short: look at the import's errors in Logs/, and have the model made again."
                    : model + ": Unity did not import it as a model, because the project has no glTF importer. Add \"" + Models.Package + "\" to Packages/manifest.json at the version of PACK/references/unity-versions.md, then run this again.");
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(to));
            try
            {
                var body = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
                body.name = "Model";
                if (!Models.Bounds(root, out var bounds) || bounds.size.y <= 0f) Assert.Fail(model + " draws nothing: it has no mesh.");
                var factor = height / bounds.size.y;
                body.transform.localScale *= factor;
                Models.Bounds(root, out bounds);
                // Its lowest point on the origin, its middle above it.
                body.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                Models.Bounds(root, out bounds);

                if (collider == "box")
                {
                    var box = root.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = bounds.size;
                }
                else if (collider == "capsule")
                {
                    var capsule = root.AddComponent<CapsuleCollider>();
                    capsule.direction = 1;
                    capsule.center = bounds.center;
                    capsule.height = bounds.size.y;
                    capsule.radius = Mathf.Min(bounds.size.y / 2f, Mathf.Max(bounds.size.x, bounds.size.z) / 2f);
                }
                else if (collider == "mesh")
                {
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null))
                    {
                        var part = filter.gameObject.AddComponent<MeshCollider>();
                        part.sharedMesh = filter.sharedMesh;
                        part.convex = true;
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(ArtFiles.OnDisk(to)) ?? ".");
                AssetDatabase.Refresh();
                var saved = PrefabUtility.SaveAsPrefabAsset(root, to, out var ok);
                if (!ok || saved == null) Assert.Fail(to + " could not be saved.");
                var triangles = Models.Meshes(root).Sum(m => Models.Triangles(m));
                Debug.Log($"ANTICRUNCH model fit {to}: from {model}, scaled by {factor:0.####}, {bounds.size.x:0.##} x {bounds.size.y:0.##} x {bounds.size.z:0.##} units (wide, high, deep), {triangles} triangles, collider {collider}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }

    public class ModelCheck
    {
        [Test]
        public void ThePrefabHoldsUp()
        {
            var named = Args.Value("-anticrunchPrefab");
            if (string.IsNullOrEmpty(named)) Assert.Ignore("No prefab named (-anticrunchPrefab <file under Assets/>): nothing to check.");
            var asset = ArtFiles.Asset("-anticrunchPrefab", named);
            var collider = Models.Collider();
            AssetDatabase.Refresh();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(asset);
            if (prefab == null) Assert.Fail(asset + " is not a prefab Unity can load.");

            var problems = new List<string>();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var triangles = Models.Meshes(root).Sum(m => Models.Triangles(m));
                if (triangles == 0) problems.Add("it has no mesh with triangles: the model it was made from is gone or did not import");
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (material == null) problems.Add($"{renderer.name}: a material is missing");
                        else if (material.shader == null || !material.shader.isSupported || material.shader.name == "Hidden/InternalErrorShader")
                        {
                            problems.Add($"{renderer.name}: the material {material.name} has a shader this project cannot draw ({material.shader?.name ?? "none"}): it shows magenta");
                        }
                    }
                }
                if (root.GetComponentsInChildren<Component>(true).Any(c => c == null)) problems.Add("a script on it is missing");
                var has = root.GetComponentsInChildren<Collider>(true).Length > 0 || root.GetComponentsInChildren<Collider2D>(true).Length > 0;
                if (collider != "none" && !has) problems.Add("it has no collider: nothing can stand on it or hit it. Make it with ModelFit, or say -anticrunchCollider none for scenery nothing touches");

                if (Models.Bounds(root, out var bounds))
                {
                    if (!string.IsNullOrEmpty(Args.Value("-anticrunchHeight")))
                    {
                        var height = Models.Height();
                        if (Mathf.Abs(bounds.size.y - height) > height * 0.05f) problems.Add($"it is {bounds.size.y:0.###} units high, not {height:0.###}");
                    }
                    if (Mathf.Abs(bounds.min.y) > Mathf.Max(0.01f, bounds.size.y * 0.02f)) problems.Add($"its lowest point is {bounds.min.y:0.###} units from its origin: placed on the ground it floats or sinks");
                }
                var most = Args.Value("-anticrunchTriangles");
                if (!string.IsNullOrEmpty(most))
                {
                    var limit = ArtFiles.Number("-anticrunchTriangles", "the most triangles the art bible allows this kind of thing");
                    if (triangles > limit) problems.Add($"it has {triangles} triangles, more than the {limit} allowed");
                }
                Debug.Log($"ANTICRUNCH model {asset}: {bounds.size.x:0.##} x {bounds.size.y:0.##} x {bounds.size.z:0.##} units (wide, high, deep), {triangles} triangles, {root.GetComponentsInChildren<Renderer>(true).Length} renderer(s), collider {(has ? "yes" : "no")}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
            if (problems.Count > 0) Assert.Fail(asset + ":\n" + string.Join("\n", problems));
        }
    }
}
