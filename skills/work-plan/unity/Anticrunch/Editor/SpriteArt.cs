// Anticrunch's art tools: a generated picture cut to the game's size and
// imported as a sprite, and the check that it is one. Copied into the game as
// Assets/Anticrunch/ by the work-plan skill; assets-gen-2d-sprite and
// 2d-sprite-import run them.
//
// Fit, a subject on a transparent background (a character, an enemy, a prop):
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteFit --output Logs/anticrunch-fit.xml -- -anticrunchFit art-source/generated/player/player.png -anticrunchTo Assets/_Project/Art/Sprites/Player/Player.png -anticrunchHeight 64 -anticrunchPpu 32
//
// The picture is trimmed to what is drawn, scaled so that the subject is
// -anticrunchHeight pixels tall, and written with its feet on the bottom edge;
// the sprite's pivot is bottom centre, so it stands where its object is.
// With -anticrunchGrid 4x1 the picture is a sheet of frames, four across and
// one down: every frame is scaled by the same factor, the tallest being
// -anticrunchHeight tall, and written as Player_0.png, Player_1.png, ... on
// one canvas size with the feet on the same line, so they can be played one
// after the other without the subject jumping.
//
// Fit, a whole picture (a background, a tile, a UI panel):
//
//   ... -- -anticrunchFit art-source/generated/sky.png -anticrunchTo Assets/_Project/Art/Sprites/World/Sky.png -anticrunchSize 640x360 -anticrunchPpu 32
//
// The whole picture is scaled to exactly that size; the pivot is the centre.
//
// Both set the import settings every sprite of the project has: Sprite,
// Single, the pixels per unit given, no mip maps, not rescaled, and
// -anticrunchFilter point (no filter, no compression: pixel art) or bilinear
// (the default). Nothing else may set them.
//
// Check, one sprite or every .png under a folder:
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.SpriteCheck --output Logs/anticrunch-sprite.xml -- -anticrunchSprite Assets/_Project/Art/Sprites/Player -anticrunchPpu 32
//
// It fails on a file Unity did not import as a sprite, another pixels per
// unit than the project's, mip maps, a picture Unity made smaller than its
// file, and a sprite with nothing drawn in it. Run without their flag, as in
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
    /// <summary>What the art tools share: paths, pictures, numbers from the command line.</summary>
    internal static class ArtFiles
    {
        /// <summary>Alpha above this counts as drawn (out of 255): a generated "transparent" picture is hazy, never 0.</summary>
        public const int Solid = 40;

        /// <summary>A path of the project with forward slashes, as the asset database names it.</summary>
        public static string Slashed(string path) => path.Replace('\\', '/').TrimEnd('/');

        public static string OnDisk(string path) =>
            Path.IsPathRooted(path) ? path : Path.Combine(Launch.ProjectFolder, path);

        /// <summary>A path under Assets/, or the test fails saying which flag it came from.</summary>
        public static string Asset(string flag, string path)
        {
            var asset = Slashed(path);
            if (!asset.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Fail($"{flag} {path}: Unity uses only what is under Assets/.");
            }
            return asset;
        }

        public static int Number(string flag, string why)
        {
            var value = Args.Value(flag);
            if (!int.TryParse(value, out var number) || number <= 0) Assert.Fail($"{flag} must be a whole number above 0: {why}.");
            return number;
        }

        public static (int a, int b) Pair(string flag, string value, string example)
        {
            var parts = (value ?? "").ToLowerInvariant().Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var a) || !int.TryParse(parts[1], out var b) || a <= 0 || b <= 0)
            {
                Assert.Fail($"{flag} must be two whole numbers, as in {example}.");
                return (0, 0);
            }
            return (a, b);
        }

        /// <summary>The picture's pixels, bottom row first, as Unity keeps them.</summary>
        public static Color32[] Read(string file, out int width, out int height)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!File.Exists(file)) Assert.Fail(file + " does not exist.");
                if (!picture.LoadImage(File.ReadAllBytes(file))) Assert.Fail(file + " is not a picture Unity can read.");
                width = picture.width;
                height = picture.height;
                return picture.GetPixels32();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        public static void WritePng(string file, Color32[] pixels, int width, int height)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                picture.SetPixels32(pixels);
                picture.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
                File.WriteAllBytes(file, picture.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        /// <summary>Every file under an asset path (itself, when it is a file) with one of the extensions.</summary>
        public static List<string> Under(string asset, params string[] extensions)
        {
            var disk = OnDisk(asset);
            var found = new List<string>();
            if (File.Exists(disk)) found.Add(asset);
            else if (Directory.Exists(disk))
            {
                found.AddRange(Directory.GetFiles(disk, "*", SearchOption.AllDirectories)
                    .Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(f => Slashed(asset + f.Substring(disk.Length)))
                    .OrderBy(f => f, StringComparer.Ordinal));
            }
            return found;
        }
    }

    public class SpriteFit
    {
        [Test]
        public void FitsThePicture()
        {
            var source = Args.Value("-anticrunchFit");
            if (string.IsNullOrEmpty(source)) Assert.Ignore("No picture named (-anticrunchFit <file>): nothing to fit.");
            var to = Args.Value("-anticrunchTo");
            if (string.IsNullOrEmpty(to) || !to.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) Assert.Fail("Name the sprite to write: -anticrunchTo Assets/_Project/Art/Sprites/<Subject>/<Name>.png.");
            to = ArtFiles.Asset("-anticrunchTo", to);
            var ppu = ArtFiles.Number("-anticrunchPpu", "the project's pixels per unit, from design/art-bible.md");
            var filter = (Args.Value("-anticrunchFilter") ?? "bilinear").ToLowerInvariant();
            if (filter != "point" && filter != "bilinear") Assert.Fail("-anticrunchFilter is point or bilinear.");

            var pixels = ArtFiles.Read(ArtFiles.OnDisk(source), out var width, out var height);
            var written = new List<string>();
            var size = Args.Value("-anticrunchSize");
            if (!string.IsNullOrEmpty(size))
            {
                var (w, h) = ArtFiles.Pair("-anticrunchSize", size, "640x360");
                ArtFiles.WritePng(ArtFiles.OnDisk(to), Scale(pixels, width, 0, 0, width, height, w, h), w, h);
                written.Add(to);
                Import(written, ppu, filter, SpriteAlignment.Center);
                Debug.Log($"ANTICRUNCH fit {to}: the whole picture, {width} x {height} -> {w} x {h}");
                return;
            }

            var tall = ArtFiles.Number("-anticrunchHeight", "how many pixels tall the subject is in the game");
            var (cols, rows) = ArtFiles.Pair("-anticrunchGrid", Args.Value("-anticrunchGrid") ?? "1x1", "4x1");
            var cells = new List<RectInt>();
            for (var row = 0; row < rows; row++)
            {
                for (var col = 0; col < cols; col++)
                {
                    // Frames are read left to right, top to bottom; pixel rows run bottom to top.
                    var cell = new RectInt(col * width / cols, (rows - 1 - row) * height / rows, width / cols, height / rows);
                    var drawn = Drawn(pixels, width, cell);
                    if (drawn.width == 0) Assert.Fail($"Frame {cells.Count + 1} of {source} has nothing drawn in it (alpha above {ArtFiles.Solid}). Is the background transparent, and is the grid {cols}x{rows}?");
                    cells.Add(drawn);
                }
            }
            // One factor for every frame, so a crouch stays shorter than a jump.
            var factor = (double)tall / cells.Max(c => c.height);
            var frameWidth = cells.Max(c => (int)Math.Ceiling(c.width * factor)) + 2;
            var frameHeight = tall + 1;
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var w = Math.Max(1, (int)Math.Round(cell.width * factor));
                var h = Math.Max(1, (int)Math.Round(cell.height * factor));
                var scaled = Scale(pixels, width, cell.x, cell.y, cell.width, cell.height, w, h);
                var frame = new Color32[frameWidth * frameHeight];
                var left = (frameWidth - w) / 2;
                // The feet are on the bottom row, where the pivot is.
                for (var y = 0; y < h && y < frameHeight; y++)
                {
                    Array.Copy(scaled, y * w, frame, y * frameWidth + left, w);
                }
                var file = cells.Count == 1 ? to : to.Substring(0, to.Length - 4) + "_" + i + ".png";
                ArtFiles.WritePng(ArtFiles.OnDisk(file), frame, frameWidth, frameHeight);
                written.Add(file);
            }
            Import(written, ppu, filter, SpriteAlignment.BottomCenter);
            Debug.Log($"ANTICRUNCH fit {to}: {cells.Count} frame(s) of {frameWidth} x {frameHeight}, the subject {tall} px tall, scaled by {factor:0.###}");
        }

        /// <summary>What is drawn in a cell, as a rectangle of the whole picture; empty when nothing is.</summary>
        internal static RectInt Drawn(Color32[] pixels, int width, RectInt cell)
        {
            int left = int.MaxValue, right = -1, low = int.MaxValue, high = -1;
            for (var y = cell.yMin; y < cell.yMax; y++)
            {
                for (var x = cell.xMin; x < cell.xMax; x++)
                {
                    if (pixels[y * width + x].a <= ArtFiles.Solid) continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                }
            }
            return right < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(left, low, right - left + 1, high - low + 1);
        }

        /// <summary>
        /// A part of the picture scaled to w x h by averaging what each new
        /// pixel covers, weighted by alpha so a clear pixel's colour does not
        /// bleed into the edge.
        /// </summary>
        internal static Color32[] Scale(Color32[] pixels, int stride, int fromX, int fromY, int fromW, int fromH, int w, int h)
        {
            var scaled = new Color32[w * h];
            for (var y = 0; y < h; y++)
            {
                var y0 = fromY + y * (double)fromH / h;
                var y1 = fromY + (y + 1) * (double)fromH / h;
                for (var x = 0; x < w; x++)
                {
                    var x0 = fromX + x * (double)fromW / w;
                    var x1 = fromX + (x + 1) * (double)fromW / w;
                    double r = 0, g = 0, b = 0, a = 0, area = 0;
                    for (var sy = (int)Math.Floor(y0); sy < Math.Ceiling(y1) && sy < fromY + fromH; sy++)
                    {
                        var hy = Math.Min(y1, sy + 1) - Math.Max(y0, sy);
                        for (var sx = (int)Math.Floor(x0); sx < Math.Ceiling(x1) && sx < fromX + fromW; sx++)
                        {
                            var part = hy * (Math.Min(x1, sx + 1) - Math.Max(x0, sx));
                            if (part <= 0) continue;
                            var p = pixels[sy * stride + sx];
                            var weight = part * p.a;
                            r += p.r * weight;
                            g += p.g * weight;
                            b += p.b * weight;
                            a += weight;
                            area += part;
                        }
                    }
                    scaled[y * w + x] = a <= 0 || area <= 0
                        ? new Color32(0, 0, 0, 0)
                        : new Color32((byte)Math.Round(r / a), (byte)Math.Round(g / a), (byte)Math.Round(b / a), (byte)Math.Round(a / area));
                }
            }
            return scaled;
        }

        internal static void Import(List<string> assets, int ppu, string filter, SpriteAlignment pivot)
        {
            AssetDatabase.Refresh();
            foreach (var asset in assets)
            {
                var importer = AssetImporter.GetAtPath(asset) as TextureImporter;
                if (importer == null) Assert.Fail(asset + " was written, and Unity did not import it as a picture.");
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.textureType = TextureImporterType.Sprite;
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spritePixelsPerUnit = ppu;
                settings.spriteAlignment = (int)pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.mipmapEnabled = false;
                settings.alphaIsTransparency = true;
                settings.npotScale = TextureImporterNPOTScale.None;
                settings.filterMode = filter == "point" ? FilterMode.Point : FilterMode.Bilinear;
                settings.wrapMode = TextureWrapMode.Clamp;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 4096;
                importer.textureCompression = filter == "point" ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }
    }

    public class SpriteCheck
    {
        [Test]
        public void TheSpritesAreInTheGame()
        {
            var named = Args.Value("-anticrunchSprite");
            if (string.IsNullOrEmpty(named)) Assert.Ignore("No sprite named (-anticrunchSprite <file or folder under Assets/>): nothing to check.");
            var ppu = ArtFiles.Number("-anticrunchPpu", "the project's pixels per unit, from design/art-bible.md");
            var files = new List<string>();
            foreach (var one in named.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0))
            {
                var under = ArtFiles.Under(ArtFiles.Asset("-anticrunchSprite", one), ".png");
                if (under.Count == 0) Assert.Fail(one + " is no .png and holds none.");
                files.AddRange(under);
            }
            AssetDatabase.Refresh();
            var problems = new List<string>();
            foreach (var asset in files)
            {
                void Fail(string problem) => problems.Add(asset + ": " + problem);
                var importer = AssetImporter.GetAtPath(asset) as TextureImporter;
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(asset);
                if (importer == null || importer.textureType != TextureImporterType.Sprite || sprite == null)
                {
                    Fail("Unity did not import it as a sprite (a broken file, or its Texture Type is not Sprite). Fit it again with SpriteFit.");
                    continue;
                }
                if (Math.Abs(importer.spritePixelsPerUnit - ppu) > 0.001f) Fail($"pixels per unit is {importer.spritePixelsPerUnit}, the project's is {ppu}");
                if (importer.mipmapEnabled) Fail("mip maps are on");
                importer.GetSourceTextureWidthAndHeight(out var sourceWidth, out var sourceHeight);
                var texture = sprite.texture;
                if (texture.width != sourceWidth || texture.height != sourceHeight)
                {
                    Fail($"the file is {sourceWidth} x {sourceHeight} and Unity made it {texture.width} x {texture.height} (Max Size or a power-of-two rescale)");
                }
                var pixels = ArtFiles.Read(ArtFiles.OnDisk(asset), out _, out _);
                if (!pixels.Any(p => p.a > ArtFiles.Solid)) Fail("nothing is drawn in it");
                Debug.Log($"ANTICRUNCH sprite {asset}: {sourceWidth} x {sourceHeight} px, {sourceWidth / (float)ppu:0.##} x {sourceHeight / (float)ppu:0.##} units, pivot {sprite.pivot.x:0.#},{sprite.pivot.y:0.#}, {importer.filterMode}");
            }
            if (problems.Count > 0) Assert.Fail(string.Join("\n", problems));
        }
    }
}
