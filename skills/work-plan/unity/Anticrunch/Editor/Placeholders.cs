// Anticrunch's placeholder audit: what still stands in for the game's art.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill. Do not
// edit it in the game. Anticrunch runs it after the build's playtest:
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.Placeholders --output Logs/anticrunch-audit.xml -- -anticrunchAudit || exit 10
//
// It changes nothing in the project. It opens every scene of the build's
// scene list, one at a time, and finds:
//
// - an object named PH_... (a placeholder, by the pack's hard rule 8);
// - anything a scene uses, itself or through a prefab, a material or another
//   asset it names, that lies under Assets/_Project/Prototype/ or whose file
//   is named PH_...;
// - a renderer drawn with one of Unity's own shapes or sprites with no
//   picture of the project's on it: a primitive mesh (Cube, Sphere...) whose
//   material has no texture, Unity's default material, or one of Unity's
//   own sprites (built in, or in a com.unity package: the Square, Circle and
//   Capsule of GameObject > 2D Object > Sprites).
//
// A line of design/allowed-placeholders.txt (an id, then " — " and the
// reason) lets one finding stand: it moves to `allowed`. What a script loads
// by name (Resources.Load) is not seen.
//
// It also looks for each asset of .anticrunch/assets.json, the list
// Anticrunch keeps of what was planned, made and taken from a pack: whether
// its file is there, whether the game has it under Assets/ (the file itself,
// or one of the same name, as the sprite fit writes; a PH_ file or one under
// Assets/_Project/Prototype/ is a placeholder, never the asset), and whether a stand-in
// of its name is still in the game. What it saw goes into the report's
// `assets`; Anticrunch writes it into the list, and this check never does.
//
// The report (version 1) is .anticrunch/work/audit/placeholders.json. The
// check passes when it found nothing, and fails with findings, or with the
// report's `error` when it could not audit: `|| exit 10` gives Anticrunch the
// audit's exit code. Run without -anticrunchAudit, as in a run of every test
// of the project, it does nothing: a game is built on placeholders first.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Anticrunch.Checks
{
    public class Placeholders
    {
        public const string ReportFile = ".anticrunch/work/audit/placeholders.json";
        public const string AllowFile = "design/allowed-placeholders.txt";
        public const string AssetsFile = ".anticrunch/assets.json";
        public const string Prototype = "Assets/_Project/Prototype/";
        private const int Most = 500;

        [Serializable]
        public class Finding
        {
            public string id;
            public string where;
            public string what;
            public string why;
            public string subject;
        }

        [Serializable]
        public class Allowed
        {
            public string id;
            public string reason;
        }

        [Serializable]
        public class Seen
        {
            public string id;
            public string importStatus;
            public bool placeholder;
            public bool placeholderSaid;
        }

        [Serializable]
        public class Report
        {
            public int version = 1;
            public List<Finding> findings = new List<Finding>();
            public List<Allowed> allowed = new List<Allowed>();
            public List<Seen> assets = new List<Seen>();
            public string error;
        }

        [Serializable]
        private class Manifest
        {
            public ManifestAsset[] assets;
        }

        [Serializable]
        private class ManifestAsset
        {
            public string id;
            public string path;
            public string kind;
            public string source;
        }

        [Test]
        public void ListsThePlaceholders()
        {
            if (!Args.Has("-anticrunchAudit")) Assert.Ignore("No -anticrunchAudit: the audit is Anticrunch's to run.");
            var project = Directory.GetParent(Application.dataPath).FullName;
            Report report;
            try
            {
                report = Audit(project);
            }
            catch (Exception e) when (!(e is AssertionException))
            {
                report = new Report { error = "the audit could not run: " + e.Message };
            }
            Write(project, report);
            if (report.error != null) Assert.Fail(report.error);
            if (report.findings.Count > 0)
            {
                Assert.Fail($"{report.findings.Count} placeholders are still in the game: see {ReportFile}.\n" +
                    string.Join("\n", report.findings.Take(20).Select(f => $"- {f.id}: {f.what} ({f.why})")));
            }
        }

        public static Report Audit(string project)
        {
            var allowed = ReadAllowed(project);
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
            if (scenes.Count == 0) throw new InvalidOperationException("no scene is in the build's scene list");
            var found = new SortedDictionary<string, Finding>(StringComparer.Ordinal);
            var before = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var path in scenes)
                {
                    var name = Path.GetFileNameWithoutExtension(path);
                    foreach (var used in AssetDatabase.GetDependencies(path, true).Where(IsPlaceholderAsset))
                    {
                        var id = Path.GetFileNameWithoutExtension(used);
                        Add(found, id, path, $"{used} is used", used.StartsWith(Prototype, StringComparison.OrdinalIgnoreCase)
                            ? "it lies in Assets/_Project/Prototype/, where placeholders are kept"
                            : "its name starts with PH_, the mark of a placeholder", id);
                    }
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var each in root.GetComponentsInChildren<Transform>(true))
                        {
                            var go = each.gameObject;
                            var label = $"{name}:{PathOf(each)}";
                            if (go.name.StartsWith("PH_", StringComparison.OrdinalIgnoreCase))
                            {
                                Add(found, label, path, $"the object {go.name}", "its name starts with PH_, the mark of a placeholder", go.name);
                                continue;
                            }
                            var why = EngineStandIn(go);
                            if (why != null) Add(found, label, path, $"the object {go.name}", why, go.name);
                        }
                    }
                }
            }
            finally
            {
                try
                {
                    EditorSceneManager.RestoreSceneManagerSetup(before);
                }
                catch (ArgumentException)
                {
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                }
            }
            var report = new Report();
            foreach (var finding in found.Values)
            {
                if (allowed.TryGetValue(finding.id, out var reason))
                {
                    report.allowed.Add(new Allowed { id = finding.id, reason = reason });
                    continue;
                }
                if (report.findings.Count < Most) report.findings.Add(finding);
            }
            foreach (var id in allowed.Keys.Where(id => !found.ContainsKey(id))) Debug.Log("ANTICRUNCH allowed but not found: " + id);
            report.assets = SeeAssets(project, report.findings);
            Debug.Log($"ANTICRUNCH placeholders: {report.findings.Count} found, {report.allowed.Count} allowed, in {scenes.Count} scenes");
            return report;
        }

        private static void Add(SortedDictionary<string, Finding> found, string id, string scene, string what, string why, string subject)
        {
            if (found.TryGetValue(id, out var known))
            {
                if (!known.where.Contains(scene)) known.where = Cut(known.where + ", " + scene);
                return;
            }
            found[id] = new Finding { id = Cut(id, 200), where = scene, what = Cut(what), why = Cut(why), subject = Cut(Spoken(subject)) };
        }

        private static string Cut(string text, int most = 500) => text.Length <= most ? text : text.Substring(0, most - 3) + "...";

        /// <summary>A placeholder's subject, as the thing it stands for: "PH_Player_2" is "player".</summary>
        public static string Spoken(string name)
        {
            var text = Regex.Replace(name, "^PH[_ -]", "", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"(?<=[a-z])(?=[A-Z])", " ");
            text = Regex.Replace(text, @"[_\s.-]+", " ").Trim().ToLowerInvariant();
            return Regex.Replace(text, @"\s*\d+$", "");
        }

        private static string Relative(string project, string path) =>
            path.Substring(project.Length).TrimStart('/', '\\').Replace('\\', '/');

        public static bool IsPlaceholderAsset(string path) =>
            path.StartsWith(Prototype, StringComparison.OrdinalIgnoreCase) ||
            (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(path).StartsWith("PH_", StringComparison.OrdinalIgnoreCase));

        private static string PathOf(Transform each)
        {
            var parts = new List<string>();
            for (var t = each; t != null; t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }

        private static bool BuiltIn(UnityEngine.Object asset)
        {
            if (asset == null) return false;
            var path = AssetDatabase.GetAssetPath(asset);
            return path.StartsWith("Library/unity default resources") || path.StartsWith("Resources/unity_builtin_extra");
        }

        /// <summary>
        /// A sprite of Unity's own: built into the Editor, or shipped in one of Unity's packages, as the
        /// Square, Circle and Capsule of GameObject &gt; 2D Object &gt; Sprites (com.unity.2d.sprite). Only
        /// sprites: a material of a Unity package (URP's Sprite-Lit-Default) draws the game's pictures.
        /// </summary>
        public static bool UnitySprite(string path) =>
            path.StartsWith("Library/unity default resources") || path.StartsWith("Resources/unity_builtin_extra") ||
            path.StartsWith("Packages/com.unity.", StringComparison.OrdinalIgnoreCase);

        /// <summary>Why a renderer of the object is one of Unity's own stand-ins, or null.</summary>
        public static string EngineStandIn(GameObject go)
        {
            var sprite = go.GetComponent<SpriteRenderer>();
            if (sprite != null && sprite.enabled && sprite.sprite != null && UnitySprite(AssetDatabase.GetAssetPath(sprite.sprite)))
            {
                return $"it is drawn with Unity's own sprite {sprite.sprite.name}, no picture of the game's";
            }
            var renderer = go.GetComponent<MeshRenderer>();
            // Not `?.`: a missing component is a Unity object that only == null knows to be none.
            var filter = go.GetComponent<MeshFilter>();
            var mesh = filter != null ? filter.sharedMesh : null;
            if (renderer == null || !renderer.enabled || mesh == null) return null;
            var materials = renderer.sharedMaterials.Where(m => m != null).ToList();
            if (materials.Count == 0) return "it has no material: Unity draws it in magenta";
            if (materials.Any(BuiltIn)) return $"it is drawn with Unity's default material {materials.First(BuiltIn).name}";
            if (BuiltIn(mesh) && materials.All(m => !Textured(m)))
            {
                return $"it is Unity's own {mesh.name} with a flat colour and no picture of the game's on it";
            }
            return null;
        }

        private static bool Textured(Material material) =>
            material.GetTexturePropertyNames().Any(name => material.GetTexture(name) != null);

        /// <summary>{id: reason} from design/allowed-placeholders.txt; # starts a comment.</summary>
        public static Dictionary<string, string> ReadAllowed(string project)
        {
            var allowed = new Dictionary<string, string>(StringComparer.Ordinal);
            var path = Path.Combine(project, AllowFile);
            if (!File.Exists(path)) return allowed;
            var number = 0;
            foreach (var line in File.ReadAllLines(path))
            {
                number++;
                var text = line.Trim().TrimStart('\uFEFF');
                if (text.Length == 0 || text.StartsWith("#")) continue;
                var match = Regex.Match(text, @"^(.+?)\s+(?:—|--)\s+(.+)$");
                if (!match.Success) throw new InvalidOperationException($"{AllowFile} line {number} is not '<id> — <reason>': {text}");
                allowed[match.Groups[1].Value] = $"{match.Groups[2].Value.Trim()} ({AllowFile} line {number})";
            }
            return allowed;
        }

        /// <summary>
        /// What the audit saw of each asset of the list. `imported`: the game has it under Assets/, as a
        /// file that is no placeholder (a PH_ file or one under Assets/_Project/Prototype/ never counts).
        /// `not-imported`: the file is there and the game has nothing of it. `missing`: it was made,
        /// and its file is gone. `placeholder` while a stand-in of its name is found, and false once
        /// it is in the game without one.
        /// </summary>
        public static List<Seen> SeeAssets(string project, List<Finding> findings)
        {
            var seen = new List<Seen>();
            var path = Path.Combine(project, AssetsFile);
            if (!File.Exists(path)) return seen;
            Manifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"{AssetsFile} cannot be read ({e.Message}): put it back as it was in the last commit, then audit again");
            }
            var subjects = new HashSet<string>(findings.Select(f => f.subject));
            var inGame = new HashSet<string>(
                Directory.Exists(Path.Combine(project, "Assets"))
                    ? Directory.GetFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories)
                        .Where(f => !f.EndsWith(".meta") && !IsPlaceholderAsset(Relative(project, f)))
                        .Select(f => Spoken(Path.GetFileNameWithoutExtension(f)))
                    : Enumerable.Empty<string>());
            foreach (var asset in manifest?.assets ?? new ManifestAsset[0])
            {
                if (asset == null || string.IsNullOrEmpty(asset.id) || string.IsNullOrEmpty(asset.path) || asset.kind == "concept") continue;
                var full = Path.GetFullPath(Path.Combine(project, asset.path));
                if (!full.StartsWith(Path.GetFullPath(project))) continue;
                var one = new Seen { id = asset.id };
                var names = new[] { Spoken(Path.GetFileNameWithoutExtension(asset.path)), Spoken(asset.id.Split('/').Last()) };
                var there = File.Exists(full) || Directory.Exists(full);
                if (!there)
                {
                    if (asset.source != "planned") one.importStatus = "missing";
                }
                else if ((asset.path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) && !IsPlaceholderAsset(asset.path)) || names.Any(inGame.Contains))
                {
                    one.importStatus = "imported";
                }
                else
                {
                    one.importStatus = "not-imported";
                }
                if (names.Any(subjects.Contains))
                {
                    one.placeholder = true;
                    one.placeholderSaid = true;
                }
                else if (one.importStatus == "imported")
                {
                    one.placeholderSaid = true;
                }
                if (one.importStatus != null || one.placeholderSaid) seen.Add(one);
            }
            return seen;
        }

        public static void Write(string project, Report report)
        {
            var path = Path.Combine(project, ReportFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var json = JsonUtility.ToJson(report, true);
            // JsonUtility has no null: what was not seen is left out, as the runner reads the report.
            json = Regex.Replace(json, ",\\s*\"error\": \"\"", "");
            json = Regex.Replace(json, "\"importStatus\": \"\",\\s*", "");
            json = Regex.Replace(json, ",\\s*\"placeholder\": (true|false),\\s*\"placeholderSaid\": false", "");
            json = Regex.Replace(json, ",\\s*\"placeholderSaid\": true", "");
            File.WriteAllText(path, json + "\n");
        }
    }
}
