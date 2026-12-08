// Anticrunch's export check: the done-check of the export step.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill.
//
//   unity test --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Temp/anticrunch-export.xml
//   unity test --mode EditMode --filter Anticrunch.Checks.ExportCheck --output Temp/anticrunch-export.xml -- -anticrunchPack
//
// With -anticrunchPack it first packs build/windows/ into the zip, in place of
// an older one; without it, it only checks.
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
            var project = Directory.GetParent(Application.dataPath).FullName;
            var name = Name();
            var folder = Path.Combine(project, "build", "windows");
            var program = Path.Combine(folder, name + ".exe");
            Assert.That(File.Exists(program), $"There is no {Relative(project, program)}: export the game there (Player settings' product name: {PlayerSettings.productName}).");
            Assert.That(Directory.Exists(Path.Combine(folder, name + "_Data")), $"{name}_Data is not beside {name}.exe: the program cannot start without it.");

            var built = File.GetLastWriteTimeUtc(program);
            var newest = Directory.EnumerateFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".unity") || f.EndsWith(".prefab"))
                .Where(f => !f.Replace('\\', '/').Contains("/Anticrunch/"))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
            if (newest != null)
            {
                Assert.That(File.GetLastWriteTimeUtc(newest) <= built,
                    $"{Relative(project, newest)} changed after the program was exported: export again.");
            }

            var zip = Path.Combine(project, "build", name + "-windows.zip");
            if (Environment.GetCommandLineArgs().Contains("-anticrunchPack", StringComparer.OrdinalIgnoreCase))
            {
                // Packs build/windows/ into the zip first, in place of an older one.
                if (File.Exists(zip)) File.Delete(zip);
                ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, false);
                UnityEngine.Debug.Log($"ANTICRUNCH packed {Relative(project, zip)}: {new FileInfo(zip).Length / 1048576.0:0.0} MB");
            }
            Assert.That(File.Exists(zip), $"There is no {Relative(project, zip)}: zip build/windows/ there.");
            Assert.That(File.GetLastWriteTimeUtc(zip) >= built, "The zip is older than the program: zip it again.");
            using (var archive = ZipFile.OpenRead(zip))
            {
                Assert.That(archive.Entries.Any(e => Path.GetFileName(e.FullName) == name + ".exe"),
                    $"The zip does not hold {name}.exe.");
            }

            var log = Path.Combine(project, "Temp", "anticrunch-export-run.log");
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
                var failures = lines.Select(l => l.Trim()).Where(l => Failure.IsMatch(l)).Take(5).ToList();
                Assert.That(failures, Is.Empty, $"{name}.exe logged: " + string.Join(" | ", failures));
                if (ended) Assert.That(run.ExitCode, Is.EqualTo(0), $"{name}.exe quit by itself with code {run.ExitCode} within {RunSeconds} s.");
            }
            UnityEngine.Debug.Log($"ANTICRUNCH export check passed: {Relative(project, program)} ran {RunSeconds} s on its own");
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
