// Anticrunch's states check: the judge of the two runs. Copied into the game
// as Assets/Anticrunch/ by the work-plan skill. Do not edit it in the game.
//
// Its rules, ids and thresholds are those of unreal-agent-skills'
// skills/unreal-verify/scripts/states.py, the judge of the Unreal pipeline's
// states check, on the same kind of evidence (states.cs writes it). A Unity
// project has no Python to run that one, so this is the same judge in C#:
// a rule changed in one is changed in the other. Only what is read from the
// game's sources is Unity's own: IMGUI (OnGUI) in place of an AHUD's canvas,
// and the old Input Manager and the devices read directly in place of
// Unreal's raw key reads.
//
// What is held, and the finding of each (its subject is what one item fixes):
//   - every state a run counted: photographed and read the frame it counted, still shown the
//     frame after, its picture written; the same states in both runs;
//   - the states the contract asks for (the newest revision kept in .anticrunch/contract/, else
//     design/CONTRACT.json, `states`; all seven without one), each shown, in the order of a game:
//     the title first; play after it, with a UI Toolkit HUD (an element named hud); a pause screen
//     during play, with the game paused behind it; the settings opened from the pause screen or
//     the title and left back to it; a lose screen after play; play again after it (retry); a win
//     screen after play, after the retry when there is one;
//   - each screen and the HUD over play, at both sizes: photographed; every text inside the
//     picture, at least 18 pixels high at 1080 (12 at 720), drawn against what is behind it at a
//     contrast of at least 4.5 to 1, and not over another text (the measures of the game-ui-ux
//     skill of awesome-gamedev-agent-skills, Apache-2.0, modified: see NOTICE);
//   - the keys (adapted from its input-systems skill, Apache-2.0, modified: see NOTICE): Input
//     System actions; every action a keyboard or mouse key and a gamepad button; no key on two
//     actions at once; the pause screen opened by a key an action maps; no key or device read
//     directly in the game's C#;
//   - the settings (its save-systems skill, the same way): a volume slider; changed in the first
//     run; and shown again, as the first run left them, when the game is started again;
//   - no interface drawn with IMGUI: no OnGUI in the game's C#.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Anticrunch.Checks
{
    [Serializable]
    public class StatesFinding
    {
        public string id;
        public string where;
        public string what;
        public string why;
        public string subject;
    }

    [Serializable]
    public class StatesReport
    {
        public int version = 1;
        public List<StatesFinding> findings = new List<StatesFinding>();
        public List<StatesFinding> allowed = new List<StatesFinding>();
        /// <summary>Set, with no findings, when the runs cannot be judged.</summary>
        public string error;
    }

    /// <summary>What a run's texts measured, for ui-review: measure.json beside its flow.json.</summary>
    [Serializable]
    public class Measured
    {
        public int[] size;
        public List<MeasuredScreen> screens = new List<MeasuredScreen>();
        public List<StatesFinding> problems = new List<StatesFinding>();
    }

    [Serializable]
    public class MeasuredScreen
    {
        public string state;
        public List<MeasuredText> texts = new List<MeasuredText>();
    }

    [Serializable]
    public class MeasuredText
    {
        public string name;
        public string text;
        public float[] box;
        public float px;
        public float leastPx;
        public bool clipped;
        /// <summary>0 when it could not be measured.</summary>
        public float contrast;
        public int[] drawn;
        public int[] behind;
    }

    public static class StatesJudge
    {
        public const string ReportFile = ".anticrunch/work/final/states.json";
        public static readonly string[] GameStates = { "title", "play", "pause", "settings", "fail", "retry", "win" };

        // The least contrast of a text against what is behind it (WCAG 2 and Xbox Accessibility
        // Guideline 102), the least height of its letters at 1080 (Xbox Accessibility Guideline
        // 101, for a PC game), and how much two texts may overlap: a quarter of the smaller.
        public const float MinContrast = 4.5f;
        public const float MinPx1080 = 18f;
        public const float MostOverlap = 0.25f;
        // A slider or a box is the same when it moved by less than this.
        public const float SameValue = 0.01f;
        // A pixel is the text's own when it is within this of the text's colour, and what is
        // behind it when it is farther than that from it.
        public const float TextNear = 60f;
        public const float BackFar = 80f;

        private static readonly Regex RawKeys = new Regex(
            @"\bInput\s*\.\s*(GetKey|GetKeyDown|GetKeyUp|GetButton|GetButtonDown|GetButtonUp|GetAxis|GetAxisRaw|GetMouseButton|GetMouseButtonDown|GetMouseButtonUp|anyKey|anyKeyDown|inputString)\b" +
            @"|\b(Keyboard|Gamepad|Mouse|Joystick)\s*\.\s*current\b");
        private static readonly Regex Imgui = new Regex(@"\bvoid\s+OnGUI\s*\(");

        public sealed class Unjudged : Exception
        {
            public Unjudged(string why) : base(why)
            {
            }
        }

        private sealed class Report
        {
            public readonly List<StatesFinding> Findings = new List<StatesFinding>();
            private readonly HashSet<string> _ids = new HashSet<string>();

            public void Add(string id, string where, string what, string why, string subject)
            {
                if (!_ids.Add(id)) return;
                Findings.Add(new StatesFinding { id = id, where = where, what = what, why = why, subject = subject });
            }

            public void Add(StatesFinding finding) => Add(finding.id, finding.where, finding.what, finding.why, finding.subject);
        }

        // ---- the report -----------------------------------------------------------------------

        public static void WriteError(string project, string why)
        {
            Write(project, new StatesReport { error = why.Length > 480 ? why.Substring(0, 477) + "..." : why });
        }

        private static void Write(string project, StatesReport report)
        {
            var path = Path.Combine(project, ReportFile);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var json = JsonUtility.ToJson(report, true);
            // JsonUtility writes an empty string for a null one: a report with findings says no error.
            if (report.error == null) json = Regex.Replace(json, ",\\s*\"error\": \"\"", "");
            File.WriteAllText(path, json + "\n");
        }

        /// <summary>Judges the two runs under .anticrunch/work/final/states and writes the report. Never throws.</summary>
        public static StatesReport Judge(string project)
        {
            StatesReport result;
            try
            {
                result = new StatesReport { findings = Findings(project) };
            }
            catch (Unjudged problem)
            {
                result = new StatesReport { error = "the states could not be judged: " + problem.Message };
            }
            catch (Exception problem)
            {
                result = new StatesReport { error = "the states could not be judged: " + problem.Message };
            }
            if (result.error != null) WriteError(project, result.error);
            else Write(project, result);
            Debug.Log(result.error ?? $"ANTICRUNCH states: {result.findings.Count} findings. The report is {ReportFile}");
            foreach (var finding in result.findings) Debug.Log($"ANTICRUNCH states: {finding.subject}: {finding.what}, in {finding.where}");
            return result;
        }

        public static List<StatesFinding> Findings(string project)
        {
            var final = Path.Combine(project, ".anticrunch", "work", "final", "states");
            var wanted = RequiredStates(project, out var why);
            var report = new Report();
            var runs = new List<(string label, int width, int height, string folder, Flow flow)>();
            foreach (var (label, width, height) in StatesRun.Sizes)
            {
                var folder = Path.Combine(final, label);
                var flow = ReadRun(folder);
                if (!(flow.verdict ?? "").StartsWith("ok"))
                {
                    throw new Unjudged($"the play-through of the run at {width} x {height} did not pass: {(string.IsNullOrEmpty(flow.verdict) ? "no verdict" : flow.verdict)}");
                }
                if (flow.size == null || flow.size.Length != 2 || flow.size[0] != width || flow.size[1] != height)
                {
                    throw new Unjudged($"the run at {width} x {height} was drawn at {string.Join(" x ", flow.size ?? new int[0])}");
                }
                runs.Add((label, width, height, folder, flow));
            }
            var first = runs[0].flow;
            var second = runs[1].flow;
            var sources = GameSources(project);
            var seen = JudgeFlow(report, first, wanted);
            JudgeSizes(report, first, second);
            JudgeKeys(report, first, seen, sources);
            JudgeSettings(report, first, second, wanted);
            JudgeImgui(report, sources);
            foreach (var (label, width, height, folder, flow) in runs)
            {
                var size = $"{width} x {height}";
                foreach (var finding in EvidenceFindings(flow, folder, size, height)) report.Add(finding);
                foreach (var finding in TextFindings(flow, folder, size, height, null)) report.Add(finding);
            }
            Debug.Log($"ANTICRUNCH states: asked for {string.Join(", ", wanted)} ({why}); seen {string.Join(" > ", seen.Select(e => e.state).DefaultIfEmpty("nothing"))}");
            return report.Findings;
        }

        /// <summary>Measures the screens of one run (a ui item's capture): measure.json beside its flow.json.</summary>
        public static void Measure(string folder)
        {
            var flow = ReadRun(folder);
            var height = flow.size != null && flow.size.Length > 1 && flow.size[1] > 0 ? flow.size[1] : 1080;
            var measured = new Measured { size = flow.size };
            var label = flow.size != null && flow.size.Length > 1 ? $"{flow.size[0]} x {flow.size[1]}" : "?";
            measured.problems = TextFindings(flow, folder, label, height, measured);
            File.WriteAllText(Path.Combine(folder, "measure.json"), JsonUtility.ToJson(measured, true) + "\n");
            Debug.Log($"ANTICRUNCH states: measured {measured.screens.Count} screens at {label}, {measured.problems.Count} problems");
        }

        // ---- what a run wrote -----------------------------------------------------------------

        public static Flow ReadRun(string folder)
        {
            var path = Path.Combine(folder, "flow.json");
            if (!File.Exists(path)) throw new Unjudged($"the run wrote no {path}: it ended before it was written");
            Flow flow;
            try
            {
                flow = JsonUtility.FromJson<Flow>(File.ReadAllText(path));
            }
            catch (ArgumentException e)
            {
                throw new Unjudged($"{path} is not JSON: {e.Message}");
            }
            if (flow == null || flow.version != 1 || flow.flow == null) throw new Unjudged($"{path} is not a states flow");
            return flow;
        }

        [Serializable]
        private class ContractStates
        {
            public string[] states;
        }

        /// <summary>
        /// The contract the check holds the game to, as a path in the project: the newest revision
        /// Anticrunch kept (.anticrunch/contract/rev-n.json: what the user agreed, a Leave out
        /// included), else design/CONTRACT.json, else null.
        /// </summary>
        public static string ContractFile(string project)
        {
            var kept = Path.Combine(project, ".anticrunch", "contract");
            if (Directory.Exists(kept))
            {
                var numbers = Directory.GetFiles(kept).Select(Path.GetFileName)
                    .Select(name => Regex.Match(name, @"^rev-(\d+)\.json$")).Where(m => m.Success)
                    .Select(m => int.Parse(m.Groups[1].Value)).ToList();
                if (numbers.Count > 0) return $".anticrunch/contract/rev-{numbers.Max()}.json";
            }
            return File.Exists(Path.Combine(project, "design", "CONTRACT.json")) ? "design/CONTRACT.json" : null;
        }

        public static List<string> RequiredStates(string project, out string why)
        {
            var relative = ContractFile(project);
            if (relative == null)
            {
                why = "no contract: every state is asked for";
                return GameStates.ToList();
            }
            string[] states;
            try
            {
                var text = File.ReadAllText(Path.Combine(project, relative));
                states = JsonUtility.FromJson<ContractStates>(text)?.states;
            }
            catch (Exception e)
            {
                throw new Unjudged($"cannot read the states of {relative}: {e.Message}");
            }
            if (states == null || !states.All(GameStates.Contains))
            {
                throw new Unjudged($"cannot read the states of {relative}: `states` is not a list of {string.Join(", ", GameStates)}");
            }
            why = "the states of " + relative;
            return GameStates.Where(states.Contains).ToList();
        }

        /// <summary>The game's own C# under Assets/, Anticrunch's checks left out: {relative path: text}.</summary>
        public static Dictionary<string, string> GameSources(string project)
        {
            var found = new Dictionary<string, string>();
            var assets = Path.Combine(project, "Assets");
            if (!Directory.Exists(assets)) return found;
            foreach (var path in Directory.GetFiles(assets, "*.cs", SearchOption.AllDirectories))
            {
                var relative = path.Substring(project.Length).TrimStart('/', '\\').Replace('\\', '/');
                if (relative.StartsWith("Assets/Anticrunch/", StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    found[relative] = File.ReadAllText(path);
                }
                catch (IOException)
                {
                }
            }
            return found;
        }

        // ---- the judge ------------------------------------------------------------------------

        private static string SubjectOf(string state) => state == "play" ? "HUD" : "STATE-" + state;

        public static List<FlowEntry> JudgeFlowFor(List<StatesFinding> into, Flow flow, List<string> wanted)
        {
            var report = new Report();
            var seen = JudgeFlow(report, flow, wanted);
            into.AddRange(report.Findings);
            return seen;
        }

        private static List<FlowEntry> JudgeFlow(Report report, Flow flow, List<string> wanted)
        {
            var seen = flow.flow.Where(e => e != null && !string.IsNullOrEmpty(e.state)).ToList();
            var states = seen.Select(e => e.state).ToList();
            const string where = "the states flow at 1920 x 1080";
            var order = states.Count > 0 ? string.Join(" > ", states) : "nothing";

            int? After(string state, int start)
            {
                for (var i = start; i < states.Count; i++)
                {
                    if (states[i] == state) return i;
                }
                return null;
            }

            void Missing(string state, string what) =>
                report.Add("state-" + state, where, what, "the contract asks for it; the game went " + order, SubjectOf(state));

            if (wanted.Contains("title"))
            {
                if (!states.Contains("title")) Missing("title", "no title screen was shown");
                else if (states[0] != "title")
                {
                    report.Add("state-title-first", where, "the title screen was not the first thing shown",
                        "a game opens on its title; it went " + order, "STATE-title");
                }
            }
            var start = states.Contains("title") && wanted.Contains("title") ? states.IndexOf("title") : 0;
            var firstPlay = After("play", start);
            if (wanted.Contains("play") && firstPlay == null) Missing("play", "the game was never played after the title");
            if (firstPlay != null && seen.Any(e => e.state == "play" && !e.hud))
            {
                report.Add("hud-ui-toolkit", where, "play showed no UI Toolkit HUD: no element named hud was shown",
                    "text and pictures over play are a UI Toolkit element (core-ui-toolkit), never IMGUI", "HUD");
            }
            if (wanted.Contains("pause"))
            {
                var pause = firstPlay != null ? After("pause", firstPlay.Value) : null;
                if (pause == null) Missing("pause", "no pause screen was shown during play");
                else if (!seen[pause.Value].paused)
                {
                    report.Add("state-pause-paused", where, "the game ran on behind the pause screen",
                        "a pause screen stops the game: nothing moves, no clock runs (Time.timeScale 0)", "STATE-pause");
                }
            }
            if (wanted.Contains("settings"))
            {
                var visits = Enumerable.Range(0, states.Count).Where(i => states[i] == "settings").ToList();
                if (visits.Count == 0) Missing("settings", "no settings screen was shown");
                else
                {
                    var index = visits[0];
                    var came = index > 0 ? states[index - 1] : "nothing";
                    var went = index + 1 < states.Count ? states[index + 1] : "the end";
                    if (came != "pause" && came != "title")
                    {
                        report.Add("state-settings-from", where, "the settings screen was opened from " + came,
                            "it is opened from the pause screen or the title", "STATE-settings");
                    }
                    else if (went != came)
                    {
                        report.Add("state-settings-back", where, $"leaving the settings screen went to {went}, not back to the {came} screen",
                            "Back on a screen goes back to the one it came from", "STATE-settings");
                    }
                }
            }
            int? fail = null;
            if (wanted.Contains("fail"))
            {
                fail = firstPlay != null ? After("fail", firstPlay.Value) : null;
                if (fail == null) Missing("fail", "no lose screen was shown after play");
            }
            int? again = null;
            if (wanted.Contains("retry"))
            {
                var lost = fail ?? (states.Contains("fail") ? states.IndexOf("fail") : (int?)null);
                again = lost != null ? After("play", lost.Value + 1) : null;
                if (again == null) Missing("retry", "the game was not played again after the lose screen");
            }
            if (wanted.Contains("win"))
            {
                var since = again ?? firstPlay;
                if (since == null || After("win", since.Value) == null)
                {
                    Missing("win", "no win screen was shown after play" + (again != null ? " again after the lose screen" : ""));
                }
            }
            return seen;
        }

        private static void JudgeKeys(Report report, Flow flow, List<FlowEntry> seen, Dictionary<string, string> sources)
        {
            const string subject = "input bindings";
            var play = flow.input.FirstOrDefault(m => m.moment == "play");
            if (seen.Any(e => e.state == "play") && play == null)
            {
                report.Add("input-unread", "the keys mapped in play", "the game was played and its keys were never read",
                    "the check reads the keys the frame play counts; a run without them cannot be audited", subject);
            }
            if (play != null && (!play.inputSystem || play.mappings.Count == 0))
            {
                report.Add("input-system", "the keys mapped in play", "the game maps no keys with Input System actions",
                    "every action is an Input System action with its bindings, so that a key can be listed and changed", subject);
            }
            foreach (var moment in flow.input)
            {
                var where = moment.moment == "play" ? "the keys mapped in play" : $"the keys mapped on the {moment.moment} screen";
                var actions = moment.mappings.GroupBy(m => m.action ?? "").OrderBy(g => g.Key, StringComparer.Ordinal);
                foreach (var action in actions)
                {
                    if (!action.Any(m => !m.gamepad))
                    {
                        report.Add($"input-{action.Key}-keyboard", where, $"the action {action.Key} has no keyboard or mouse key",
                            "every action has a keyboard or mouse key and a gamepad button", subject);
                    }
                    if (!action.Any(m => m.gamepad || m.both))
                    {
                        report.Add($"input-{action.Key}-gamepad", where, $"the action {action.Key} has no gamepad button",
                            "every action has a keyboard or mouse key and a gamepad button", subject);
                    }
                }
                foreach (var key in moment.mappings.GroupBy(m => m.key ?? "").OrderBy(g => g.Key, StringComparer.Ordinal))
                {
                    var who = key.Select(m => m.action).Distinct().OrderBy(a => a, StringComparer.Ordinal).ToList();
                    if (who.Count > 1)
                    {
                        report.Add($"input-{moment.moment}-{key.Key}-shared", where, $"the key {key.Key} is on {string.Join(" and ", who)} at once",
                            "one key does one thing at a time; two actions on it fire together", subject);
                    }
                }
            }
            var pause = seen.FirstOrDefault(e => e.state == "pause");
            if (pause != null && play != null && play.mappings.Count > 0)
            {
                var mapped = new HashSet<string>(play.mappings.Where(m => !m.gamepad).Select(m => m.key));
                if (string.IsNullOrEmpty(pause.key))
                {
                    report.Add("input-pause-key", "the pause screen", "the pause screen opened with no key pressed before it",
                        "the player opens the pause screen with a key", subject);
                }
                else if (!mapped.Contains(pause.key))
                {
                    report.Add("input-pause-key", "the pause screen", $"the pause screen was opened by {pause.key}, which no action maps in play",
                        "the pause key is an Input System action, so that it can be listed and changed", subject);
                }
            }
            foreach (var pair in sources.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                var found = RawKeys.Matches(Code(pair.Value)).Cast<Match>().Select(m => m.Value.Replace(" ", "")).Distinct().OrderBy(v => v, StringComparer.Ordinal).ToList();
                if (found.Count > 0)
                {
                    report.Add("input-raw-" + pair.Key, pair.Key, "reads keys directly with " + string.Join(", ", found),
                        "a key read by its name cannot be changed or played with a gamepad: read an Input System action", subject);
                }
            }
        }

        private static void JudgeSettings(Report report, Flow first, Flow second, List<string> wanted)
        {
            if (!wanted.Contains("settings")) return;
            const string subject = "STATE-settings";
            if (first.settings.Count == 0) return;
            var entry = Values(first.settings[0].entry);
            var left = Values(first.settings[first.settings.Count - 1].exit);
            if (!left.Any(v => v.Value.kind == "slider" && v.Key.ToLowerInvariant().Contains("volume")))
            {
                report.Add("settings-volume", "the settings screen", "it has no volume slider (a Slider whose name has volume in it)",
                    "the settings screen sets the volume at least", subject);
            }
            if (Same(left, entry))
            {
                report.Add("settings-changed", "the settings screen, first run", "the play-through changed nothing on it",
                    "the play-through moves a slider, so that keeping it can be checked", subject);
                return;
            }
            if (second.settings.Count == 0)
            {
                report.Add("settings-unseen-again", "the settings screen, started again",
                    "the game started again never showed the settings screen, so whether the settings are kept cannot be told",
                    "the play-through opens the settings in every run", subject);
                return;
            }
            var shown = Values(second.settings[0].entry);
            var changed = left.Keys.Where(name => !shown.ContainsKey(name) || Math.Abs(left[name].value - shown[name].value) >= SameValue)
                .OrderBy(n => n, StringComparer.Ordinal).ToList();
            if (changed.Count > 0)
            {
                report.Add("settings-kept", "the settings screen, started again",
                    $"the first run left {string.Join(", ", changed.Select(n => $"{n} at {left[n].value:0.###}"))}, and started again the game showed " +
                    string.Join(", ", changed.Select(n => shown.ContainsKey(n) ? $"{n} at {shown[n].value:0.###}" : "no " + n)),
                    "settings are saved when they are changed and loaded when the game starts", subject);
            }
        }

        private static Dictionary<string, FlowValue> Values(FlowValues described)
        {
            var found = new Dictionary<string, FlowValue>();
            foreach (var value in described?.values ?? new List<FlowValue>()) found[value.name ?? ""] = value;
            return found;
        }

        private static bool Same(Dictionary<string, FlowValue> one, Dictionary<string, FlowValue> other) =>
            one.Count == other.Count && one.All(p => other.TryGetValue(p.Key, out var v) && v.kind == p.Value.kind && Math.Abs(v.value - p.Value.value) < SameValue);

        private static void JudgeImgui(Report report, Dictionary<string, string> sources)
        {
            foreach (var pair in sources.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                if (!Imgui.IsMatch(Code(pair.Value))) continue;
                // The HUD's subject, as Unreal's canvas drawing: one ui item builds the HUD and takes IMGUI out.
                report.Add("ui-imgui-" + pair.Key, pair.Key, "it draws an interface with IMGUI (OnGUI)",
                    "text and pictures on screen are UI Toolkit elements (core-ui-toolkit): IMGUI has no layout, no scaling and no style", "HUD");
            }
        }

        /// <summary>The code with its comments and strings blanked out, so that a name in either counts for nothing.</summary>
        public static string Code(string text) =>
            Regex.Replace(text, @"//[^\n]*|/\*.*?\*/|@""(?:[^""]|"""")*""|""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])*'", " ", RegexOptions.Singleline);

        private static void JudgeSizes(Report report, Flow first, Flow second)
        {
            HashSet<string> Counted(Flow flow) => new HashSet<string>(flow.flow.Where(e => e != null && !string.IsNullOrEmpty(e.state)).Select(e => e.state));
            var big = Counted(first);
            var small = Counted(second);
            foreach (var state in big.Union(small).Where(s => big.Contains(s) != small.Contains(s)).OrderBy(s => s, StringComparer.Ordinal))
            {
                var (shown, missed) = big.Contains(state) ? ("1920 x 1080", "1280 x 720") : ("1280 x 720", "1920 x 1080");
                report.Add($"state-{state}-sizes", "the states flow at both sizes", $"it was shown at {shown} and not at {missed}",
                    "the game is checked at both sizes, and goes through the same screens at each", SubjectOf(state));
            }
        }

        public static List<StatesFinding> EvidenceFindings(Flow flow, string folder, string label, int height)
        {
            var found = new List<StatesFinding>();
            var counted = flow.flow.Where(e => e != null && !string.IsNullOrEmpty(e.state)).Select(e => e.state).Distinct().ToList();
            foreach (var state in counted)
            {
                var where = (state == "play" ? "the HUD over play" : $"the {state} screen") + " at " + label;
                var described = flow.screens.LastOrDefault(s => s.state == state);
                const string why = "a screen stays up until the player answers it; the check photographs it the frame it counts, three frames in";
                string what;
                if (described == null) what = "it was counted and never photographed or read";
                else if (!described.held) what = "it was gone the frame after its picture was taken: shown too briefly to be seen";
                else if (!File.Exists(Path.Combine(folder, "screens", state + ".png"))) what = "its picture was not written";
                else continue;
                found.Add(new StatesFinding { id = $"{state}-{height}-picture", where = where, what = what, why = why, subject = SubjectOf(state) });
            }
            return found;
        }

        /// <summary>What is wrong with the texts of each screen of one run; with <paramref name="measured"/>, what was measured of each.</summary>
        public static List<StatesFinding> TextFindings(Flow flow, string folder, string label, int height, Measured measured)
        {
            var found = new List<StatesFinding>();
            var width = flow.size != null && flow.size.Length > 0 ? flow.size[0] : 0;
            var tall = flow.size != null && flow.size.Length > 1 ? flow.size[1] : 0;
            var least = MinPx1080 * height / 1080f;
            foreach (var described in flow.screens.OrderBy(s => s.state, StringComparer.Ordinal))
            {
                var state = described.state;
                var subject = SubjectOf(state);
                var where = (state == "play" ? "the HUD over play" : $"the {state} screen") + " at " + label;
                var rows = new MeasuredScreen { state = state };
                measured?.screens.Add(rows);
                if (!described.read)
                {
                    // Play with no HUD: hud-ui-toolkit says so, once.
                    if (state != "play")
                    {
                        found.Add(F($"{state}-{height}-widget", where, "nothing of it could be read: no element was shown",
                            "the check reads the screen's UI Toolkit element", subject));
                    }
                    continue;
                }
                // A state with no picture is EvidenceFindings'; its texts are still held to their sizes.
                var picture = described.held ? Picture(Path.Combine(folder, "screens", state + ".png")) : null;
                try
                {
                    foreach (var text in described.texts)
                    {
                        var name = string.IsNullOrEmpty(text.name) ? "text" : text.name;
                        var box = text.box != null && text.box.Length == 4 ? text.box : new float[4];
                        var row = new MeasuredText { name = name, text = text.text, box = box, px = Round(text.px), leastPx = Round(least) };
                        rows.texts.Add(row);
                        var quote = "\"" + ((text.text ?? "").Length > 40 ? text.text.Substring(0, 40) : text.text) + "\"";
                        if (box[0] < -2 || box[1] < -2 || box[0] + box[2] > width + 2 || box[1] + box[3] > tall + 2)
                        {
                            row.clipped = true;
                            found.Add(F($"{state}-{height}-{name}-clipped", where, $"the text {quote} runs off the screen",
                                "every text is inside the picture at 1280 x 720 and 1920 x 1080: anchor it to the edge it belongs to", subject));
                        }
                        if (text.px < least)
                        {
                            found.Add(F($"{state}-{height}-{name}-small", where, $"the text {quote} is {text.px:0} pixels high, under {least:0}",
                                "text is at least 18 pixels high at 1920 x 1080 and scales with the screen", subject));
                        }
                        if (picture == null) continue;
                        var colour = text.color != null && text.color.Length == 3 ? text.color : new[] { 255, 255, 255 };
                        if (!MeasureText(picture, box, colour, out var drawn, out var behind))
                        {
                            found.Add(F($"{state}-{height}-{name}-unseen", where,
                                $"the text {quote} was not found in the picture in its colour, so its contrast cannot be told",
                                "a text is drawn as it is given: not faded out, covered or tinted away", subject));
                            continue;
                        }
                        var ratio = Contrast(drawn, behind);
                        row.contrast = Round(ratio, 2);
                        row.drawn = drawn;
                        row.behind = behind;
                        if (ratio < MinContrast)
                        {
                            found.Add(F($"{state}-{height}-{name}-contrast", where,
                                $"the text {quote} is {Hex(drawn)} on {Hex(behind)}, a contrast of {ratio:0.0} to 1",
                                "text has a contrast of at least 4.5 to 1 against what is behind it", subject));
                        }
                    }
                }
                finally
                {
                    if (picture != null) UnityEngine.Object.DestroyImmediate(picture.Texture);
                }
                var texts = described.texts;
                for (var i = 0; i < texts.Count; i++)
                {
                    for (var j = i + 1; j < texts.Count; j++)
                    {
                        if (Overlap(texts[i].box, texts[j].box) <= MostOverlap) continue;
                        found.Add(F($"{state}-{height}-{texts[i].name}-{texts[j].name}-overlap", where,
                            $"the texts \"{Cut(texts[i].text)}\" and \"{Cut(texts[j].text)}\" lie over each other",
                            "texts are laid out in boxes and rows that keep them apart at every size", subject));
                    }
                }
            }
            return found;
        }

        private static StatesFinding F(string id, string where, string what, string why, string subject) =>
            new StatesFinding { id = id, where = where, what = what, why = why, subject = subject };

        private static string Cut(string text) => (text ?? "").Length > 30 ? text.Substring(0, 30) : text ?? "";

        private static float Round(float value, int places = 1) => (float)Math.Round(value, places);

        // ---- pictures -------------------------------------------------------------------------

        /// <summary>A picture's pixels, rows from the top.</summary>
        public sealed class Pixels
        {
            public Texture2D Texture;
            public int Width;
            public int Height;
            public Color32[] Data;

            public Color32 At(int x, int y) => Data[(Height - 1 - y) * Width + x];
        }

        public static Pixels Picture(string path)
        {
            if (!File.Exists(path)) return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new Unjudged("cannot read " + path);
            }
            return new Pixels { Texture = texture, Width = texture.width, Height = texture.height, Data = texture.GetPixels32() };
        }

        public static double Luminance(int[] colour)
        {
            double Channel(int value)
            {
                var v = value / 255.0;
                return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
            }
            return 0.2126 * Channel(colour[0]) + 0.7152 * Channel(colour[1]) + 0.0722 * Channel(colour[2]);
        }

        /// <summary>The contrast ratio of two colours, from 1 to 21.</summary>
        public static float Contrast(int[] one, int[] other)
        {
            var a = Luminance(one);
            var b = Luminance(other);
            return (float)((Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05));
        }

        private static double Distance(Color32 a, int[] b) =>
            Math.Sqrt((a.r - b[0]) * (a.r - b[0]) + (a.g - b[1]) * (a.g - b[1]) + (a.b - b[2]) * (a.b - b[2]));

        private static int[] Rgb(Color32 c) => new int[] { c.r, c.g, c.b };

        /// <summary>
        /// The colour the text is drawn in and the colour behind it, read from the picture inside
        /// its box: the pixel nearest the colour the game gave the text, and the middle of those
        /// far from it. False when the text's colour is not there.
        /// </summary>
        public static bool MeasureText(Pixels picture, float[] box, int[] colour, out int[] drawn, out int[] behind)
        {
            drawn = behind = null;
            int x0 = Math.Max(0, (int)box[0]), y0 = Math.Max(0, (int)box[1]);
            int x1 = Math.Min(picture.Width, (int)(box[0] + box[2])), y1 = Math.Min(picture.Height, (int)(box[1] + box[3]));
            var seen = new List<Color32>();
            for (var y = y0; y < y1; y++)
            {
                for (var x = x0; x < x1; x++) seen.Add(picture.At(x, y));
            }
            if (seen.Count == 0) return false;
            var nearest = seen.OrderBy(p => Distance(p, colour)).First();
            if (Distance(nearest, colour) > TextNear) return false;
            var text = Rgb(nearest);
            var far = seen.Where(p => Distance(p, text) > BackFar).ToList();
            if (far.Count == 0)
            {
                // Nothing in the box is far from the text: what is behind it is as light or as dark.
                var sorted = seen.OrderByDescending(p => Distance(p, text)).ToList();
                far = sorted.Take(Math.Max(1, sorted.Count / 4)).ToList();
            }
            int Middle(Func<Color32, byte> part) => far.Select(part).OrderBy(v => v).ElementAt(far.Count / 2);
            drawn = text;
            behind = new[] { Middle(p => p.r), Middle(p => p.g), Middle(p => p.b) };
            return true;
        }

        private static string Hex(int[] c) => $"#{c[0]:x2}{c[1]:x2}{c[2]:x2}";

        public static float Overlap(float[] one, float[] other)
        {
            if (one == null || other == null || one.Length < 4 || other.Length < 4) return 0f;
            var x = Math.Max(0f, Math.Min(one[0] + one[2], other[0] + other[2]) - Math.Max(one[0], other[0]));
            var y = Math.Max(0f, Math.Min(one[1] + one[3], other[1] + other[3]) - Math.Max(one[1], other[1]));
            var smaller = Math.Min(one[2] * one[3], other[2] * other[3]);
            return smaller > 0 ? x * y / smaller : 0f;
        }
    }
}
