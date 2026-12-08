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
                if (!string.IsNullOrWhiteSpace(item.id)) seen.Add(item.id);
            }
            if (problems.Count > 0) Assert.Fail(string.Join("\n", problems));
            Debug.Log($"ANTICRUNCH items ok: {items.Length} items");
        }
    }
}
