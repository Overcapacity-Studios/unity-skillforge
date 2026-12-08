// Anticrunch's export check: the done-check of the export step.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Logs/anticrunch-export.xml -- -anticrunchExport
//   unity test . --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Logs/anticrunch-export.xml -- -anticrunchPack
//
// With -anticrunchPack it first packs build/windows/ into the zip, in place of
// an older one, leaving out the folders Unity marks _DoNotShip; with
// -anticrunchExport it only checks. Run with neither, as in a run of every test
// of the project before the game is exported, it does nothing.
//
// The game as one Windows program, build/windows/<Name>.exe with what Unity
// puts beside it, and a zip of that folder, build/<Name>-windows.zip. <Name>
// is the product name of the Player settings in letters and digits only. It
// fails on a program that is not there, one older than the game's newest
// script, scene or prefab, a zip without the program, and a program that does
// not hold up on its own: started outside the Editor, with no window, for ten
// seconds, it must not crash, quit with an error, or log an exception.
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Anticrunch.Checks
{
    public class ExportCheck
    {
        private const int RunSeconds = 10;

        /// <summary>An uncaught exception or a crash, as the program logs them; the bench counts the same lines.</summary>
        private static readonly Regex Failure = new Regex(@"^(?:[A-Za-z_][\w.]*Exception(?::|$)|Crash!!!)");

        /// <summary>The program's name: the product name in letters and digits.</summary>
        public static string Name()
        {
            var name = Regex.Replace(PlayerSettings.productName ?? "", "[^A-Za-z0-9]", "");
            return name.Length > 0 ? name : "Game";
        }

        [Test]
        public void TheProgramIsTheGameAndRunsOnItsOwn()
        {
            var pack = Asked("-anticrunchPack");
            if (!pack && !Asked("-anticrunchExport")) Assert.Ignore("No export asked (-anticrunchExport): nothing to check.");
            var project = Directory.GetParent(Application.dataPath).FullName;
            var name = Name();
            var folder = Path.Combine(project, "build", "windows");
            var program = Path.Combine(folder, name + ".exe");
            Require(File.Exists(program), $"There is no {Relative(project, program)}: export the game there (Player settings' product name: {PlayerSettings.productName}).");
            Require(Directory.Exists(Path.Combine(folder, name + "_Data")), $"{name}_Data is not beside {name}.exe: the program cannot start without it.");

            // Unity exports incrementally: it rewrites only what changed (a code
            // change, Managed/Assembly-CSharp.dll) and leaves the .exe as it
            // was. The export is as new as its newest file.
            var built = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(f => !NotToShip(f.Substring(folder.Length)))
                .Max(File.GetLastWriteTimeUtc);
            var newest = Directory.EnumerateFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".unity") || f.EndsWith(".prefab"))
                .Where(f => !f.Replace('\\', '/').Contains("/Anticrunch/"))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
            if (newest != null)
            {
                Require(File.GetLastWriteTimeUtc(newest) <= built,
                    $"{Relative(project, newest)} changed after the program was exported: export again.");
            }

            var zip = Path.Combine(project, "build", name + "-windows.zip");
            if (pack)
            {
                if (File.Exists(zip)) File.Delete(zip);
                Pack(folder, zip);
                UnityEngine.Debug.Log($"ANTICRUNCH packed {Relative(project, zip)}: {new FileInfo(zip).Length / 1048576.0:0.0} MB");
            }
            Require(File.Exists(zip), $"There is no {Relative(project, zip)}: zip build/windows/ there.");
            Require(File.GetLastWriteTimeUtc(zip) >= built, "The zip is older than the program: zip it again.");
            using (var archive = ZipFile.OpenRead(zip))
            {
                Require(archive.Entries.Any(e => Path.GetFileName(e.FullName) == name + ".exe"),
                    $"The zip does not hold {name}.exe.");
                Require(!archive.Entries.Any(e => NotToShip(e.FullName)),
                    "The zip holds a folder Unity marks _DoNotShip: pack it again with -anticrunchPack.");
            }

            var log = Path.Combine(project, "Logs", "anticrunch-export-run.log");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            if (File.Exists(log)) File.Delete(log);
            var start = new ProcessStartInfo(program, $"-batchmode -nographics -logFile \"{log}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = folder
            };
            using (var run = Process.Start(start))
            {
                Assert.That(run, Is.Not.Null, $"{name}.exe could not be started.");
                var ended = run.WaitForExit(RunSeconds * 1000);
                if (!ended)
                {
                    run.Kill();
                    run.WaitForExit(5000);
                }
                var lines = File.Exists(log) ? ReadShared(log) : Array.Empty<string>();
                var failures = lines.Select(l => l.Trim()).Where(l => Failure.IsMatch(l)).Distinct().Take(5).ToList();
                if (failures.Count > 0) Assert.Fail($"{name}.exe logged: " + string.Join(" | ", failures));
                if (ended) Assert.That(run.ExitCode, Is.EqualTo(0), $"{name}.exe quit by itself with code {run.ExitCode} within {RunSeconds} s.");
            }
            UnityEngine.Debug.Log($"ANTICRUNCH export check passed: {Relative(project, program)} ran {RunSeconds} s on its own");
        }

        /// <summary>
        /// Packs the program's folder into the zip, its files at the zip's top,
        /// leaving out what Unity puts beside it for the developer only (a
        /// folder ending in _DoNotShip, such as Burst's debug information).
        /// </summary>
        private static void Pack(string folder, string zip)
        {
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var entry = file.Substring(folder.Length).TrimStart('\\', '/').Replace('\\', '/');
                    if (NotToShip(entry)) continue;
                    archive.CreateEntryFromFile(file, entry, System.IO.Compression.CompressionLevel.Optimal);
                }
            }
        }

        private static bool NotToShip(string entry) =>
            entry.Replace('\\', '/').Split('/').Any(part => part.EndsWith("_DoNotShip", StringComparison.OrdinalIgnoreCase));

        private static bool Asked(string flag) =>
            Environment.GetCommandLineArgs().Contains(flag, StringComparer.OrdinalIgnoreCase);

        /// <summary>Fails with the sentence alone, not NUnit's "Expected: True".</summary>
        private static void Require(bool holds, string problem)
        {
            if (!holds) Assert.Fail(problem);
        }

        private static string[] ReadShared(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd().Split('\n');
            }
        }

        private static string Relative(string project, string path) =>
            path.Substring(project.Length).TrimStart('\\', '/').Replace('\\', '/');
    }
}
