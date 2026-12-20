// Anticrunch's items check: the plan step checks its items file with the
// rules Anticrunch reads it by. Copied into the game as Assets/Anticrunch/ by
// the work-plan skill.
//
//   unity test . --mode EditMode --filter Anticrunch.Checks.ItemsCheck --output Logs/anticrunch-items.xml -- -anticrunchKinds code,level
//
// It reports every problem at once. Anticrunch reads the file itself before
// anything is built and has the last word: this is the same rules, run first.
// Run without kinds, as in a run of every test of the project, it does nothing.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Anticrunch.Checks
{
    public class ItemsCheck
    {
        private const int MaxItems = 80;
        private const int MaxTitle = 120;
        private const int MaxSpec = 4000;
        private const int MaxLine = 500;
        private static readonly Regex Id = new Regex("^[a-z0-9][a-z0-9-]*$");
        private static readonly Regex Need = new Regex("^(R-[0-9]{3,6}|STATE-[a-z]{1,20})$");
        private static readonly Regex Look = new Regex("^LOOK-[A-Z]{2,12}-[a-z0-9][a-z0-9-]{0,59}$");
        private static readonly string[] AssetKinds = { "image", "sound", "music", "model", "pack", "other" };
        /// <summary>The kinds of item that can have files made: each says which, or [] for none.</summary>
        private static readonly string[] Makers = { "art", "audio" };

        /// <summary>The items file, filled in by JsonUtility.</summary>
        [Serializable]
        private class ItemsFile
        {
            public Item[] items = null;
        }

        [Serializable]
        private class Item
        {
            public string id = null;
            public string title = null;
            public string kind = null;
            public string spec = null;
            public string[] accept = null;
            public string[] after = null;
            public string milestone = null;
            public string[] reqs = null;
            public string[] look = null;
            public Asset[] assets = null;
        }

        /// <summary>A file the item is to have made, as Anticrunch's list of assets has it before it is there.</summary>
        [Serializable]
        private class Asset
        {
            public string id = null;
            public string kind = null;
            public string path = null;
        }

        [Test]
        public void TheItemsFileCanBeBuilt()
        {
            var kinds = (Args.Value("-anticrunchKinds") ?? "").Split(',').Select(k => k.Trim()).Where(k => k.Length > 0).ToList();
            if (kinds.Count == 0) Assert.Ignore("No kinds named (-anticrunchKinds code,level): nothing to check.");
            var path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, ".anticrunch", "work", "items.json");
            if (!File.Exists(path)) Assert.Fail("There is no .anticrunch/work/items.json.");
            ItemsFile file;
            try
            {
                file = JsonUtility.FromJson<ItemsFile>(File.ReadAllText(path));
            }
            catch (ArgumentException)
            {
                Assert.Fail("items.json is not JSON.");
                return;
            }
            var items = file?.items;
            if (items == null || items.Length == 0) Assert.Fail("It must be { \"items\": [...] } with at least one item.");
            if (items.Length > MaxItems) Assert.Fail($"It has {items.Length} items; a work step takes at most {MaxItems}.");

            var problems = new List<string>();
            var seen = new HashSet<string>();
            var declared = new List<Asset>();
            for (var i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var where = string.IsNullOrWhiteSpace(item.id) ? $"item {i + 1}: " : $"item \"{item.id}\": ";
                void Fail(string problem) => problems.Add(where + problem);
                if (string.IsNullOrWhiteSpace(item.id) || !Id.IsMatch(item.id)) Fail("`id` must be lower-case letters, digits and dashes");
                else if (seen.Contains(item.id)) Fail("this `id` is used by an earlier item");
                else if (item.id.StartsWith("playtest-")) Fail("`id` must not start with \"playtest-\", which is kept for a playtest's items");
                if (string.IsNullOrWhiteSpace(item.title)) Fail("`title` is missing");
                else if (item.title.Length > MaxTitle) Fail($"`title` is longer than {MaxTitle} characters");
                if (string.IsNullOrWhiteSpace(item.kind) || !kinds.Contains(item.kind)) Fail("`kind` must be one of: " + string.Join(", ", kinds));
                if (string.IsNullOrWhiteSpace(item.spec)) Fail("`spec` is missing");
                else if (item.spec.Length > MaxSpec) Fail($"`spec` is {item.spec.Length} characters; at most {MaxSpec}");
                if (item.accept == null || item.accept.Length == 0 || item.accept.Any(l => string.IsNullOrWhiteSpace(l) || l.Length > MaxLine))
                {
                    Fail("`accept` must be a list of at least one line a reviewer can check");
                }
                foreach (var earlier in item.after ?? Array.Empty<string>())
                {
                    if (!seen.Contains(earlier)) Fail($"`after` names \"{earlier}\", which is not an earlier item");
                }
                if (item.milestone != null && item.milestone.Length > MaxTitle) Fail("`milestone` must be a short name");
                foreach (var problem in LinkProblems(item, declared)) Fail(problem);
                if (!string.IsNullOrWhiteSpace(item.id)) seen.Add(item.id);
            }
            if (problems.Count > 0) Assert.Fail(string.Join("\n", problems));
            Debug.Log($"ANTICRUNCH items ok: {items.Length} items");
        }

        /// <summary>What is wrong with `reqs`, `look` and `assets`. Whether the ids are known is Anticrunch's
        /// to say, and so is a field that is no list at all: JsonUtility reads that as one left out.</summary>
        private static IEnumerable<string> LinkProblems(Item item, List<Asset> declared)
        {
            if ((item.reqs ?? Array.Empty<string>()).Any(id => id == null || !Need.IsMatch(id)))
            {
                yield return "`reqs` must be a list of ids of the contract, such as R-001 or STATE-title";
            }
            if ((item.look ?? Array.Empty<string>()).Any(id => id == null || !Look.IsMatch(id)))
            {
                yield return "`look` must be a list of ids of the Look Spec, such as LOOK-CHAR-hero";
            }
            if (item.assets == null)
            {
                if (Makers.Contains(item.kind)) yield return "`assets` is missing: list the files it is to have made, or [] when it makes none";
                yield break;
            }
            for (var i = 0; i < item.assets.Length; i++)
            {
                var asset = item.assets[i];
                var named = asset.id != null && asset.id.Length <= 60 && Id.IsMatch(asset.id);
                var where = named ? $"asset \"{asset.id}\": " : $"asset {i + 1}: ";
                if (!named) yield return where + "`id` must be lower-case letters, digits and dashes, at most 60";
                if (!AssetKinds.Contains(asset.kind)) yield return where + "`kind` must be one of: " + string.Join(", ", AssetKinds);
                if (!InProject(asset.path))
                {
                    yield return where + "`path` must be a file inside the project, such as art-source/hero.png";
                    continue;
                }
                if (!named) continue;
                var other = declared.FirstOrDefault(one => (one.id == asset.id) != string.Equals(one.path, asset.path, StringComparison.OrdinalIgnoreCase));
                if (other != null) yield return where + $"{asset.path} is also \"{other.id}\" at {other.path}: one asset has one id and one path";
                declared.Add(asset);
            }
        }

        /// <summary>A file of the project, not in git's folder or Anticrunch's.</summary>
        private static bool InProject(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || path != path.Trim() || path.Contains("\\") || path.Contains(":")) return false;
            var parts = path.Split('/');
            if (parts.Any(part => part == "" || part == "." || part == "..")) return false;
            return parts[0].ToLowerInvariant() != ".git" && parts[0].ToLowerInvariant() != ".anticrunch";
        }
    }
}
