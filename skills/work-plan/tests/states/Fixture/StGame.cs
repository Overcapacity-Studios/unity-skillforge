// The states fixture's game: a title, a round of three seconds that is lost
// the first time, a pause screen, a settings screen with a volume slider kept
// in PlayerPrefs, a lose screen, a win screen, and a HUD, all UI Toolkit
// elements of one document. Its keys are Input System actions of its own,
// each with a keyboard key and a gamepad button. The variant named in the
// project's fixture/variant.txt changes one thing (README.md beside run.sh).
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace StFixture
{
    public class StGame : MonoBehaviour
    {
        private enum Screen { Title, Play, Pause, Settings, Fail, Win }

        private const string VolumeKey = "stfixture.volume";
        private static StGame _instance;

        private string _variant = "full";
        private Screen _screen;
        private Screen _settingsFrom;
        private float _time;
        private bool _lost;
        private VisualElement _root;
        private Label _clock;
        private Slider _volume;
        private InputAction _pause;
        private InputAction _confirm;
        private InputAction _move;

        private void Awake()
        {
            _instance = this;
            var file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "fixture", "variant.txt");
            if (File.Exists(file)) _variant = File.ReadAllText(file).Trim();
            // The project-wide actions of the template are not this game's: they are switched off.
            InputSystem.actions?.Disable();
            var gamepad = _variant != "no-gamepad";
            _pause = new InputAction("Pause");
            _pause.AddBinding("<Keyboard>/escape");
            if (gamepad) _pause.AddBinding("<Gamepad>/start");
            _confirm = new InputAction("Confirm");
            _confirm.AddBinding("<Keyboard>/enter");
            if (gamepad) _confirm.AddBinding("<Gamepad>/buttonSouth");
            _move = new InputAction("Move");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            if (gamepad) _move.AddBinding("<Gamepad>/leftStick");
            _pause.Enable();
            _confirm.Enable();
            _move.Enable();
        }

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            _clock = _root.Q<Label>("time-label");
            _volume = _root.Q<Slider>("master-volume");
            _volume.value = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            _root.Q<Button>("settings-button").clicked += () => OpenSettings(Screen.Pause);
            _root.Q<Button>("title-settings-button").clicked += () => OpenSettings(Screen.Title);
            _root.Q<Button>("back-button").clicked += LeaveSettings;
            if (_variant == "low-contrast") _root.Q<Label>("pause-hint").style.color = (Color)new Color32(0x54, 0x62, 0x73, 255);
            Show(Screen.Title);
        }

        private void OnDestroy()
        {
            _pause?.Dispose();
            _confirm?.Dispose();
            _move?.Dispose();
            Time.timeScale = 1f;
        }

        /// <summary>The play-through's way to the win screen.</summary>
        public static void Win() => _instance.Show(Screen.Win);

        private void Update()
        {
            switch (_screen)
            {
                case Screen.Title:
                    if (_confirm.WasPressedThisFrame()) Play();
                    break;
                case Screen.Play:
                    _time += Time.deltaTime;
                    _clock.text = $"Time {Mathf.Max(0f, 3f - _time):0.0}";
                    if (_variant != "no-pause" && _pause.WasPressedThisFrame()) Show(Screen.Pause);
                    else if (_time > 3f && !_lost)
                    {
                        _lost = true;
                        Show(Screen.Fail);
                    }
                    break;
                case Screen.Pause:
                    if (_pause.WasPressedThisFrame()) Show(Screen.Play);
                    break;
                case Screen.Fail:
                    if (_confirm.WasPressedThisFrame()) Play();
                    break;
            }
        }

        private void Play()
        {
            _time = 0f;
            Show(Screen.Play);
        }

        private void OpenSettings(Screen from)
        {
            _settingsFrom = from;
            Show(Screen.Settings);
        }

        private void LeaveSettings()
        {
            if (_variant != "no-save")
            {
                PlayerPrefs.SetFloat(VolumeKey, _volume.value);
                PlayerPrefs.Save();
            }
            Show(_settingsFrom);
        }

        private void Show(Screen screen)
        {
            _screen = screen;
            Time.timeScale = screen == Screen.Pause || screen == Screen.Settings && _settingsFrom == Screen.Pause ? 0f : 1f;
            Set("title-screen", screen == Screen.Title);
            Set("hud", screen == Screen.Play && _variant != "imgui");
            Set("pause-screen", screen == Screen.Pause);
            Set("settings-screen", screen == Screen.Settings);
            Set("fail-screen", screen == Screen.Fail);
            Set("win-screen", screen == Screen.Win);
        }

        /// <summary>For the imgui variant's HUD.</summary>
        public static bool Playing => _instance != null && _instance._screen == Screen.Play;

        private void Set(string name, bool shown) =>
            _root.Q<VisualElement>(name).style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
