// Anticrunch's sound tools: the import settings of the game's sounds, set by
// what each is for, and the check that each is a sound the game plays. Copied
// into the game as Assets/Anticrunch/ by the work-plan skill; assets-audio-sfx
// runs them.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.SoundFit --output Logs/anticrunch-soundfit.xml -- -anticrunchSound Assets/_Project/Audio
//   unity test . --mode EditMode --filter Anticrunch.Checks.SoundCheck --output Logs/anticrunch-sound.xml -- -anticrunchSound Assets/_Project/Audio
//
// -anticrunchSound is one file or a folder: every .wav and .ogg under it. A
// sound of ten seconds or more is music or a bed, a shorter one an effect.
//
// The fit sets what the kind wants: an effect is decompressed on load, as
// ADPCM, in mono; music streams, as Vorbis at quality 0.7.
//
// The check fails on a file Unity did not import as a sound, an empty or
// silent one, an effect in stereo or streamed, music loaded whole into
// memory, and a sound nothing in the game refers to: no scene, prefab or
// asset under Assets/ names it, and it is not in a Resources folder with a
// script that names it. Nobody has heard it: the check says only that the
// game has it and plays it. Run without -anticrunchSound, as in a run of
// every test of the project, both do nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Anticrunch.Checks
{
    internal static class Sounds
    {
        /// <summary>Seconds from which a sound is music or a bed, not an effect.</summary>
        public const float Long = 10f;

        public static List<string> Named()
        {
            var named = Args.Value("-anticrunchSound");
            if (string.IsNullOrEmpty(named)) Assert.Ignore("No sound named (-anticrunchSound <file or folder under Assets/>): nothing to do.");
            var files = new List<string>();
            foreach (var one in named.Split(',').Select(n => n.Trim()).Where(n => n.Length > 0))
            {
                var under = ArtFiles.Under(ArtFiles.Asset("-anticrunchSound", one), ".wav", ".ogg");
                if (under.Count == 0) Assert.Fail(one + " is no .wav or .ogg and holds none. An .mp3 is the generator's original: trim and level it into a .wav or an .ogg first.");
                files.AddRange(under);
            }
            AssetDatabase.Refresh();
            return files;
        }
    }

    public class SoundFit
    {
        [Test]
        public void SetsTheImportOfEachSound()
        {
            foreach (var asset in Sounds.Named())
            {
                var importer = AssetImporter.GetAtPath(asset) as AudioImporter;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset);
                if (importer == null || clip == null) Assert.Fail(asset + ": Unity did not import it as a sound.");
                var music = clip.length >= Sounds.Long;
                var settings = importer.defaultSampleSettings;
                settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                if (music) settings.quality = 0.7f;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = !music;
                importer.loadInBackground = music;
                importer.SaveAndReimport();
                Debug.Log($"ANTICRUNCH sound fit {asset}: {(music ? "music, streaming, Vorbis" : "effect, decompressed on load, ADPCM, mono")}");
            }
        }
    }

    public class SoundCheck
    {
        [Test]
        public void TheSoundsAreInTheGame()
        {
            var files = Sounds.Named();
            var users = Users();
            var scripts = Directory.GetFiles(Application.dataPath, "*.cs", SearchOption.AllDirectories)
                .Where(f => !ArtFiles.Slashed(f).Contains("/Assets/Anticrunch/"))
                .Select(File.ReadAllText).ToList();
            var problems = new List<string>();
            foreach (var asset in files)
            {
                void Fail(string problem) => problems.Add(asset + ": " + problem);
                var importer = AssetImporter.GetAtPath(asset) as AudioImporter;
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(asset);
                if (importer == null || clip == null)
                {
                    Fail("Unity did not import it as a sound (a broken or cut file).");
                    continue;
                }
                if (clip.samples <= 0 || clip.length <= 0.01f)
                {
                    Fail("it has no sound in it");
                    continue;
                }
                var music = clip.length >= Sounds.Long;
                var settings = importer.defaultSampleSettings;
                if (music && settings.loadType == AudioClipLoadType.DecompressOnLoad) Fail($"{clip.length:0.#} s of music is decompressed on load, whole into memory: run SoundFit");
                if (!music && settings.loadType == AudioClipLoadType.Streaming) Fail("a short sound is streamed, which adds a delay: run SoundFit");
                if (!music && clip.channels != 1) Fail($"an effect with {clip.channels} channels: run SoundFit, which makes it mono");
                var peak = Peak(asset);
                if (peak >= 0f && peak < 0.003f) Fail("it is silent (its loudest sample is under -50 dB)");

                var guid = AssetDatabase.AssetPathToGUID(asset);
                var name = Path.GetFileNameWithoutExtension(asset);
                var used = users.Any(text => text.Contains(guid));
                var fromResources = asset.Contains("/Resources/") && scripts.Any(text => text.Contains("\"" + name + "\"") || text.Contains("/" + name + "\""));
                if (!used && !fromResources)
                {
                    Fail("nothing in the game refers to it: set it on a field of the object that plays it (an AudioSource, or a serialized AudioClip of the script that has the event) in a scene, a prefab or a ScriptableObject");
                }
                Debug.Log($"ANTICRUNCH sound {asset}: {clip.length:0.##} s, {clip.channels} ch, {clip.frequency} Hz, {settings.loadType}, {settings.compressionFormat}" +
                    (peak >= 0f ? $", peak {20 * Math.Log10(Math.Max(peak, 1e-6)):0.#} dB" : "") + (used ? ", referenced" : fromResources ? ", loaded from Resources" : ", NOT referenced"));
            }
            if (problems.Count > 0) Assert.Fail(string.Join("\n", problems));
        }

        /// <summary>The text of every scene, prefab and asset of the game: a reference is the sound's guid in one of them.</summary>
        private static List<string> Users()
        {
            var users = new List<string>();
            foreach (var pattern in new[] { "*.unity", "*.prefab", "*.asset", "*.controller", "*.playable" })
            {
                foreach (var file in Directory.GetFiles(Application.dataPath, pattern, SearchOption.AllDirectories))
                {
                    // A binary asset (lighting data, a terrain) names no sound and is big: skip it.
                    if (new FileInfo(file).Length > 20_000_000) continue;
                    users.Add(File.ReadAllText(file));
                }
            }
            return users;
        }

        /// <summary>The loudest sample of a .wav, 0 to 1, read from the file; -1 when it is not PCM this can read (an .ogg).</summary>
        private static float Peak(string asset)
        {
            if (!asset.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) return -1f;
            var bytes = File.ReadAllBytes(ArtFiles.OnDisk(asset));
            if (bytes.Length < 44 || bytes[0] != 'R' || bytes[8] != 'W') return -1f;
            int format = 0, bits = 0, at = 12;
            while (at + 8 <= bytes.Length)
            {
                var id = System.Text.Encoding.ASCII.GetString(bytes, at, 4);
                var size = BitConverter.ToInt32(bytes, at + 4);
                var body = at + 8;
                if (id == "fmt " && body + 16 <= bytes.Length)
                {
                    format = BitConverter.ToInt16(bytes, body);
                    bits = BitConverter.ToInt16(bytes, body + 14);
                }
                else if (id == "data")
                {
                    if (format != 1 || bits != 16) return -1f;
                    var end = Math.Min(bytes.Length, size < 0 ? bytes.Length : body + size);
                    var peak = 0;
                    for (var i = body; i + 1 < end; i += 2) peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(bytes, i)));
                    return peak / 32768f;
                }
                if (size < 0) break;
                at = body + size + (size & 1);
            }
            return -1f;
        }
    }
}
