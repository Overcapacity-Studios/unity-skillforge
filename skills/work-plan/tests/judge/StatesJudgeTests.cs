// Tests of the states check's judge and of the placeholder audit's rules, on
// runs written here: every rule passing and failing. run.sh copies them into
// the fixture project as Assets/AnticrunchTests/ (Edit Mode); they are no
// part of what a game gets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Anticrunch.Checks;
using NUnit.Framework;
using UnityEngine;

namespace AnticrunchTests
{
    public class StatesJudgeTests
    {
        private static readonly Color32 Panel = new Color32(40, 51, 64, 255);
        private static readonly int[] Ink = { 242, 232, 213 };
        private string _project;

        [SetUp]
        public void MakeProject()
        {
            _project = Path.Combine(Path.GetTempPath(), "anticrunch-judge-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(Path.Combine(_project, "Assets"));
        }

        [TearDown]
        public void RemoveProject()
        {
            if (Directory.Exists(_project)) Directory.Delete(_project, true);
        }

        // ---- a run, as the check writes one ----

        private static FlowText Text(string name, float px = 28f, float[] box = null, int[] color = null) => new FlowText
        {
            name = name, text = name + " text", color = color ?? Ink, size = px, px = px, box = box ?? new float[] { 100, 100, 400, 40 }
        };

        private static Flow Good(int width, int height, float volumeIn, float volumeOut)
        {
            var scale = height / 1080f;
            var flow = new Flow { verdict = "ok", size = new[] { width, height } };
            foreach (var (state, paused, key) in new[]
            {
                ("title", false, ""), ("play", false, "enter"), ("pause", true, "escape"), ("settings", true, ""),
                ("pause", true, ""), ("play", false, "escape"), ("fail", false, ""), ("play", false, "enter"), ("win", false, "")
            })
            {
                flow.flow.Add(new FlowEntry { state = state, paused = paused, hud = state == "play", key = key });
            }
            foreach (var state in new[] { "title", "play", "pause", "settings", "fail", "win" })
            {
                flow.screens.Add(new FlowScreen
                {
                    state = state, scale = scale,
                    texts = new List<FlowText> { Text(state, 28f * scale, new[] { 100 * scale, 100 * scale, 400 * scale, 40 * scale }) }
                });
            }
            flow.settings.Add(new FlowVisit
            {
                entry = new FlowValues { values = new List<FlowValue> { new FlowValue { name = "master-volume", kind = "slider", value = volumeIn } } },
                exit = new FlowValues { values = new List<FlowValue> { new FlowValue { name = "master-volume", kind = "slider", value = volumeOut } } }
            });
            foreach (var moment in new[] { "play", "pause" })
            {
                flow.input.Add(new FlowMoment
                {
                    moment = moment, inputSystem = true,
                    mappings = new List<FlowMapping>
                    {
                        new FlowMapping { action = "Pause", key = "escape" }, new FlowMapping { action = "Pause", key = "start", gamepad = true },
                        new FlowMapping { action = "Confirm", key = "enter" }, new FlowMapping { action = "Confirm", key = "buttonSouth", gamepad = true }
                    }
                });
            }
            return flow;
        }

        /// <summary>The two runs of a good game; change them before Write.</summary>
        private (Flow big, Flow small) Runs() => (Good(1920, 1080, 0.8f, 0.55f), Good(1280, 720, 0.55f, 0.8f));

        /// <summary>Writes both runs with a picture of every screen: each text a block of its colour on the panel.</summary>
        private void Write(Flow big, Flow small, params string[] noPicture)
        {
            foreach (var (flow, label) in new[] { (big, "1080"), (small, "720") })
            {
                var folder = Path.Combine(_project, ".anticrunch", "work", "final", "states", label);
                Directory.CreateDirectory(Path.Combine(folder, "screens"));
                File.WriteAllText(Path.Combine(folder, "flow.json"), JsonUtility.ToJson(flow));
                foreach (var screen in flow.screens.Where(s => !noPicture.Contains(s.state)))
                {
                    Picture(Path.Combine(folder, "screens", screen.state + ".png"), flow.size[0], flow.size[1], screen.texts);
                }
            }
        }

        private static void Picture(string path, int width, int height, List<FlowText> texts)
        {
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = Enumerable.Repeat(Panel, width * height).ToArray();
            foreach (var text in texts)
            {
                var c = new Color32((byte)text.color[0], (byte)text.color[1], (byte)text.color[2], 255);
                for (var y = (int)text.box[1]; y < text.box[1] + text.box[3] / 2 && y < height; y++)
                {
                    for (var x = (int)text.box[0]; x < text.box[0] + text.box[2] / 2 && x < width; x++)
                    {
                        if (x >= 0 && y >= 0) pixels[(height - 1 - y) * width + x] = c;
                    }
                }
            }
            picture.SetPixels32(pixels);
            File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
        }

        private List<string> Ids() => StatesJudge.Findings(_project).Select(f => f.id).OrderBy(i => i, StringComparer.Ordinal).ToList();

        private static void Drop(Flow flow, string state) => flow.flow.RemoveAll(e => e.state == state);

        // ---- the order of the states ----

        [Test]
        public void AGoodGameHasNoFinding()
        {
            var (big, small) = Runs();
            Write(big, small);
            Assert.That(Ids(), Is.Empty);
        }

        [Test]
        public void AGameWithNoPauseScreenIsFound()
        {
            var (big, small) = Runs();
            foreach (var flow in new[] { big, small })
            {
                flow.flow = flow.flow.Where(e => e.state != "pause" && e.state != "settings").ToList();
                flow.flow.Insert(1, new FlowEntry { state = "settings" });
                flow.flow.Insert(2, new FlowEntry { state = "title" });
                flow.screens.RemoveAll(s => s.state == "pause");
            }
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-pause" }));
        }

        [Test]
        public void APauseScreenWithTheGameRunningIsFound()
        {
            var (big, small) = Runs();
            big.flow[2].paused = false;
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-pause-paused" }));
        }

        [Test]
        public void ATitleThatIsNotFirstIsFound()
        {
            var (big, small) = Runs();
            foreach (var flow in new[] { big, small }) flow.flow.Insert(0, new FlowEntry { state = "play", hud = true });
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-title-first" }));
        }

        [Test]
        public void SettingsOpenedFromPlayOrLeftElsewhereAreFound()
        {
            var (big, small) = Runs();
            big.flow[2] = new FlowEntry { state = "play", hud = true };
            Write(big, small);
            Assert.That(Ids(), Has.Member("state-settings-from"));
            (big, small) = Runs();
            big.flow[4] = new FlowEntry { state = "title" };
            Write(big, small);
            Assert.That(Ids(), Has.Member("state-settings-back"));
        }

        [Test]
        public void NoLoseNoRetryAndNoWinAreFound()
        {
            var (big, small) = Runs();
            foreach (var flow in new[] { big, small })
            {
                Drop(flow, "win");
                flow.screens.RemoveAll(s => s.state == "win");
            }
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-win" }));
            (big, small) = Runs();
            foreach (var flow in new[] { big, small }) flow.flow.RemoveRange(7, 2);
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-retry", "state-win" }));
        }

        [Test]
        public void TheContractsStatesAreTheOnesAskedFor()
        {
            var (big, small) = Runs();
            foreach (var flow in new[] { big, small }) Drop(flow, "win");
            Write(big, small);
            Directory.CreateDirectory(Path.Combine(_project, "design"));
            File.WriteAllText(Path.Combine(_project, "design", "CONTRACT.json"), "{\"states\": [\"title\", \"play\", \"pause\", \"settings\", \"fail\", \"retry\"]}");
            Assert.That(Ids(), Is.Empty);
            // The newest revision Anticrunch kept comes before the working copy.
            Directory.CreateDirectory(Path.Combine(_project, ".anticrunch", "contract"));
            File.WriteAllText(Path.Combine(_project, ".anticrunch", "contract", "rev-2.json"), "{\"states\": [\"title\", \"play\", \"win\"]}");
            File.WriteAllText(Path.Combine(_project, ".anticrunch", "contract", "rev-10.json"), "{\"states\": [\"title\", \"play\", \"fail\", \"win\"]}");
            Assert.That(StatesJudge.ContractFile(_project), Is.EqualTo(".anticrunch/contract/rev-10.json"));
            Assert.That(Ids(), Is.EqualTo(new[] { "state-win" }));
            File.WriteAllText(Path.Combine(_project, ".anticrunch", "contract", "rev-10.json"), "{\"states\": [\"title\", \"menu\"]}");
            Assert.Throws<StatesJudge.Unjudged>(() => StatesJudge.Findings(_project));
        }

        [Test]
        public void PlayWithNoHudIsFound()
        {
            var (big, small) = Runs();
            foreach (var entry in big.flow.Where(e => e.state == "play")) entry.hud = false;
            big.screens.First(s => s.state == "play").read = false;
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "hud-ui-toolkit" }));
        }

        [Test]
        public void AStateShownAtOneSizeOnlyIsFound()
        {
            var (big, small) = Runs();
            Drop(small, "fail");
            small.flow.Insert(6, new FlowEntry { state = "title" });
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "state-fail-sizes" }));
        }

        // ---- the keys ----

        [Test]
        public void AnActionWithNoGamepadButtonIsFound()
        {
            var (big, small) = Runs();
            foreach (var moment in big.input) moment.mappings.RemoveAll(m => m.action == "Pause" && m.gamepad);
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-Pause-gamepad" }));
            // A usage both a keyboard and a gamepad answer counts for the gamepad.
            foreach (var moment in big.input) moment.mappings.Add(new FlowMapping { action = "Pause", key = "{Cancel}", both = true });
            Write(big, small);
            Assert.That(Ids(), Is.Empty);
        }

        [Test]
        public void AnActionWithNoKeyboardKeyIsFound()
        {
            var (big, small) = Runs();
            foreach (var moment in big.input) moment.mappings.RemoveAll(m => m.action == "Confirm" && !m.gamepad);
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-Confirm-keyboard" }));
        }

        [Test]
        public void AKeyOnTwoActionsAtOnceIsFound()
        {
            var (big, small) = Runs();
            big.input[0].mappings.Add(new FlowMapping { action = "Jump", key = "enter" });
            big.input[0].mappings.Add(new FlowMapping { action = "Jump", key = "buttonNorth", gamepad = true });
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-play-enter-shared" }));
        }

        [Test]
        public void APauseScreenOpenedByAKeyNoActionMapsIsFound()
        {
            var (big, small) = Runs();
            big.flow[2].key = "p";
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-pause-key" }));
            big.flow[2].key = "";
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-pause-key" }));
            // A gamepad button an action maps opens it as well as a key does, as in Unreal's judge.
            big.flow[2].key = "start";
            Write(big, small);
            Assert.That(Ids(), Is.Empty);
        }

        [Test]
        public void APlayThroughWithANameNoStepHasOrAStepThatDoesNothingIsRefused()
        {
            var good = "{ \"steps\": [ { \"press\": \"Confirm\" }, { \"waitFor\": \"play\", \"within\": 2 }, { \"wait\": 0.5 } ] }";
            Assert.That(StatesRun.PlaythroughProblem(good, JsonUtility.FromJson<Playthrough>(good)), Is.Null);
            var typo = "{ \"steps\": [ { \"presss\": \"Confirm\" } ] }";
            Assert.That(StatesRun.PlaythroughProblem(typo, JsonUtility.FromJson<Playthrough>(typo)), Does.Contain("\"presss\""));
            var idle = "{ \"steps\": [ { \"press\": \"Confirm\" }, { \"wait\": 0 } ] }";
            Assert.That(StatesRun.PlaythroughProblem(idle, JsonUtility.FromJson<Playthrough>(idle)), Does.Contain("step 2"));
            var both = "{ \"steps\": [ { \"press\": \"x\", \"wait\": 1 } ] }";
            Assert.That(StatesRun.PlaythroughProblem(both, JsonUtility.FromJson<Playthrough>(both)), Does.Contain("more than one thing"));
            var within = "{ \"steps\": [ { \"wait\": 1, \"within\": 2 } ] }";
            Assert.That(StatesRun.PlaythroughProblem(within, JsonUtility.FromJson<Playthrough>(within)), Does.Contain("within with no waitFor"));
        }

        [Test]
        public void KeysNeverReadOrNoActionsAreFound()
        {
            var (big, small) = Runs();
            big.input.Clear();
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-unread" }));
            (big, small) = Runs();
            big.input[0].inputSystem = false;
            big.input[0].mappings.Clear();
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "input-system" }));
        }

        [Test]
        public void KeysReadDirectlyAreFoundAndNotInAComment()
        {
            var (big, small) = Runs();
            Write(big, small);
            File.WriteAllText(Path.Combine(_project, "Assets", "Fine.cs"), "// Input.GetKeyDown(KeyCode.Space) is the old way\nvar s = \"Keyboard.current\";\n");
            Directory.CreateDirectory(Path.Combine(_project, "Assets", "Anticrunch"));
            File.WriteAllText(Path.Combine(_project, "Assets", "Anticrunch", "Ours.cs"), "Keyboard.current.MakeCurrent();");
            Assert.That(Ids(), Is.Empty);
            File.WriteAllText(Path.Combine(_project, "Assets", "Player.cs"), "if (Input.GetKeyDown(KeyCode.Space) || Keyboard.current.spaceKey.wasPressedThisFrame) Jump();");
            Assert.That(Ids(), Is.EqualTo(new[] { "input-raw-Assets/Player.cs" }));
            Assert.That(StatesJudge.Findings(_project).Single().what, Does.Contain("Input.GetKeyDown").And.Contain("Keyboard.current"));
        }

        [Test]
        public void AnInterfaceDrawnWithImguiIsFound()
        {
            var (big, small) = Runs();
            Write(big, small);
            File.WriteAllText(Path.Combine(_project, "Assets", "Note.cs"), "/* void OnGUI() was here */ class A { }");
            Assert.That(Ids(), Is.Empty);
            File.WriteAllText(Path.Combine(_project, "Assets", "Hud.cs"), "class Hud : MonoBehaviour { void OnGUI() { GUI.Label(r, \"Time\"); } }");
            var found = StatesJudge.Findings(_project).Single();
            Assert.That(found.id, Is.EqualTo("ui-imgui-Assets/Hud.cs"));
            Assert.That(found.subject, Is.EqualTo("HUD"));
        }

        // ---- the settings ----

        [Test]
        public void SettingsNotKeptAreFound()
        {
            var (big, small) = Runs();
            small.settings[0].entry.values[0].value = 0.8f;
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "settings-kept" }));
        }

        [Test]
        public void SettingsUnchangedUnseenOrWithNoVolumeAreFound()
        {
            var (big, small) = Runs();
            big.settings[0].exit.values[0].value = 0.8f;
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "settings-changed" }));
            (big, small) = Runs();
            small.settings.Clear();
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "settings-unseen-again" }));
            (big, small) = Runs();
            foreach (var flow in new[] { big, small })
            {
                foreach (var visit in flow.settings)
                {
                    visit.entry.values[0].name = "speed";
                    visit.exit.values[0].name = "speed";
                }
            }
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "settings-volume" }));
        }

        // ---- the texts and the pictures ----

        [Test]
        public void ATextTooSmallOffTheScreenOrOverAnotherIsFound()
        {
            var (big, small) = Runs();
            var title = big.screens.First(s => s.state == "title");
            title.texts.Add(Text("tiny", 14f, new float[] { 100, 300, 300, 30 }));
            title.texts.Add(Text("off", 28f, new float[] { 1800, 400, 300, 40 }));
            title.texts.Add(Text("over", 28f, new float[] { 110, 105, 400, 40 }));
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "title-1080-off-clipped", "title-1080-tiny-small", "title-1080-title-over-overlap" }));
            // 12 pixels is enough at 1280 x 720.
            small.screens.First(s => s.state == "title").texts[0].px = 12f;
            title.texts.RemoveRange(1, 3);
            Write(big, small);
            Assert.That(Ids(), Is.Empty);
        }

        [Test]
        public void ATextOfLowContrastIsFoundByThePicture()
        {
            var (big, small) = Runs();
            big.screens.First(s => s.state == "pause").texts[0].color = new[] { 0x54, 0x62, 0x73 };
            Write(big, small);
            var found = StatesJudge.Findings(_project).Single();
            Assert.That(found.id, Is.EqualTo("pause-1080-pause-contrast"));
            Assert.That(found.what, Does.Contain("#546273 on #283340"));
        }

        [Test]
        public void ATextNotInThePictureIsFound()
        {
            var (big, small) = Runs();
            Write(big, small);
            // The game says the text is red; the picture has no red.
            var flow = JsonUtility.FromJson<Flow>(File.ReadAllText(Path.Combine(_project, ".anticrunch/work/final/states/1080/flow.json")));
            flow.screens.First(s => s.state == "win").texts[0].color = new[] { 255, 0, 0 };
            File.WriteAllText(Path.Combine(_project, ".anticrunch/work/final/states/1080/flow.json"), JsonUtility.ToJson(flow));
            Assert.That(Ids(), Is.EqualTo(new[] { "win-1080-win-unseen" }));
        }

        [Test]
        public void AStateNotHeldOrWithNoPictureIsFound()
        {
            var (big, small) = Runs();
            big.screens.First(s => s.state == "pause").held = false;
            Write(big, small, "fail");
            Assert.That(Ids(), Is.EqualTo(new[] { "fail-1080-picture", "fail-720-picture", "pause-1080-picture" }));
            (big, small) = Runs();
            big.screens.RemoveAll(s => s.state == "win");
            Write(big, small);
            Assert.That(Ids(), Is.EqualTo(new[] { "win-1080-picture" }));
        }

        // ---- what cannot be judged, and the report ----

        [Test]
        public void RunsThatCannotBeJudgedSaySo()
        {
            var (big, small) = Runs();
            Write(big, small);
            Assert.DoesNotThrow(() => StatesJudge.Findings(_project));
            big.verdict = "the game logged an error: NullReferenceException";
            Write(big, small);
            Assert.That(Assert.Throws<StatesJudge.Unjudged>(() => StatesJudge.Findings(_project)).Message, Does.Contain("NullReferenceException"));
            (big, small) = Runs();
            small.size = new[] { 1920, 1080 };
            Write(big, small);
            Assert.Throws<StatesJudge.Unjudged>(() => StatesJudge.Findings(_project));
            File.Delete(Path.Combine(_project, ".anticrunch/work/final/states/720/flow.json"));
            Assert.Throws<StatesJudge.Unjudged>(() => StatesJudge.Findings(_project));
        }

        [Test]
        public void TheReportHasFindingsOrAnErrorNeverBoth()
        {
            var (big, small) = Runs();
            Drop(big, "win");
            Drop(small, "win");
            Write(big, small);
            var report = StatesJudge.Judge(_project);
            Assert.That(report.error, Is.Null);
            var text = File.ReadAllText(Path.Combine(_project, StatesJudge.ReportFile));
            Assert.That(text, Does.Contain("\"state-win\"").And.Not.Contain("\"error\""));
            big.verdict = "";
            Write(big, small);
            report = StatesJudge.Judge(_project);
            Assert.That(report.error, Does.Contain("could not be judged"));
            text = File.ReadAllText(Path.Combine(_project, StatesJudge.ReportFile));
            Assert.That(text, Does.Contain("\"error\"").And.Contain("\"findings\": []"));
        }

        [Test]
        public void AMeasureIsWrittenForTheReviewer()
        {
            var (big, _) = Runs();
            var folder = Path.Combine(_project, "ui-1080");
            Directory.CreateDirectory(Path.Combine(folder, "screens"));
            File.WriteAllText(Path.Combine(folder, "flow.json"), JsonUtility.ToJson(big));
            foreach (var screen in big.screens) Picture(Path.Combine(folder, "screens", screen.state + ".png"), 1920, 1080, screen.texts);
            StatesJudge.Measure(folder);
            var measured = JsonUtility.FromJson<Measured>(File.ReadAllText(Path.Combine(folder, "measure.json")));
            Assert.That(measured.screens.Count, Is.EqualTo(6));
            Assert.That(measured.problems, Is.Empty);
            Assert.That(measured.screens[0].texts[0].contrast, Is.GreaterThan(4.5f));
        }

        [Test]
        public void BindingsAreReadAsTheAuditNamesThem()
        {
            Assert.That(StatesRunMapping("<Keyboard>/escape"), Is.EqualTo("escape keyboard"));
            Assert.That(StatesRunMapping("<Gamepad>/buttonSouth"), Is.EqualTo("buttonSouth gamepad"));
            Assert.That(StatesRunMapping("<XInputController>/start"), Is.EqualTo("start gamepad"));
            Assert.That(StatesRunMapping("<Mouse>/leftButton"), Is.EqualTo("leftButton keyboard"));
            Assert.That(StatesRunMapping("*/{Submit}"), Is.EqualTo("{Submit} both"));
            Assert.That(StatesRunMapping("<Touchscreen>/primaryTouch/tap"), Is.EqualTo("none"));
        }

        private static string StatesRunMapping(string path)
        {
            var type = typeof(StatesRun).GetNestedType("Watch", System.Reflection.BindingFlags.NonPublic);
            var mapping = (FlowMapping)type.GetMethod("Mapping").Invoke(null, new object[] { "A", path });
            return mapping == null ? "none" : $"{mapping.key} {(mapping.both ? "both" : mapping.gamepad ? "gamepad" : "keyboard")}";
        }

        // ---- the placeholder audit's rules ----

        [Test]
        public void APlaceholderIsKnownByItsFolderOrItsName()
        {
            Assert.That(Placeholders.IsPlaceholderAsset("Assets/_Project/Prototype/Crate.prefab"), Is.True);
            Assert.That(Placeholders.IsPlaceholderAsset("Assets/_Project/Art/PH_Crate.png"), Is.True);
            Assert.That(Placeholders.IsPlaceholderAsset("Assets/_Project/Art/Crate.png"), Is.False);
            Assert.That(Placeholders.IsPlaceholderAsset("Packages/com.unity.x/PH_Thing.png"), Is.False);
            Assert.That(Placeholders.Spoken("PH_PlayerShip_2"), Is.EqualTo("player ship"));
            Assert.That(Placeholders.Spoken("player-ship"), Is.EqualTo("player ship"));
        }

        [Test]
        public void UnitysOwnSpritesAreStandIns()
        {
            Assert.That(Placeholders.UnitySprite("Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png"), Is.True);
            Assert.That(Placeholders.UnitySprite("Resources/unity_builtin_extra"), Is.True);
            Assert.That(Placeholders.UnitySprite("Assets/_Project/Art/Square.png"), Is.False);
            Assert.That(Placeholders.UnitySprite("Packages/com.mystudio.art/Square.png"), Is.False);
            // An object drawn with the Square of GameObject > 2D Object > Sprites is found; one with a picture of the game's is not.
            var square = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png");
            Assert.That(square, Is.Not.Null);
            var enemy = new GameObject("Enemy");
            var own = new GameObject("Player");
            var picture = new Texture2D(4, 4);
            try
            {
                enemy.AddComponent<SpriteRenderer>().sprite = square;
                own.AddComponent<SpriteRenderer>().sprite = Sprite.Create(picture, new Rect(0, 0, 4, 4), Vector2.zero);
                Assert.That(Placeholders.EngineStandIn(enemy), Does.Contain("Unity's own sprite Square"));
                Assert.That(Placeholders.EngineStandIn(own), Is.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(enemy);
                UnityEngine.Object.DestroyImmediate(own);
                UnityEngine.Object.DestroyImmediate(picture);
            }
        }

        [Test]
        public void TheAllowListIsReadLineByLineAndRefusesAnythingElse()
        {
            Directory.CreateDirectory(Path.Combine(_project, "design"));
            File.WriteAllText(Path.Combine(_project, Placeholders.AllowFile), "# a comment\nMain:Sky — the approved look is a flat sky\nPH_Rock -- kept for the prototype\n");
            var allowed = Placeholders.ReadAllowed(_project);
            Assert.That(allowed.Keys, Is.EquivalentTo(new[] { "Main:Sky", "PH_Rock" }));
            Assert.That(allowed["Main:Sky"], Does.Contain("the approved look is a flat sky").And.Contain("line 2"));
            File.WriteAllText(Path.Combine(_project, Placeholders.AllowFile), "Main:Sky because\n");
            Assert.Throws<InvalidOperationException>(() => Placeholders.ReadAllowed(_project));
        }

        [Test]
        public void TheAssetsAreSeenAsTheGameHasThem()
        {
            Directory.CreateDirectory(Path.Combine(_project, ".anticrunch"));
            Directory.CreateDirectory(Path.Combine(_project, "art-source"));
            Directory.CreateDirectory(Path.Combine(_project, "Assets", "_Project", "Art"));
            File.WriteAllText(Path.Combine(_project, "art-source", "player.png"), "x");
            File.WriteAllText(Path.Combine(_project, "art-source", "boat.png"), "x");
            File.WriteAllText(Path.Combine(_project, "Assets", "_Project", "Art", "Player.png"), "x");
            // A placeholder of the boat, as a PH_ file and in the prototype folder: neither is the boat.
            Directory.CreateDirectory(Path.Combine(_project, "Assets", "_Project", "Prototype"));
            File.WriteAllText(Path.Combine(_project, "Assets", "_Project", "Art", "PH_Boat.png"), "x");
            File.WriteAllText(Path.Combine(_project, "Assets", "_Project", "Prototype", "Boat.png"), "x");
            // The list's own path a placeholder's: a stand-in kept where placeholders are is not the tree.
            File.WriteAllText(Path.Combine(_project, "Assets", "_Project", "Prototype", "Tree.png"), "x");
            File.WriteAllText(Path.Combine(_project, "Assets", "_Project", "Art", "PH_Rock.png"), "x");
            File.WriteAllText(Path.Combine(_project, ".anticrunch", "assets.json"),
                "{\"version\":1,\"assets\":[" +
                "{\"id\":\"player\",\"path\":\"art-source/player.png\",\"kind\":\"image\",\"source\":\"generated\"}," +
                "{\"id\":\"boat\",\"path\":\"art-source/boat.png\",\"kind\":\"image\",\"source\":\"generated\"}," +
                "{\"id\":\"tree\",\"path\":\"Assets/_Project/Prototype/Tree.png\",\"kind\":\"image\",\"source\":\"generated\"}," +
                "{\"id\":\"rock\",\"path\":\"Assets/_Project/Art/PH_Rock.png\",\"kind\":\"image\",\"source\":\"generated\"}," +
                "{\"id\":\"theme\",\"path\":\"audio/theme.mp3\",\"kind\":\"music\",\"source\":\"generated\"}," +
                "{\"id\":\"later\",\"path\":\"audio/later.mp3\",\"kind\":\"music\",\"source\":\"planned\"}," +
                "{\"id\":\"concept-a\",\"path\":\"design/concepts/a.png\",\"kind\":\"concept\",\"source\":\"generated\"}]}");
            var findings = new List<Placeholders.Finding> { new Placeholders.Finding { id = "PH_Player", subject = "player" } };
            var seen = Placeholders.SeeAssets(_project, findings).ToDictionary(s => s.id);
            Assert.That(seen.Keys, Is.EquivalentTo(new[] { "player", "boat", "theme", "tree", "rock" }));
            Assert.That(seen["tree"].importStatus, Is.EqualTo("not-imported"));
            Assert.That(seen["rock"].importStatus, Is.EqualTo("not-imported"));
            Assert.That((seen["player"].importStatus, seen["player"].placeholder), Is.EqualTo(("imported", true)));
            Assert.That(seen["boat"].importStatus, Is.EqualTo("not-imported"));
            Assert.That(seen["theme"].importStatus, Is.EqualTo("missing"));
            seen = Placeholders.SeeAssets(_project, new List<Placeholders.Finding>()).ToDictionary(s => s.id);
            Assert.That((seen["player"].importStatus, seen["player"].placeholder, seen["player"].placeholderSaid), Is.EqualTo(("imported", false, true)));
        }
    }
}
