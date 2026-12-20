// Anticrunch's states check: the game's screens in their order, what each
// shows, the keys it maps and whether its settings are kept. Copied into the
// game as Assets/Anticrunch/ by the work-plan skill. Do not edit it in the game.
//
// The final check of a Polished MVP (Anticrunch runs it; nobody else needs to):
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-states-1080.xml -- -anticrunchStates 1080 && unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-states-720.xml -- -anticrunchStates 720 || exit 10
//
// Each run plays the game's play-through (Assets/_Project/States/playthrough.json)
// from the first scene of the build's scene list, with the interface laid out
// at 1920 x 1080, then, in a second Editor so that the game is started again,
// at 1280 x 720. Each writes what it saw to .anticrunch/work/final/states/<1080|720>/:
// flow.json, and screens/<state>.png, each state photographed the frame it is
// counted. The second run then judges both (StatesJudge) and writes the report
// .anticrunch/work/final/states.json in the form of an audit's: it passes
// with no finding, and fails with findings, or with the report's `error` when
// the runs cannot be judged. `|| exit 10` gives Anticrunch the audit's exit
// code: the Unity CLI says 8 of every failed test, whatever its reason.
//
// The capture of a ui item (Anticrunch runs it after the item's play check):
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.States --output Logs/anticrunch-ui.xml -- -anticrunchItem <item id> -anticrunchUi
//
// plays the same play-through at both sizes in one Editor into
// .anticrunch/work/<item id>/ui-1080/ and ui-720/, and writes measure.json
// beside each flow.json: every text's contrast, size and place, for ui-review.
//
// The play-through is the game's own file, which each ui item extends:
//
//   { "steps": [
//       { "press": "Submit" },             an action of the game (its first keyboard key), or a key: "escape"
//       { "waitFor": "play", "within": 5 },  until that state is counted, at most so many seconds (30)
//       { "click": "settings-button" },     a Button of the screen that is up, by its name
//       { "move": "music-volume" },         a Slider moved by a quarter of its range, a Toggle flipped, a choice changed
//       { "call": "MyGame.Cheats.Lose" },   a static method with no parameters, by its full name
//       { "wait": 1.5 } ] }                 seconds of game time
//
// A state is known by the name of a UI Toolkit element that is shown:
// title-screen, pause-screen, settings-screen, fail-screen and win-screen
// (settings first when two are up), and play when none is, half a second
// after the scene loaded; the HUD is an element named hud. A screen drawn with
// IMGUI (OnGUI) or uGUI has no such element and is no screen here. A state
// counts once it has been shown three frames in a row; "retry" is play after
// a fail. The game is paused when Time.timeScale is 0.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
#if ANTICRUNCH_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Anticrunch.Checks
{
    public class States
    {
        [UnityTest]
        [Timeout(900000)]
        public IEnumerator PlaysTheStates()
        {
            var size = Args.Value("-anticrunchStates");
            var item = Args.Value("-anticrunchItem");
            if (size == null && !(item != null && Args.Has("-anticrunchUi")))
            {
                Assert.Ignore("Neither -anticrunchStates nor -anticrunchItem with -anticrunchUi: nothing to check.");
            }
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Fail(size != null, "There is no graphics device: the Editor was started with -nographics and draws nothing.");
            }
            if (size != null)
            {
                var run = StatesRun.Sizes.FirstOrDefault(s => s.label == size);
                if (run.label == null) Fail(true, "-anticrunchStates is 1080 or 720, not " + size + ".");
                var root = StatesRun.FinalFolder;
                // The first run starts a check: what an earlier one left is not this one's.
                if (size == "1080" && Directory.Exists(root)) Directory.Delete(root, true);
                Flow flow = null;
                yield return StatesRun.Play(Path.Combine(root, run.label), run.width, run.height, f => flow = f);
                if (size != "720") yield break;
                var report = StatesJudge.Judge(Launch.ProjectFolder);
                if (report.error != null) Fail(true, report.error);
                if (report.findings.Count > 0)
                {
                    Assert.Fail($"The states check found {report.findings.Count} things: see .anticrunch/work/final/states.json.\n" +
                        string.Join("\n", report.findings.Select(f => $"- {f.subject}: {f.what}, in {f.where}")));
                }
                yield break;
            }
            if (item.StartsWith(".") || item.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                Assert.Fail("Name the item by its id: -anticrunchItem <item id>.");
            }
            var work = Path.Combine(Launch.ProjectFolder, ".anticrunch", "work", item);
            var shown = 0;
            foreach (var (label, width, height) in StatesRun.Sizes)
            {
                var folder = Path.Combine(work, "ui-" + label);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Flow flow = null;
                yield return StatesRun.Play(folder, width, height, f => flow = f);
                StatesJudge.Measure(folder);
                shown += flow.screens.Count;
            }
            if (shown == 0) Assert.Fail("The game showed no screen and no HUD: there was nothing to photograph.");
        }

        /// <summary>Fails the check; in the final check first writes why into the report, for Anticrunch to show.</summary>
        public static void Fail(bool final, string why)
        {
            if (final) StatesJudge.WriteError(Launch.ProjectFolder, why);
            Assert.Fail(why);
        }
    }

    // ---- what a run writes: flow.json ------------------------------------------------------

    [Serializable]
    public class Flow
    {
        public int version = 1;
        public string engine = "unity";
        /// <summary>"ok" when the play-through ran to its end, else what went wrong.</summary>
        public string verdict = "";
        public int[] size = new int[2];
        public List<FlowEntry> flow = new List<FlowEntry>();
        public List<FlowScreen> screens = new List<FlowScreen>();
        public List<FlowVisit> settings = new List<FlowVisit>();
        public List<FlowMoment> input = new List<FlowMoment>();
    }

    [Serializable]
    public class FlowEntry
    {
        public string state;
        public bool paused;
        public bool hud;
        /// <summary>The key the play-through pressed last before the state came, or "".</summary>
        public string key = "";
    }

    [Serializable]
    public class FlowScreen
    {
        public string state;
        /// <summary>The scene that was playing when it was read: the beauty pictures' HUD picture of it is this one's.</summary>
        public string scene;
        /// <summary>False when the state was gone the frame after its picture.</summary>
        public bool held = true;
        /// <summary>Picture pixels per point of the panel.</summary>
        public float scale = 1f;
        public bool read = true;
        public List<FlowText> texts = new List<FlowText>();
    }

    [Serializable]
    public class FlowText
    {
        public string name;
        public string text;
        /// <summary>The colour the text is given, 0 to 255 a channel.</summary>
        public int[] color = new int[3];
        /// <summary>Its font size in points of the panel, and in pixels of the picture.</summary>
        public float size;
        public float px;
        /// <summary>x, y, width, height in pixels of the picture, from its top left.</summary>
        public float[] box = new float[4];
    }

    [Serializable]
    public class FlowVisit
    {
        public FlowValues entry = new FlowValues();
        public FlowValues exit = new FlowValues();
    }

    [Serializable]
    public class FlowValues
    {
        public List<FlowValue> values = new List<FlowValue>();
    }

    [Serializable]
    public class FlowValue
    {
        public string name;
        /// <summary>slider, toggle or choice.</summary>
        public string kind;
        public float value;
    }

    [Serializable]
    public class FlowMoment
    {
        /// <summary>play, or pause: the actions enabled when that state was first counted.</summary>
        public string moment;
        public bool inputSystem;
        public List<FlowMapping> mappings = new List<FlowMapping>();
    }

    [Serializable]
    public class FlowMapping
    {
        public string action;
        /// <summary>The control's name ("escape", "buttonSouth"), or a usage in braces ("{Submit}").</summary>
        public string key;
        public bool gamepad;
        /// <summary>A usage, which a keyboard and a gamepad both answer.</summary>
        public bool both;
    }

    [Serializable]
    public class Playthrough
    {
        public PlaythroughStep[] steps = new PlaythroughStep[0];
    }

    [Serializable]
    public class PlaythroughStep
    {
        public string press;
        public string click;
        public string move;
        public string call;
        public string waitFor;
        public float within;
        public float wait;
    }

    // ---- one run --------------------------------------------------------------------------

    public static class StatesRun
    {
        public const string PlaythroughFile = "Assets/_Project/States/playthrough.json";
        public static readonly (string label, int width, int height)[] Sizes = { ("1080", 1920, 1080), ("720", 1280, 720) };
        public static readonly string[] ScreenStates = { "settings", "pause", "fail", "win", "title" };

        private const float Fps = 60f;
        private const int Steady = 3;
        private const int WarmUpFrames = 30;
        private const int PressFrames = 6;
        private const float MostSeconds = 180f;

        public static string FinalFolder => Path.Combine(Launch.ProjectFolder, ".anticrunch", "work", "final", "states");

        /// <summary>Reads the game's play-through; none is no steps.</summary>
        public static Playthrough ReadPlaythrough(out string problem)
        {
            problem = null;
            var path = Path.Combine(Launch.ProjectFolder, PlaythroughFile);
            if (!File.Exists(path)) return new Playthrough();
            var text = File.ReadAllText(path);
            Playthrough play;
            try
            {
                play = JsonUtility.FromJson<Playthrough>(text) ?? new Playthrough();
            }
            catch (ArgumentException e)
            {
                problem = $"{PlaythroughFile} is not JSON: {e.Message}";
                return new Playthrough();
            }
            problem = PlaythroughProblem(text, play);
            return problem == null ? play : new Playthrough();
        }

        /// <summary>The names a play-through's file may use.</summary>
        public static readonly string[] PlaythroughKeys = { "steps", "press", "click", "move", "call", "waitFor", "within", "wait" };

        /// <summary>
        /// What is wrong with a play-through's text, or null: a name the check does not know
        /// ("presss" would otherwise be read as a step that does nothing), a step that does nothing,
        /// or one that does two things (only the first would be done).
        /// </summary>
        public static string PlaythroughProblem(string text, Playthrough play)
        {
            var unknown = System.Text.RegularExpressions.Regex.Matches(text, "\"([^\"\\\\]*)\"\\s*:")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value)
                .Where(name => !PlaythroughKeys.Contains(name)).Distinct().ToList();
            if (unknown.Count > 0)
            {
                return $"{PlaythroughFile} names {string.Join(", ", unknown.Select(n => "\"" + n + "\""))}, which no step has: a step is one of {string.Join(", ", PlaythroughKeys.Skip(1))}";
            }
            for (var i = 0; i < (play.steps ?? new PlaythroughStep[0]).Length; i++)
            {
                var step = play.steps[i];
                var does = new[] { step.press, step.click, step.move, step.call, step.waitFor }.Count(v => !string.IsNullOrEmpty(v)) + (step.wait > 0f ? 1 : 0);
                if (does == 0) return $"step {i + 1} of {PlaythroughFile} does nothing: give it press, click, move, call, waitFor, or wait with a number of seconds";
                // A step does one thing: a second would never be done.
                if (does > 1) return $"step {i + 1} of {PlaythroughFile} does more than one thing: give each of press, click, move, call, waitFor and wait a step of its own";
                if (step.within > 0f && string.IsNullOrEmpty(step.waitFor)) return $"step {i + 1} of {PlaythroughFile} has within with no waitFor";
            }
            return null;
        }

        /// <summary>
        /// Plays the first scene with the play-through at one size, watching the
        /// states, and writes flow.json and screens/*.png into the folder.
        /// </summary>
        public static IEnumerator Play(string folder, int width, int height, Action<Flow> done)
        {
            Directory.CreateDirectory(Path.Combine(folder, "screens"));
            var flow = new Flow { size = new[] { width, height } };
            var play = ReadPlaythrough(out var problem);
            var errors = new List<string>();
            Application.LogCallback listen = (text, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(text);
            };
            var ignoring = LogAssert.ignoreFailingMessages;
            yield return Launch.Scene(null);
            Debug.Log($"ANTICRUNCH states at {width} x {height}: {play.steps.Length} steps");
            Application.logMessageReceived += listen;
            LogAssert.ignoreFailingMessages = true;
            Time.captureDeltaTime = 1f / Fps;
            var watch = new Watch(flow, folder, width, height);
            using (var input = new ScriptedInput())
            {
                try
                {
                    if (problem != null) errors.Add(problem);
                    for (var i = 0; i < WarmUpFrames; i++)
                    {
                        watch.Follow();
                        yield return null;
                    }
                    var frames = 0;
                    var most = (int)(MostSeconds * Fps);
                    foreach (var step in play.steps)
                    {
                        if (errors.Count > 0 || frames > most) break;
                        foreach (var _ in Do(step, input, watch, errors))
                        {
                            watch.Observe();
                            frames++;
                            yield return null;
                        }
                    }
                    for (var i = 0; i < Fps && errors.Count == 0; i++)
                    {
                        watch.Observe();
                        yield return null;
                    }
                    watch.Observe();
                    yield return null;
                    watch.End();
                    if (frames > most) errors.Add($"the play-through did not end within {MostSeconds:0} seconds of game time");
                }
                finally
                {
                    Time.captureDeltaTime = 0f;
                    Application.logMessageReceived -= listen;
                    LogAssert.ignoreFailingMessages = ignoring;
                    Time.timeScale = 1f;
                    watch.Dispose();
                }
            }
            flow.verdict = errors.Count == 0 ? "ok" : "the game logged an error: " + errors[0];
            File.WriteAllText(Path.Combine(folder, "flow.json"), JsonUtility.ToJson(flow, true));
            Debug.Log($"ANTICRUNCH states at {width} x {height}: {string.Join(" > ", flow.flow.Select(e => e.state))}; {flow.verdict}");
            done(flow);
        }

        /// <summary>One step, as the frames it takes.</summary>
        private static IEnumerable<int> Do(PlaythroughStep step, ScriptedInput input, Watch watch, List<string> errors)
        {
            if (!string.IsNullOrEmpty(step.press))
            {
                var key = input.KeyOf(step.press);
                if (key == null)
                {
                    errors.Add($"the play-through presses \"{step.press}\", which is no action with a keyboard key and no key");
                    yield break;
                }
                watch.Pressed(key);
                input.HoldKeys(new[] { key });
                for (var i = 0; i < PressFrames; i++) yield return i;
                input.HoldKeys(new string[0]);
                for (var i = 0; i < PressFrames; i++) yield return i;
            }
            else if (!string.IsNullOrEmpty(step.click))
            {
                var button = watch.Shown<Button>(step.click);
                if (button == null)
                {
                    errors.Add($"the play-through clicks \"{step.click}\", and no Button of that name is shown");
                    yield break;
                }
                Click(button);
                for (var i = 0; i < PressFrames; i++) yield return i;
            }
            else if (!string.IsNullOrEmpty(step.move))
            {
                var control = watch.Shown<VisualElement>(step.move);
                if (control == null || !Move(control))
                {
                    errors.Add($"the play-through moves \"{step.move}\", and no Slider, Toggle or choice of that name is shown");
                    yield break;
                }
                for (var i = 0; i < PressFrames; i++) yield return i;
            }
            else if (!string.IsNullOrEmpty(step.call))
            {
                var why = Call(step.call);
                if (why != null)
                {
                    errors.Add(why);
                    yield break;
                }
                yield return 0;
            }
            else if (!string.IsNullOrEmpty(step.waitFor))
            {
                var most = (int)((step.within > 0 ? step.within : 30f) * Fps);
                for (var i = 0; i < most; i++)
                {
                    if (watch.Last == step.waitFor) yield break;
                    yield return i;
                }
                Debug.Log($"ANTICRUNCH states: {step.waitFor} was not shown within {most / Fps:0.#} s");
            }
            else
            {
                var frames = (int)(Mathf.Max(step.wait, 0f) * Fps);
                for (var i = 0; i < frames; i++) yield return i;
            }
        }

        private static void Click(Button button)
        {
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        /// <summary>Moves a slider by a quarter of its range toward the side with room, flips a toggle, takes the next choice.</summary>
        private static bool Move(VisualElement control)
        {
            switch (control)
            {
                case Slider slider:
                    var span = slider.highValue - slider.lowValue;
                    var up = slider.value + span * 0.25f;
                    slider.value = (slider.highValue >= slider.lowValue ? up <= slider.highValue : up >= slider.highValue) ? up : slider.value - span * 0.25f;
                    return true;
                case SliderInt whole:
                    var step = Mathf.Max(1, (whole.highValue - whole.lowValue) / 4);
                    whole.value = whole.value + step <= whole.highValue ? whole.value + step : whole.value - step;
                    return true;
                case Toggle toggle:
                    toggle.value = !toggle.value;
                    return true;
                case DropdownField choice when choice.choices != null && choice.choices.Count > 1:
                    choice.index = (choice.index + 1) % choice.choices.Count;
                    return true;
                default:
                    return false;
            }
        }

        private static string Call(string name)
        {
            var dot = name.LastIndexOf('.');
            if (dot <= 0) return $"the play-through calls \"{name}\": name a static method as Namespace.Type.Method";
            var typeName = name.Substring(0, dot);
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName)).FirstOrDefault(t => t != null);
            var method = type?.GetMethod(name.Substring(dot + 1), BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (method == null) return $"the play-through calls \"{name}\", and there is no static method of that name with no parameters";
            method.Invoke(null, null);
            return null;
        }

        /// <summary>What a run sees, frame by frame.</summary>
        private sealed class Watch : IDisposable
        {
            private readonly Flow _flow;
            private readonly string _folder;
            private readonly int _width;
            private readonly int _height;
            private readonly Pictures.PanelsAt _panels;
            private string _candidate;
            private int _same;
            private string _key = "";
            private string _picture;
            private FlowVisit _visit;

            public int Counted { get; private set; }
            public string Last { get; private set; }

            public Watch(Flow flow, string folder, int width, int height)
            {
                _flow = flow;
                _folder = folder;
                _width = width;
                _height = height;
                _panels = new Pictures.PanelsAt(width, height);
            }

            public void Follow() => _panels.Follow();

            public void Pressed(string key) => _key = key;

            public void Observe()
            {
                _panels.Follow();
                var now = Current();
                if (_picture != null) Photograph(now);
                if (_visit != null && Last == "settings")
                {
                    var settings = Element("settings-screen");
                    if (settings != null) _visit.exit = ValuesOf(settings);
                }
                _same = now == _candidate ? _same + 1 : 1;
                _candidate = now;
                if (_same < Steady || now == Last) return;
                Count(now);
            }

            public void End()
            {
                if (_picture != null) Photograph(Current());
                if (_visit != null) _flow.settings.Add(_visit);
                _visit = null;
            }

            private void Count(string state)
            {
                if (_visit != null)
                {
                    _flow.settings.Add(_visit);
                    _visit = null;
                }
                var hud = Element("hud") != null;
                _flow.flow.Add(new FlowEntry { state = state, paused = Time.timeScale == 0f, hud = hud, key = _key });
                _key = "";
                Last = state;
                Counted++;
                if ((state == "play" || state == "pause") && _flow.input.All(m => m.moment != state)) _flow.input.Add(Moment(state));
                var known = _flow.screens.FirstOrDefault(s => s.state == state);
                if (known == null || !known.held)
                {
                    if (known != null) _flow.screens.Remove(known);
                    var element = state == "play" ? Element("hud") : Element(state + "-screen");
                    _flow.screens.Add(Read(state, element));
                    _picture = state;
                }
                if (state == "settings")
                {
                    var values = ValuesOf(Element("settings-screen"));
                    _visit = new FlowVisit { entry = values, exit = values };
                }
            }

            /// <summary>The frame after a state was counted: its picture (what the panels drew of the frame it was read), and whether it is still shown.</summary>
            private void Photograph(string now)
            {
                var state = _picture;
                _picture = null;
                var screen = _flow.screens.Last(s => s.state == state);
                screen.held = now == state;
                Pictures.Save(Pictures.Take(_width, _height, _panels), Path.Combine(_folder, "screens", state + ".png"));
            }

            public string Current()
            {
                foreach (var state in ScreenStates)
                {
                    if (Element(state + "-screen") != null) return state;
                }
                return "play";
            }

            /// <summary>The element of that name that is shown, in any document, or null.</summary>
            public VisualElement Element(string name)
            {
                foreach (var document in Documents())
                {
                    var found = document.rootVisualElement?.Query<VisualElement>(name).ToList().FirstOrDefault(Shown);
                    if (found != null) return found;
                }
                return null;
            }

            /// <summary>An element of that name and type inside a screen that is shown.</summary>
            public T Shown<T>(string name) where T : VisualElement
            {
                foreach (var document in Documents())
                {
                    var found = document.rootVisualElement?.Query<T>(name).ToList().FirstOrDefault(Shown);
                    if (found != null) return found;
                }
                return null;
            }

            private static IEnumerable<UIDocument> Documents() =>
                UnityEngine.Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Where(d => d.isActiveAndEnabled);

            private static bool Shown(VisualElement element)
            {
                if (element.panel == null || float.IsNaN(element.worldBound.width) || element.worldBound.width <= 0f || element.worldBound.height <= 0f) return false;
                for (var e = element; e != null; e = e.parent)
                {
                    var style = e.resolvedStyle;
                    if (style.display == DisplayStyle.None || style.visibility == Visibility.Hidden || style.opacity <= 0.01f) return false;
                }
                return true;
            }

            /// <summary>Every text of the element that is shown, in pixels of the picture.</summary>
            private FlowScreen Read(string state, VisualElement element)
            {
                var screen = new FlowScreen { state = state, read = element != null, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name };
                if (element == null) return screen;
                var tree = element.panel.visualTree;
                var scale = tree.layout.width > 0 ? _width / tree.layout.width : 1f;
                screen.scale = scale;
                foreach (var text in element.Query<TextElement>().ToList().Where(t => !string.IsNullOrWhiteSpace(t.text) && Shown(t)))
                {
                    var style = text.resolvedStyle;
                    var c = (Color32)style.color;
                    var box = text.worldBound;
                    screen.texts.Add(new FlowText
                    {
                        name = string.IsNullOrEmpty(text.name) ? text.GetType().Name : text.name,
                        text = text.text.Length > 80 ? text.text.Substring(0, 80) : text.text,
                        color = new int[] { c.r, c.g, c.b },
                        size = style.fontSize,
                        px = style.fontSize * scale,
                        box = new[] { box.x * scale, box.y * scale, box.width * scale, box.height * scale }
                    });
                }
                return screen;
            }

            private static FlowValues ValuesOf(VisualElement settings)
            {
                var values = new FlowValues();
                if (settings == null) return values;
                foreach (var control in settings.Query<VisualElement>().ToList())
                {
                    var name = string.IsNullOrEmpty(control.name) ? null : control.name;
                    switch (control)
                    {
                        case Slider slider:
                            values.values.Add(new FlowValue { name = name ?? slider.label, kind = "slider", value = slider.value });
                            break;
                        case SliderInt whole:
                            values.values.Add(new FlowValue { name = name ?? whole.label, kind = "slider", value = whole.value });
                            break;
                        case Toggle toggle:
                            values.values.Add(new FlowValue { name = name ?? toggle.label, kind = "toggle", value = toggle.value ? 1f : 0f });
                            break;
                        case DropdownField choice:
                            values.values.Add(new FlowValue { name = name ?? choice.label, kind = "choice", value = choice.index });
                            break;
                    }
                }
                return values;
            }

            /// <summary>
            /// The actions enabled now, each binding with its control, as a player would press it:
            /// what the input-binding audit judges (adapted from the input-systems skill of
            /// awesome-gamedev-agent-skills, Apache-2.0, MODIFIED: see NOTICE).
            /// </summary>
            private static FlowMoment Moment(string state)
            {
                var moment = new FlowMoment { moment = state };
#if ANTICRUNCH_INPUT_SYSTEM
                var actions = InputSystem.ListEnabledActions().Where(Games).ToList();
                moment.inputSystem = actions.Count > 0;
                foreach (var action in actions)
                {
                    foreach (var binding in action.bindings)
                    {
                        if (binding.isComposite) continue;
                        var path = binding.effectivePath ?? "";
                        var mapping = Mapping(action.name, path);
                        if (mapping != null && !moment.mappings.Any(m => m.action == mapping.action && m.key == mapping.key && m.gamepad == mapping.gamepad))
                        {
                            moment.mappings.Add(mapping);
                        }
                    }
                }
#endif
                return moment;
            }

#if ANTICRUNCH_INPUT_SYSTEM
            /// <summary>
            /// Whether an enabled action is the game's own. Not: the actions of
            /// Unity's Rendering Debugger (the render pipeline's DebugManager, in the
            /// Editor and a development build), and the interface's navigation,
            /// which the Input System's UI input enables for UI Toolkit whatever the
            /// game does: the project-wide actions' map UI and its nextPreviousAction.
            /// </summary>
            public static bool Games(InputAction action)
            {
                var map = action.actionMap;
                if (map == null || map.name == "") return action.name != "nextPreviousAction";
                if (map.name == "Debug Menu") return false;
                return !(map.name == "UI" && map.asset != null && map.asset == InputSystem.actions);
            }
#endif

            /// <summary>A binding's control as the audit names it; null for one no keyboard, mouse or gamepad presses.</summary>
            public static FlowMapping Mapping(string action, string path)
            {
                if (string.IsNullOrEmpty(path)) return null;
                var slash = path.IndexOf('/');
                var device = slash > 0 ? path.Substring(0, slash) : path;
                var control = slash > 0 ? path.Substring(slash + 1) : "";
                var lower = device.ToLowerInvariant();
                if (device == "*" && control.StartsWith("{")) return new FlowMapping { action = action, key = control, gamepad = false, both = true };
                if (lower.Contains("keyboard") || lower.Contains("mouse") || lower.Contains("pointer")) return new FlowMapping { action = action, key = control, gamepad = false };
                if (lower.Contains("gamepad") || lower.Contains("joystick") || lower.Contains("xinput") || lower.Contains("dualshock") || lower.Contains("dualsense") || lower.Contains("switchpro"))
                {
                    return new FlowMapping { action = action, key = control, gamepad = true };
                }
                return null;
            }

            public void Dispose() => _panels.Dispose();
        }
    }
}
