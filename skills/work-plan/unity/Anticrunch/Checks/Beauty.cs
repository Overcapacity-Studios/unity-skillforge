// Anticrunch's beauty pictures: what the final look check of a Polished MVP
// is judged by. Copied into the game as Assets/Anticrunch/ by the work-plan
// skill. Do not edit it in the game. Anticrunch runs it; nobody else needs to:
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.Beauty --output Logs/anticrunch-beauty.xml -- -anticrunchItem <item id>
//
// For each scene of the build's scene list, the first four, it loads the
// scene alone and lets it run for a second with nobody pressing anything,
// then photographs it at 1920 x 1080 without the interface, from three to
// five views (.anticrunch/work/<item id>/beauty/<Scene>-<n>.png), and once
// with it (hud/<Scene>.png; for the scene the play-through plays in, that is
// the HUD over play, taken when play is first counted). The views: the scene's own cameras whose names
// have AnticrunchBeauty in them (a level item places two or three, switched
// off), the player's camera as it is, then the whole of what the scene draws,
// a nearer look at the middle of the player's view, and the left and right of
// the scene. A view almost the same as one kept is left out, and so is one of
// a single colour unless the scene has no three better; beauty/views.txt says
// what made each picture.
//
// Then it plays the game's play-through as the states check does, at
// 1920 x 1080, into the same folder: screens/<state>.png, each screen the
// play-through reaches and the HUD over play. A scene with fewer than three
// views fails it.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Anticrunch.Checks
{
    public class Beauty
    {
        public const int Width = 1920;
        public const int Height = 1080;
        public const int MostScenes = 4;
        public const int FewestViews = 3;
        public const int MostViews = 5;

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator TakesTheBeautyPictures()
        {
            var item = Args.Value("-anticrunchItem");
            if (string.IsNullOrEmpty(item) || Args.Has("-anticrunchUi")) Assert.Ignore("No item named (-anticrunchItem): nothing to photograph.");
            if (item.StartsWith(".") || item.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Assert.Fail("Name the item by its id: -anticrunchItem <item id>.");
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Fail("There is no graphics device: the Editor was started with -nographics and draws nothing.");
            }
            var work = Path.Combine(Launch.ProjectFolder, ".anticrunch", "work", item);
            foreach (var old in new[] { "beauty", "hud", "screens" }.Select(name => Path.Combine(work, name)).Where(Directory.Exists))
            {
                Directory.Delete(old, true);
            }
            Directory.CreateDirectory(Path.Combine(work, "beauty"));
            Directory.CreateDirectory(Path.Combine(work, "hud"));
            var log = new List<string>();
            var short_ = new List<string>();
            var scenes = Scenes();
            if (scenes.Count > MostScenes) log.Add($"{scenes.Count} scenes: the first {MostScenes} are photographed, the others not");
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (var scene in scenes.Take(MostScenes))
                {
                    yield return Launch.Scene(scene);
                    var name = Path.GetFileNameWithoutExtension(scene);
                    using (var panels = new Pictures.PanelsAt(Width, Height))
                    {
                        for (var i = 0; i < 60; i++)
                        {
                            panels.Follow();
                            yield return null;
                        }
                        Pictures.Save(Pictures.Take(Width, Height, panels), Path.Combine(work, "hud", name + ".png"));
                    }
                    var kept = Views(name, work, log);
                    if (kept < FewestViews) short_.Add($"{name} ({kept})");
                }
            }
            finally
            {
                Time.captureDeltaTime = 0f;
            }
            File.WriteAllText(Path.Combine(work, "beauty", "views.txt"), string.Join("\n", log) + "\n");
            Flow flow = null;
            yield return StatesRun.Play(work, Width, Height, f => flow = f);
            // The HUD over play, as the play-through reached it, is the HUD picture of the scene it was played in:
            // a scene that opens on its title had only its title in the picture taken after loading.
            var play = flow.screens.FirstOrDefault(s => s.state == "play" && s.held && s.read);
            var over = play == null ? null : Path.Combine(work, "hud", play.scene + ".png");
            if (over != null && File.Exists(over) && File.Exists(Path.Combine(work, "screens", "play.png")))
            {
                File.Copy(Path.Combine(work, "screens", "play.png"), over, true);
                log.Add($"hud/{play.scene}.png: the HUD over play, as the play-through reached it");
            }
            else
            {
                // Said, not hidden: the HUD pictures are then each scene a second after it loaded, a title perhaps.
                var seen = flow.screens.FirstOrDefault(s => s.state == "play");
                log.Add(seen == null
                    ? "hud: the play-through never reached play, so each hud/<Scene>.png is the scene a second after it loaded, not the HUD over play"
                    : $"hud: play showed no element named hud, so hud/{seen.scene}.png is the scene a second after it loaded, not the HUD over play");
            }
            File.WriteAllText(Path.Combine(work, "beauty", "views.txt"), string.Join("\n", log) + "\n");
            Debug.Log($"ANTICRUNCH beauty {item}: {scenes.Count} scenes, {flow.screens.Count} screens");
            if (short_.Count > 0) Assert.Fail($"Fewer than {FewestViews} views of {string.Join(", ", short_)}: see beauty/views.txt.");
        }

        /// <summary>The build's scenes, Anticrunch's test scene left out.</summary>
        private static List<string> Scenes()
        {
#if UNITY_EDITOR
            var scenes = UnityEditor.EditorBuildSettings.scenes
                .Where(s => s.enabled && !Path.GetFileName(s.path).StartsWith("InitTestScene"))
                .Select(s => s.path).ToList();
#else
            var scenes = Enumerable.Range(0, SceneManager.sceneCountInBuildSettings).Select(SceneUtility.GetScenePathByBuildIndex).ToList();
#endif
            if (scenes.Count == 0) Assert.Fail("No scene is in the build's scene list.");
            return scenes;
        }

        /// <summary>Takes the views of the scene now loaded, keeps three to five, and says how many it kept.</summary>
        private static int Views(string scene, string work, List<string> log)
        {
            var player = Camera.allCameras.Where(c => c.targetTexture == null).OrderByDescending(c => c.depth).FirstOrDefault();
            if (player == null) Assert.Fail($"{scene} has no camera that draws to the screen.");
            var placed = Resources.FindObjectsOfTypeAll<Camera>()
                .Where(c => c.gameObject.scene.IsValid() && c.name.Contains("AnticrunchBeauty")).OrderBy(c => c.name).ToList();
            var camera = new GameObject("AnticrunchBeautyView").AddComponent<Camera>();
            camera.CopyFrom(player);
            camera.enabled = false;
            var kept = new List<(string what, Color32[] samples)>();
            var flat = new List<(string what, Texture2D picture)>();
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            try
            {
                var candidates = new List<(string what, System.Action place)>();
                foreach (var one in placed.Take(MostViews - 2))
                {
                    var from = one;
                    candidates.Add(($"the scene's camera {from.name}", () => camera.CopyFrom(from)));
                }
                candidates.Add(("the player's camera", () => camera.CopyFrom(player)));
                var bounds = Drawn();
                if (bounds.HasValue)
                {
                    var b = bounds.Value;
                    candidates.Add(("the whole scene", () => Frame(camera, player, b.center, b.size)));
                    candidates.Add(("nearer, the middle of the player's view", () =>
                        Frame(camera, player, player.transform.position, Size(player) * 0.6f)));
                    candidates.Add(("the left of the scene", () =>
                        Frame(camera, player, b.center - new Vector3(b.size.x / 4f, 0f, 0f), new Vector3(b.size.x / 2f, b.size.y, b.size.z))));
                    candidates.Add(("the right of the scene", () =>
                        Frame(camera, player, b.center + new Vector3(b.size.x / 4f, 0f, 0f), new Vector3(b.size.x / 2f, b.size.y, b.size.z))));
                }
                foreach (var (what, place) in candidates)
                {
                    if (kept.Count >= MostViews) break;
                    place();
                    camera.enabled = true;
                    Pictures.Clear(target);
                    Pictures.Draw(camera, target);
                    camera.enabled = false;
                    var picture = Pictures.Read(target);
                    Pictures.Opaque(picture);
                    var samples = Pictures.Samples(picture);
                    if (Pictures.OneColour(samples))
                    {
                        flat.Add((what, picture));
                        continue;
                    }
                    if (kept.Any(k => Pictures.Alike(k.samples, samples)))
                    {
                        log.Add($"{scene}: {what} left out, almost the same as one kept");
                        Object.Destroy(picture);
                        continue;
                    }
                    kept.Add((what, samples));
                    Pictures.Save(picture, Path.Combine(work, "beauty", $"{scene}-{kept.Count}.png"));
                    log.Add($"{scene}-{kept.Count}.png: {what}");
                }
                // A scene that draws little: its pictures of one colour make up three.
                foreach (var (what, picture) in flat)
                {
                    if (kept.Count >= FewestViews)
                    {
                        log.Add($"{scene}: {what} left out, all one colour");
                        Object.Destroy(picture);
                        continue;
                    }
                    kept.Add((what, null));
                    Pictures.Save(picture, Path.Combine(work, "beauty", $"{scene}-{kept.Count}.png"));
                    log.Add($"{scene}-{kept.Count}.png: {what}, all one colour, kept for want of better");
                }
                flat.Clear();
            }
            finally
            {
                foreach (var (_, picture) in flat) Object.Destroy(picture);
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(camera.gameObject);
            }
            return kept.Count;
        }

        /// <summary>The box around everything the scene draws, or null when it draws nothing.</summary>
        private static Bounds? Drawn()
        {
            Bounds? all = null;
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy))
            {
                if (renderer.bounds.size == Vector3.zero) continue;
                if (all == null) all = renderer.bounds;
                else
                {
                    var grown = all.Value;
                    grown.Encapsulate(renderer.bounds);
                    all = grown;
                }
            }
            return all;
        }

        /// <summary>What the player's camera shows: its height and width in world units at its focus.</summary>
        private static Vector3 Size(Camera player)
        {
            if (player.orthographic) return new Vector3(player.orthographicSize * 2f * player.aspect, player.orthographicSize * 2f, 0f);
            var distance = 10f;
            var height = 2f * distance * Mathf.Tan(player.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3(height * player.aspect, height, 0f);
        }

        /// <summary>Points the camera, as the player's looks, at a box of that size around that point.</summary>
        private static void Frame(Camera camera, Camera player, Vector3 centre, Vector3 size)
        {
            camera.CopyFrom(player);
            var aspect = (float)Width / Height;
            var half = Mathf.Max(size.y / 2f, size.x / (2f * aspect)) * 1.05f;
            if (half <= 0.01f) return;
            if (camera.orthographic)
            {
                camera.orthographicSize = half;
                camera.transform.position = new Vector3(centre.x, centre.y, player.transform.position.z);
                return;
            }
            var distance = half / Mathf.Tan(player.fieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.position = centre - player.transform.forward * distance;
        }
    }
}
