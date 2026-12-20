// Anticrunch's checks: a turnaround sheet cut into its views. Copied into the
// game as Assets/Anticrunch/ by the work-plan skill; the unity-concept-turnaround
// skill runs it.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.CutSheet --output Logs/anticrunch-cut.xml -- -anticrunchCut art/concept/hero-turnaround.png
//
// The sheet is one picture of one subject drawn three times side by side
// (front, side, back) with empty gaps between them. The views are found where
// something is drawn, column by column, and each is saved trimmed to what is
// drawn, with a small clear margin, to art/concept/hero-views/front.png,
// left.png and back.png: the folder is the sheet's name without -turnaround,
// and the names can be given with -anticrunchNames front,left,back,right.
// Anticrunch reads the views from there when a 3D model of the subject is
// asked for. A sheet with a transparent background is cut by its alpha; an
// opaque one by the colour of its corner. Fewer drawings than names means two
// views touch: it fails, and the sheet is made again rather than cut by hand.
// More are the widest ones, left to right; a speck is not a drawing. It writes
// only the views and needs no graphics device. Run without -anticrunchCut, as
// in a run of every test of the project, it does nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Anticrunch.Checks
{
    public class CutSheet
    {
        /// <summary>Alpha above this counts as drawn (out of 255), as in Godot's anticrunch_art.gd.</summary>
        private const int Solid = 40;
        /// <summary>An opaque sheet: a pixel this far from the corner's colour (r+g+b) counts as drawn.</summary>
        private const int Distance = 48;
        /// <summary>The clear margin around each view, in pixels.</summary>
        private const int Margin = 8;

        [Test]
        public void CutsTheViews()
        {
            var sheet = Args.Value("-anticrunchCut");
            if (string.IsNullOrEmpty(sheet)) Assert.Ignore("No sheet named (-anticrunchCut art/concept/<name>-turnaround.png): nothing to cut.");
            var names = (Args.Value("-anticrunchNames") ?? "front,left,back")
                .Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
            if (names.Count == 0 || names.Any(n => n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || n.StartsWith(".")))
            {
                Assert.Fail("Name the views as plain words: -anticrunchNames front,left,back.");
            }
            var path = Path.IsPathRooted(sheet) ? sheet : Path.Combine(Launch.ProjectFolder, sheet);
            if (!File.Exists(path)) Assert.Fail(sheet + " does not exist.");
            if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) Assert.Fail(sheet + " is not a .png.");

            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!picture.LoadImage(File.ReadAllBytes(path))) Assert.Fail(sheet + " is not a picture Unity can read.");
                var width = picture.width;
                var height = picture.height;
                var pixels = picture.GetPixels32();
                var opaque = pixels.All(p => p.a > Solid);
                var drawn = Drawn(pixels, opaque);
                var runs = Runs(drawn, width, height);
                if (runs.Count < names.Count)
                {
                    Assert.Fail($"{runs.Count} separate drawings found in {sheet}, {names.Count} needed ({string.Join(", ", names)}). " +
                        "Views that touch count as one: make the sheet again with wider gaps between the views.");
                }
                var kept = runs.OrderByDescending(r => r.to - r.from).Take(names.Count).OrderBy(r => r.from).ToList();
                var name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("-turnaround", StringComparison.Ordinal)) name = name.Substring(0, name.Length - "-turnaround".Length);
                var folder = Path.Combine(Path.GetDirectoryName(path) ?? "", name + "-views");
                Directory.CreateDirectory(folder);
                for (var i = 0; i < kept.Count; i++)
                {
                    var view = Cut(pixels, drawn, opaque, width, height, kept[i].from, kept[i].to);
                    var file = Path.Combine(folder, names[i] + ".png");
                    File.WriteAllBytes(file, view.EncodeToPNG());
                    Debug.Log($"ANTICRUNCH cut {names[i]}: {view.width} x {view.height} -> {file}");
                    UnityEngine.Object.DestroyImmediate(view);
                }
                if (runs.Count > names.Count) Debug.Log($"ANTICRUNCH cut: {runs.Count - names.Count} smaller drawings left out");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        /// <summary>Which pixels are drawn: by alpha, or for an opaque picture by the corner's colour.</summary>
        private static bool[] Drawn(Color32[] pixels, bool opaque)
        {
            var drawn = new bool[pixels.Length];
            var corner = pixels[0];
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                drawn[i] = opaque
                    ? Math.Abs(p.r - corner.r) + Math.Abs(p.g - corner.g) + Math.Abs(p.b - corner.b) > Distance
                    : p.a > Solid;
            }
            return drawn;
        }

        /// <summary>
        /// The runs of columns with something drawn in them, [from, to). Gaps
        /// narrower than a hundredth of the width are inside a drawing; runs
        /// narrower than that are specks, not drawings.
        /// </summary>
        private static List<(int from, int to)> Runs(bool[] drawn, int width, int height)
        {
            var small = Math.Max(2, width / 100);
            var columns = new bool[width];
            for (var x = 0; x < width; x++)
            {
                var count = 0;
                for (var y = 0; y < height && count < 2; y++)
                {
                    if (drawn[y * width + x]) count++;
                }
                columns[x] = count >= 2;
            }
            var runs = new List<(int from, int to)>();
            var start = -1;
            for (var x = 0; x <= width; x++)
            {
                var on = x < width && columns[x];
                if (on && start < 0) start = x;
                if (on || start < 0) continue;
                if (runs.Count > 0 && start - runs[runs.Count - 1].to < small) runs[runs.Count - 1] = (runs[runs.Count - 1].from, x);
                else runs.Add((start, x));
                start = -1;
            }
            return runs.Where(r => r.to - r.from >= small).ToList();
        }

        /// <summary>Columns [from, to) trimmed to the rows drawn in them, with a clear margin.</summary>
        private static Texture2D Cut(Color32[] pixels, bool[] drawn, bool opaque, int width, int height, int from, int to)
        {
            int low = height, high = -1;
            for (var y = 0; y < height; y++)
            {
                for (var x = from; x < to; x++)
                {
                    if (!drawn[y * width + x]) continue;
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                    break;
                }
            }
            var w = to - from + Margin * 2;
            var h = high - low + 1 + Margin * 2;
            var view = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var cut = new Color32[w * h];
            for (var y = low; y <= high; y++)
            {
                for (var x = from; x < to; x++)
                {
                    var i = y * width + x;
                    // A transparent sheet keeps its soft edges; an opaque one's background becomes clear.
                    cut[(y - low + Margin) * w + (x - from + Margin)] = !opaque || drawn[i] ? pixels[i] : new Color32(0, 0, 0, 0);
                }
            }
            view.SetPixels32(cut);
            view.Apply();
            return view;
        }
    }
}
