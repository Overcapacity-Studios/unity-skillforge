// Anticrunch's art tools: a generated sheet of frames (a walk, a run) cut into
// sprites and played as a looping clip. Copied into the game as
// Assets/Anticrunch/ by the work-plan skill; 2d-sprite-animation runs it.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteClip --output Logs/anticrunch-clip.xml -- -anticrunchClip art-source/generated/player/walk.png -anticrunchTo Assets/_Project/Art/Sprites/Player/Walk.png -anticrunchGrid 4x2 -anticrunchHeight 96 -anticrunchPpu 32 -anticrunchFps 12
//
// The sheet is one picture of one subject drawn once in each cell of a grid,
// read left to right and top to bottom (-anticrunchGrid 4x2: eight frames,
// four across). Each cell's drawing is found by its alpha (above 40 counts as
// drawn: a generated "transparent" background is hazy, never 0), every frame
// is scaled by one factor so the tallest is -anticrunchHeight pixels, and
// written as Walk_0.png, Walk_1.png, ... on one canvas with the feet on its
// bottom edge and a bottom-centre pivot, so the subject stands on one line.
// Then Walk.anim, a looping clip of those sprites on a SpriteRenderer at
// -anticrunchFps frames a second (12 when left out), and Walk.controller, an
// Animator Controller that plays it (a controller already there keeps its
// other states: the clip's state is set or added).
//
// It fails, writing nothing, on a cell with nothing drawn in it, and on a
// drawing that crosses its cell's edge (a frame poking into its neighbour, or
// a grid that is not the one asked for): such a sheet is made again, not cut
// by hand. It prints how much the frames' heights and baselines differ as
// drawn (ANTICRUNCH clip ...), which a reviewer reads: a walk's down and up
// poses differ by a few pixels, a frame drawn at another size by far more.
// With -anticrunchShots <folder> it also draws every frame of the clip as
// the game would, the sprite the clip shows at each frame on a SpriteRenderer in
// front of an orthographic camera, into <folder>/frame-01.png ... and one
// strip.png of them side by side, for the reviewer (it needs a graphics
// device: not under -nographics). Run without -anticrunchClip, as in a run of
// every test of the project, it does nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Anticrunch.Checks
{
    public class SpriteClip
    {
        /// <summary>More drawn pixels than this share of a cell's edge, and the drawing crosses it.</summary>
        private const double EdgeShare = 0.01;

        [Test]
        public void CutsTheClip()
        {
            var source = Args.Value("-anticrunchClip");
            if (string.IsNullOrEmpty(source)) Assert.Ignore("No sheet named (-anticrunchClip <file>): nothing to cut.");
            var to = Args.Value("-anticrunchTo");
            if (string.IsNullOrEmpty(to) || !to.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) Assert.Fail("Name the frames to write: -anticrunchTo Assets/_Project/Art/Sprites/<Subject>/<Action>.png.");
            to = ArtFiles.Asset("-anticrunchTo", to);
            var ppu = ArtFiles.Number("-anticrunchPpu", "the project's pixels per unit, from design/art-bible.md");
            var tall = ArtFiles.Number("-anticrunchHeight", "how many pixels tall the subject is in the game");
            var (cols, rows) = ArtFiles.Pair("-anticrunchGrid", Args.Value("-anticrunchGrid") ?? "", "4x2");
            var fps = Args.Value("-anticrunchFps") == null ? 12 : ArtFiles.Number("-anticrunchFps", "frames a second, 12 for a walk");
            var filter = (Args.Value("-anticrunchFilter") ?? "bilinear").ToLowerInvariant();
            if (filter != "point" && filter != "bilinear") Assert.Fail("-anticrunchFilter is point or bilinear.");
            if (cols * rows < 2) Assert.Fail("A clip needs two frames or more: -anticrunchGrid 4x2.");

            var pixels = ArtFiles.Read(ArtFiles.OnDisk(source), out var width, out var height);
            var cellWidth = width / cols;
            var cellHeight = height / rows;
            var cells = new List<RectInt>();
            var problems = new List<string>();
            for (var row = 0; row < rows; row++)
            {
                for (var col = 0; col < cols; col++)
                {
                    var n = cells.Count + 1;
                    // Frames are read left to right, top to bottom; pixel rows run bottom to top.
                    var cell = new RectInt(col * cellWidth, (rows - 1 - row) * cellHeight, cellWidth, cellHeight);
                    var drawn = SpriteFit.Drawn(pixels, width, cell);
                    cells.Add(drawn);
                    if (drawn.width == 0)
                    {
                        problems.Add($"frame {n} has nothing drawn in it (alpha above {ArtFiles.Solid})");
                        continue;
                    }
                    var crossed = Crossed(pixels, width, cell);
                    if (crossed.Count > 0) problems.Add($"frame {n} crosses its cell's {string.Join(" and ", crossed)} edge");
                }
            }
            if (problems.Count > 0)
            {
                Assert.Fail($"{source} is not a {cols}x{rows} sheet of whole frames: {string.Join("; ", problems)}. " +
                    "Make the sheet again (each frame whole inside its own cell, wide empty gaps between cells) rather than cutting it by hand.");
            }

            // As drawn, before scaling: how tall each frame is, and where its feet are in its cell.
            var heights = cells.Select(c => (double)c.height).ToList();
            var baselines = cells.Select((c, i) => (double)(c.yMin - (rows - 1 - i / cols) * cellHeight)).ToList();

            // One factor for every frame, so the down pose stays shorter than the up pose.
            var factor = (double)tall / cells.Max(c => c.height);
            var frameWidth = cells.Max(c => (int)Math.Ceiling(c.width * factor)) + 2;
            var frameHeight = tall + 1;
            var stem = to.Substring(0, to.Length - 4);
            var written = new List<string>();
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var w = Math.Max(1, (int)Math.Round(cell.width * factor));
                var h = Math.Max(1, (int)Math.Round(cell.height * factor));
                var scaled = SpriteFit.Scale(pixels, width, cell.x, cell.y, cell.width, cell.height, w, h);
                var frame = new Color32[frameWidth * frameHeight];
                var left = (frameWidth - w) / 2;
                for (var y = 0; y < h && y < frameHeight; y++) Array.Copy(scaled, y * w, frame, y * frameWidth + left, w);
                var file = stem + "_" + i + ".png";
                ArtFiles.WritePng(ArtFiles.OnDisk(file), frame, frameWidth, frameHeight);
                written.Add(file);
            }
            SpriteFit.Import(written, ppu, filter, SpriteAlignment.BottomCenter);

            var sprites = written.Select(f => AssetDatabase.LoadAssetAtPath<Sprite>(f)).ToList();
            if (sprites.Any(s => s == null)) Assert.Fail("Unity did not import every frame as a sprite: " + string.Join(", ", written.Where((f, i) => sprites[i] == null)));
            var name = Path.GetFileNameWithoutExtension(to);
            var clipPath = stem + ".anim";
            var clip = new AnimationClip { name = name, frameRate = fps };
            var keys = new ObjectReferenceKeyframe[sprites.Count + 1];
            for (var i = 0; i < sprites.Count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / (float)fps, value = sprites[i] };
            // The last frame is held for its own time before the loop starts again.
            keys[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count / (float)fps, value = sprites[sprites.Count - 1] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);

            var controllerPath = stem + ".controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(controllerPath, clip);
            }
            else
            {
                var machine = controller.layers[0].stateMachine;
                var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == name);
                if (state == null) controller.AddMotion(clip);
                else state.motion = clip;
                EditorUtility.SetDirty(controller);
            }
            AssetDatabase.SaveAssets();

            var shots = Args.Value("-anticrunchShots");
            if (!string.IsNullOrEmpty(shots)) Shoot(clip, sprites, fps, frameWidth, frameHeight, ppu, ArtFiles.OnDisk(shots));

            Debug.Log($"ANTICRUNCH clip {clipPath}: {sprites.Count} frames of {frameWidth} x {frameHeight} at {fps} fps ({sprites.Count / (float)fps:0.##} s a loop), " +
                $"controller {controllerPath}; as drawn: heights spread {Spread(heights):0.0} px, baselines spread {Spread(baselines):0.0} px, scaled by {factor:0.###}");
        }

        /// <summary>Each frame of the clip, as the clip shows it on a SpriteRenderer, and drawn by a camera.</summary>
        private static void Shoot(AnimationClip clip, List<Sprite> sprites, int fps, int frameWidth, int frameHeight, int ppu, string folder)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) Assert.Fail("-anticrunchShots needs a graphics device: this Editor was started with -nographics.");
            Directory.CreateDirectory(folder);
            var w = frameWidth * 2;
            var h = frameHeight * 2;
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var subject = new GameObject("Anticrunch clip subject") { hideFlags = HideFlags.HideAndDontSave };
            var eye = new GameObject("Anticrunch clip camera") { hideFlags = HideFlags.HideAndDontSave };
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var strip = new Color32[w * sprites.Count * h];
            try
            {
                var renderer = subject.AddComponent<SpriteRenderer>();
                var keys = AnimationUtility.GetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
                var camera = eye.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = frameHeight / (float)ppu;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.17f, 0.23f, 0.33f, 1f);
                camera.targetTexture = target;
                // The pivot is at the feet: the subject stands a quarter of the way up the picture.
                eye.transform.position = new Vector3(0f, frameHeight / (float)ppu * 0.75f, -10f);
                for (var i = 0; i < sprites.Count; i++)
                {
                    // The sprite the clip shows at the middle of frame i, read from the clip itself:
                    // SampleAnimation does not apply a sprite curve outside Play Mode.
                    var at = (i + 0.5f) / fps;
                    var key = keys.Last(k => k.time <= at);
                    renderer.sprite = (Sprite)key.value;
                    camera.Render();
                    RenderTexture.active = target;
                    read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    read.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(folder, $"frame-{i + 1:00}.png"), read.EncodeToPNG());
                    var px = read.GetPixels32();
                    for (var y = 0; y < h; y++) Array.Copy(px, y * w, strip, y * w * sprites.Count + i * w, w);
                }
                ArtFiles.WritePng(Path.Combine(folder, "strip.png"), strip, w * sprites.Count, h);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(subject);
                UnityEngine.Object.DestroyImmediate(eye);
                UnityEngine.Object.DestroyImmediate(read);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        /// <summary>The edges of a cell its drawing crosses: drawn pixels on its outermost row or column.</summary>
        private static List<string> Crossed(Color32[] pixels, int width, RectInt cell)
        {
            int Count(int x0, int y0, int dx, int dy, int n)
            {
                var count = 0;
                for (var k = 0; k < n; k++)
                {
                    if (pixels[(y0 + dy * k) * width + x0 + dx * k].a > ArtFiles.Solid) count++;
                }
                return count;
            }
            var edges = new List<string>();
            var across = Math.Max(3, (int)(cell.width * EdgeShare));
            var down = Math.Max(3, (int)(cell.height * EdgeShare));
            if (Count(cell.xMin, cell.yMin, 0, 1, cell.height) > down) edges.Add("left");
            if (Count(cell.xMax - 1, cell.yMin, 0, 1, cell.height) > down) edges.Add("right");
            if (Count(cell.xMin, cell.yMax - 1, 1, 0, cell.width) > across) edges.Add("top");
            if (Count(cell.xMin, cell.yMin, 1, 0, cell.width) > across) edges.Add("bottom");
            return edges;
        }

        /// <summary>The standard deviation, as Godot's anticrunch_art.gd reports it.</summary>
        private static double Spread(List<double> values)
        {
            var mean = values.Average();
            return Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / values.Count);
        }
    }
}
