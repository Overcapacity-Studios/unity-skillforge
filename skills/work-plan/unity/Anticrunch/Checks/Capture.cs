// Anticrunch's capture: the pictures a reviewer judges a work item by.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill;
// Anticrunch runs it after an item's play check has passed.
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.Capture --output Logs/anticrunch-capture.xml -- -anticrunchItem <item id>
//
// It plays the first scene of the build's scene list with scripted input and
// saves three pictures of it at 1280x720, spread over six seconds, into
// .anticrunch/work/<item id>/shots/shot-1.png to shot-3.png. The item's
// builder may write .anticrunch/work/<item id>/capture.json to say otherwise:
//
//   { "scene": "Assets/_Project/Scenes/Level2.unity", "seconds": 8, "press": ["Move", "Jump"] }
//
// `scene` is the scene to show, `seconds` how long to run it (2 to 30, 6 when
// left out), `press` the actions to hold in turn (every action of the game
// when left out).
//
// With -anticrunchFrames it records play for a playtest instead: twelve
// frames, evenly spread over the same six seconds, into
// .anticrunch/work/<id>/frames/frame-01.png to frame-12.png, and frames.txt
// beside them, one line per frame with its time and what was held, so that
// the game's feel can be judged from them. The actions it holds by default
// then leave out those that stop play (pause, menu, quit, back, cancel,
// escape); capture.json's `press` may still name them.
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.Capture --output Logs/anticrunch-playtest.xml -- -anticrunchItem playtest-1 -anticrunchFrames
// Every camera that draws to the screen is drawn, in depth
// order, with the uGUI canvases and UI Toolkit panels over them. A picture of
// one flat colour is a scene that did not draw: it is not saved, and a run
// that saves none fails. It needs a graphics device: an Editor started with
// -nographics draws nothing, and the capture says so. Run without an item, as
// in a run of every test of the project, it does nothing.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Anticrunch.Checks
{
    public class Capture
    {
        private const int Shots = 3;
        private const int Frames = 12;
        private const int Width = 1280;
        private const int Height = 720;
        private const float WarmUpSeconds = 0.8f;
        private const float Fps = 60f;

        /// <summary>capture.json, filled in by JsonUtility.</summary>
        [Serializable]
        private class Wanted
        {
            public string scene = null;
            public float seconds = 0f;
            public string[] press = null;
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TakesThePictures()
        {
            var item = Args.Value("-anticrunchItem");
            if (string.IsNullOrEmpty(item)) Assert.Ignore("No item named (-anticrunchItem): nothing to capture.");
            if (item.StartsWith(".") || item.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Assert.Fail("Name the item by its id: -anticrunchItem <item id>.");
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Fail("There is no graphics device: the Editor was started with -nographics and draws nothing.");
            }
            var frames = Args.Has("-anticrunchFrames");
            var count = frames ? Frames : Shots;
            var work = Path.Combine(Launch.ProjectFolder, ".anticrunch", "work", item);
            var shots = Path.Combine(work, frames ? "frames" : "shots");
            var logFile = Path.Combine(shots, "frames.txt");
            Directory.CreateDirectory(shots);
            // Pictures of an earlier round are not this round's.
            foreach (var old in Directory.GetFiles(shots, "*.png")) File.Delete(old);
            if (File.Exists(logFile)) File.Delete(logFile);

            var wanted = Read(Path.Combine(work, "capture.json"));
            var seconds = Mathf.Clamp(wanted.seconds > 0 ? wanted.seconds : 6f, 2f, 30f);
            yield return Launch.Scene(wanted.scene);
            Debug.Log($"ANTICRUNCH capture {item}: {seconds:0} s{(frames ? ", frames" : "")}");

            var saved = 0;
            var taken = 0;
            var frame = 0;
            var log = new List<string>();
            Time.captureDeltaTime = 1f / Fps;
            var press = wanted.press != null && wanted.press.Length > 0 ? wanted.press : null;
            // A batch Editor has no screen, so nothing draws the cameras between
            // pictures; a camera's first drawing is not the game's look (a
            // material showed grey in it). They are drawn every frame, as on a
            // player's screen, into a picture nobody keeps.
            var unseen = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            using (var input = new ScriptedInput(press, frames))
            {
                try
                {
                    while (taken < count)
                    {
                        var played = frame / Fps;
                        input.At(played);
                        var due = WarmUpSeconds + (seconds - WarmUpSeconds) * taken / (count - 1);
                        if (played >= due)
                        {
                            taken++;
                            var name = frames ? $"frame-{taken:00}.png" : $"shot-{taken}.png";
                            var picture = Path.Combine(shots, name);
                            yield return Take(picture);
                            if (File.Exists(picture))
                            {
                                saved++;
                                var held = string.IsNullOrEmpty(input.Held) ? "nothing" : input.Held;
                                log.Add($"{name}  {played:0.00} s  holding {held}");
                            }
                        }
                        else
                        {
                            DrawCameras(unseen, false);
                        }
                        frame++;
                        yield return null;
                    }
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(unseen);
                    Time.captureDeltaTime = 0f;
                }
            }
            Debug.Log($"ANTICRUNCH capture: {saved} of {count} pictures saved");
            if (saved == 0) Assert.Fail("Every picture was one flat colour: the scene did not draw.");
            if (frames) File.WriteAllText(logFile, string.Join("\n", log) + "\n");
        }

        private static Wanted Read(string path)
        {
            if (!File.Exists(path)) return new Wanted();
            try
            {
                return JsonUtility.FromJson<Wanted>(File.ReadAllText(path)) ?? new Wanted();
            }
            catch (ArgumentException e)
            {
                Assert.Fail($"{path} is not JSON: {e.Message}");
                return null;
            }
        }

        /// <summary>Draws the screen into a picture and saves it, unless it is one flat colour.</summary>
        private static IEnumerator Take(string path)
        {
            var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            var panels = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32);
            var cleared = new List<PanelSettings>();
            try
            {
                // UI Toolkit draws its panels into a texture of its own at the end
                // of a frame; they are laid over the cameras' picture below.
                var documents = UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
                foreach (var settings in documents.Select(d => d.panelSettings).Where(s => s != null && s.targetTexture == null).Distinct())
                {
                    settings.targetTexture = panels;
                    cleared.Add(settings);
                }
                if (cleared.Count > 0)
                {
                    yield return null;
                    yield return null;
                }
                DrawCameras(target, true);
                var picture = Read(target);
                if (cleared.Count > 0) Over(picture, Read(panels));
                Opaque(picture);
                if (Flat(picture)) Debug.Log($"ANTICRUNCH capture: {Path.GetFileName(path)} was one flat colour, not saved");
                else File.WriteAllBytes(path, picture.EncodeToPNG());
                UnityEngine.Object.Destroy(picture);
            }
            finally
            {
                foreach (var settings in cleared) settings.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                RenderTexture.ReleaseTemporary(panels);
            }
        }

        /// <summary>
        /// Every camera that draws to the screen, lowest depth first, into the
        /// target. With <paramref name="withOverlays"/>, overlay canvases are
        /// drawn by the top camera for the moment.
        /// </summary>
        private static void DrawCameras(RenderTexture target, bool withOverlays)
        {
            var cameras = Camera.allCameras.Where(c => c.targetTexture == null).OrderBy(c => c.depth).ToList();
            if (cameras.Count == 0) Assert.Fail("No camera is drawing: the scene has no enabled camera.");
            var top = cameras[cameras.Count - 1];
            var overlays = !withOverlays ? new List<Canvas>() : UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var canvas in overlays)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = top;
                canvas.planeDistance = Mathf.Min(1f, top.farClipPlane * 0.5f) + top.nearClipPlane;
            }
            Canvas.ForceUpdateCanvases();
            var active = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = active;
            try
            {
                foreach (var camera in cameras) Draw(camera, target);
            }
            finally
            {
                foreach (var canvas in overlays)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.worldCamera = null;
                }
            }
        }

        private static void Draw(Camera camera, RenderTexture target)
        {
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                // URP and HDRP draw a camera on request; a camera they cannot
                // draw alone (a URP overlay camera) is drawn with its base camera.
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
                return;
            }
            var before = camera.targetTexture;
            camera.targetTexture = target;
            try
            {
                camera.Render();
            }
            finally
            {
                camera.targetTexture = before;
            }
        }

        private static Texture2D Read(RenderTexture source)
        {
            var active = RenderTexture.active;
            RenderTexture.active = source;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = active;
            return picture;
        }

        /// <summary>Lays the panels' picture over the cameras' by its alpha.</summary>
        private static void Over(Texture2D below, Texture2D above)
        {
            var under = below.GetPixels32();
            var over = above.GetPixels32();
            for (var i = 0; i < under.Length; i++)
            {
                var a = over[i].a / 255f;
                if (a <= 0f) continue;
                under[i] = Color32.Lerp(under[i], new Color32(over[i].r, over[i].g, over[i].b, 255), a);
            }
            below.SetPixels32(under);
            below.Apply();
            UnityEngine.Object.Destroy(above);
        }

        /// <summary>
        /// A screen has no see-through parts. A camera may clear to a colour
        /// with no alpha (the 2D template's does), which a picture viewer shows
        /// as white or a checkerboard instead of the colour the player sees.
        /// </summary>
        private static void Opaque(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++) pixels[i].a = 255;
            picture.SetPixels32(pixels);
            picture.Apply();
        }

        private static bool Flat(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            var first = pixels[0];
            return pixels.All(p => p.r == first.r && p.g == first.g && p.b == first.b);
        }
    }
}
