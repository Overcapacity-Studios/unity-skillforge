// Anticrunch's checks: how a capture, the beauty pictures and the states
// check draw the game into a picture. Copied into the game as
// Assets/Anticrunch/ by the work-plan skill. Do not edit it in the game.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Anticrunch.Checks
{
    /// <summary>
    /// Draws what a player would see: every camera that draws to the screen,
    /// in depth order, with the uGUI canvases and the UI Toolkit panels over
    /// them. A batch Editor has no screen, so the panels are pointed at a
    /// picture of the size wanted (<see cref="Panels"/>), and they lay
    /// themselves out at that size.
    /// </summary>
    public static class Pictures
    {
        /// <summary>
        /// Points every UI Toolkit panel of the scene that draws to the screen
        /// at one picture of the given size, until disposed. Call
        /// <see cref="PanelsAt.Follow"/> each frame: a screen made later has
        /// panel settings of its own.
        /// </summary>
        public sealed class PanelsAt : System.IDisposable
        {
            public readonly RenderTexture Target;
            private readonly List<(PanelSettings settings, bool clear, Color value)> _pointed = new List<(PanelSettings, bool, Color)>();

            public PanelsAt(int width, int height)
            {
                Target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                Follow();
            }

            /// <summary>True when a panel was pointed at the picture now: it draws into it from the next frame.</summary>
            public bool Follow()
            {
                var added = false;
                foreach (var settings in Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Select(d => d.panelSettings).Where(s => s != null && s.targetTexture == null).Distinct())
                {
                    // A panel that draws into a picture does not clear it unless told: what an
                    // earlier frame drew would stay in it, a screen that is gone among it.
                    _pointed.Add((settings, settings.clearColor, settings.colorClearValue));
                    settings.clearColor = true;
                    settings.colorClearValue = Color.clear;
                    settings.targetTexture = Target;
                    added = true;
                }
                return added;
            }

            public bool Any => _pointed.Count > 0;

            public void Dispose()
            {
                foreach (var (settings, clear, value) in _pointed.Where(p => p.settings != null))
                {
                    settings.targetTexture = null;
                    settings.clearColor = clear;
                    settings.colorClearValue = value;
                }
                _pointed.Clear();
                RenderTexture.ReleaseTemporary(Target);
            }
        }

        /// <summary>
        /// The game as it is now, the panels' picture laid over the cameras',
        /// with no see-through part. Null-safe: <paramref name="panels"/> may be null (no interface).
        /// </summary>
        public static Texture2D Take(int width, int height, PanelsAt panels, bool withOverlays = true)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            try
            {
                DrawCameras(target, withOverlays);
                var picture = Read(target);
                if (panels != null && panels.Any) Over(picture, Read(panels.Target));
                Opaque(picture);
                return picture;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>Writes the picture as a PNG and destroys it.</summary>
        public static void Save(Texture2D picture, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.Destroy(picture);
        }

        /// <summary>
        /// Every camera that draws to the screen, lowest depth first, into the
        /// target. With <paramref name="withOverlays"/>, overlay canvases are
        /// drawn by the top camera for the moment.
        /// </summary>
        public static void DrawCameras(RenderTexture target, bool withOverlays)
        {
            var cameras = Camera.allCameras.Where(c => c.targetTexture == null).OrderBy(c => c.depth).ToList();
            if (cameras.Count == 0) Assert.Fail("No camera is drawing: the scene has no enabled camera.");
            var top = cameras[cameras.Count - 1];
            var overlays = !withOverlays ? new List<Canvas>() : Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)
                .Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (var canvas in overlays)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = top;
                canvas.planeDistance = Mathf.Min(1f, top.farClipPlane * 0.5f) + top.nearClipPlane;
            }
            Canvas.ForceUpdateCanvases();
            Clear(target);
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

        public static void Clear(RenderTexture target)
        {
            var active = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = active;
        }

        /// <summary>One camera into the target, as the render pipeline in use draws it.</summary>
        public static void Draw(Camera camera, RenderTexture target)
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

        public static Texture2D Read(RenderTexture source)
        {
            var active = RenderTexture.active;
            RenderTexture.active = source;
            var picture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            picture.Apply();
            RenderTexture.active = active;
            return picture;
        }

        /// <summary>Lays the panels' picture over the cameras' by its alpha, and destroys it.</summary>
        public static void Over(Texture2D below, Texture2D above)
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
            Object.Destroy(above);
        }

        /// <summary>
        /// A screen has no see-through parts. A camera may clear to a colour
        /// with no alpha (the 2D template's does), which a picture viewer shows
        /// as white or a checkerboard instead of the colour the player sees.
        /// </summary>
        public static void Opaque(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            for (var i = 0; i < pixels.Length; i++) pixels[i].a = 255;
            picture.SetPixels32(pixels);
            picture.Apply();
        }

        /// <summary>Every pixel the same colour: a scene that did not draw.</summary>
        public static bool Flat(Texture2D picture)
        {
            var pixels = picture.GetPixels32();
            var first = pixels[0];
            return pixels.All(p => p.r == first.r && p.g == first.g && p.b == first.b);
        }

        /// <summary>
        /// The picture as 64 x 36 samples: the measure the beauty pictures are
        /// told apart by.
        /// </summary>
        public static Color32[] Samples(Texture2D picture)
        {
            var samples = new Color32[64 * 36];
            for (var y = 0; y < 36; y++)
            {
                for (var x = 0; x < 64; x++)
                {
                    samples[y * 64 + x] = picture.GetPixel((int)((x + 0.5f) * picture.width / 64f), (int)((y + 0.5f) * picture.height / 36f));
                }
            }
            return samples;
        }

        private static bool Apart(Color32 a, Color32 b) =>
            Mathf.Abs(a.r - b.r) > 16 || Mathf.Abs(a.g - b.g) > 16 || Mathf.Abs(a.b - b.b) > 16;

        /// <summary>All one colour: fewer than 2 in 100 samples apart from the commonest colour by more than 16.</summary>
        public static bool OneColour(Color32[] samples)
        {
            var common = samples.GroupBy(s => (s.r / 8, s.g / 8, s.b / 8)).OrderByDescending(g => g.Count()).First().First();
            return samples.Count(s => Apart(s, common)) < samples.Length * 0.02f;
        }

        /// <summary>Almost the same picture: fewer than 2 in 100 samples apart by more than 16.</summary>
        public static bool Alike(Color32[] one, Color32[] other) =>
            one.Where((s, i) => Apart(s, other[i])).Count() < one.Length * 0.02f;
    }
}
