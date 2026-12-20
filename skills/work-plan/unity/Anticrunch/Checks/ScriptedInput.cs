// Anticrunch's checks: the scripted input of a play check and a capture.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if ANTICRUNCH_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace Anticrunch.Checks
{
    /// <summary>
    /// Presses keys on a keyboard of its own, as a player would: Enter, then
    /// Space, to get past a title screen, then the keys of the game's own
    /// actions (the project-wide actions of the Input System) one after the
    /// other, each held with the next one every third step, and let go for a
    /// step when the same keys would be held twice in a row. The keys are
    /// in a fixed order, so two runs press the same things. A game with no
    /// keyboard binding gets the keys most games use. With only the old Input
    /// Manager there is nothing to press: the game is played with no input.
    /// For a playtest's frames the actions that take the player out of play
    /// (a pause or a menu) are left out, unless they are named.
    /// </summary>
    public sealed class ScriptedInput : IDisposable
    {
        public const float StepSeconds = 0.4f;

        /// <summary>One thing to press: a label for the log (action/part) and its key.</summary>
        private readonly List<(string label, string key)> _presses = new List<(string, string)>();
        private int _step = -1;

        /// <summary>What is held now, for the log.</summary>
        public string Held { get; private set; } = "";

        /// <summary>How many things of the game's own it presses (0: the common keys).</summary>
        public int OwnPresses { get; private set; }

#if ANTICRUNCH_INPUT_SYSTEM
        private readonly Keyboard _keyboard;
        private readonly InputSettings _settings;
        private readonly InputSettings _copy;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editorBehavior;
        private readonly InputSettings.BackgroundBehavior _backgroundBehavior;

        /// <param name="only">The action names to press, in this order; null: every action of the game.</param>
        /// <param name="playOnly">Leave out the actions that stop play (pause, menu, quit...) when <paramref name="only"/> is null.</param>
        public ScriptedInput(IList<string> only = null, bool playOnly = false)
        {
            // Input reaches the game in the Editor's play mode whatever has the
            // focus: a test has no Game view to focus. The project's own settings
            // asset is left as it is; a copy is used while the check runs. A
            // project with no settings asset (a new one) has settings the Input
            // System made for the session, which it destroys when they are
            // replaced: those are changed in place and put back.
            _settings = InputSystem.settings;
            _editorBehavior = _settings.editorInputBehaviorInPlayMode;
            _backgroundBehavior = _settings.backgroundBehavior;
            var used = _settings;
            if (_settings.hideFlags != HideFlags.HideAndDontSave)
            {
                _copy = UnityEngine.Object.Instantiate(_settings);
                used = _copy;
            }
            used.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            used.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            if (_copy != null) InputSystem.settings = _copy;
            _keyboard = InputSystem.AddDevice<Keyboard>("AnticrunchKeyboard");
            _keyboard.MakeCurrent();
            foreach (var press in OwnKeys(only, playOnly)) _presses.Add(press);
            OwnPresses = _presses.Count;
            if (_presses.Count == 0)
            {
                foreach (var key in new[] { "leftArrow", "rightArrow", "upArrow", "downArrow", "space", "z", "x" })
                {
                    _presses.Add((key, key));
                }
            }
        }

        /// <summary>The keyboard keys bound to the game's actions, each part of a composite on its own.</summary>
        private IEnumerable<(string label, string key)> OwnKeys(IList<string> only, bool playOnly)
        {
            var asset = InputSystem.actions;
            if (asset == null) yield break;
            var found = new List<(string label, string key)>();
            foreach (var action in asset.actionMaps.SelectMany(map => map.actions))
            {
                if (only != null && !only.Contains(action.name)) continue;
                if (only == null && playOnly && LeavesPlay(action.name)) continue;
                foreach (var binding in action.bindings)
                {
                    if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    if (!(InputControlPath.TryFindControl(_keyboard, binding.effectivePath) is KeyControl key)) continue;
                    var label = binding.isPartOfComposite ? action.name + "/" + binding.name : action.name;
                    if (found.All(each => each.key != key.name)) found.Add((label, key.name));
                }
            }
            var order = only?.ToList();
            foreach (var press in order == null
                ? found.OrderBy(p => p.label, StringComparer.Ordinal)
                : found.OrderBy(p => order.IndexOf(p.label.Split('/')[0])))
            {
                yield return press;
            }
        }

        /// <summary>
        /// The keyboard key a play-through presses for <paramref name="what"/>:
        /// the first keyboard key bound to the game's action of that name, or a
        /// key named as such ("escape", "&lt;Keyboard&gt;/escape"). Null when there is none.
        /// </summary>
        public string KeyOf(string what)
        {
            if (string.IsNullOrEmpty(what)) return null;
            var action = InputSystem.actions?.FindAction(what) ??
                InputSystem.ListEnabledActions().FirstOrDefault(a => a.name == what);
            if (action != null)
            {
                foreach (var binding in action.bindings)
                {
                    if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath)) continue;
                    if (InputControlPath.TryFindControl(_keyboard, binding.effectivePath) is KeyControl bound) return bound.name;
                }
                return null;
            }
            var path = what.StartsWith("<") ? what : "<Keyboard>/" + what;
            return InputControlPath.TryFindControl(_keyboard, path) is KeyControl key ? key.name : null;
        }

        /// <summary>Holds these keys now, by their names on a keyboard; none lets go of every key.</summary>
        public void HoldKeys(IEnumerable<string> keys) => Hold(keys);

        private void Hold(IEnumerable<string> keys)
        {
            var held = keys.ToList();
            var codes = held.Select(name => ((KeyControl)_keyboard[name]).keyCode).ToArray();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(codes));
            Held = string.Join(" + ", held);
        }

        public void Dispose()
        {
            if (_keyboard == null) return;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            InputSystem.Update();
            InputSystem.RemoveDevice(_keyboard);
            if (_copy == null)
            {
                _settings.editorInputBehaviorInPlayMode = _editorBehavior;
                _settings.backgroundBehavior = _backgroundBehavior;
                return;
            }
            InputSystem.settings = _settings;
            UnityEngine.Object.Destroy(_copy);
        }
#else
        public ScriptedInput(IList<string> only = null, bool playOnly = false)
        {
            Debug.Log("ANTICRUNCH: the Input System package is not in the project; the game is played with no input.");
        }

        public string KeyOf(string what) => null;

        public void HoldKeys(IEnumerable<string> keys)
        {
        }

        private void Hold(IEnumerable<string> keys)
        {
            Held = "";
        }

        public void Dispose()
        {
        }
#endif

        /// <summary>True for an action that takes the player out of play: a pause, a menu, a way back.</summary>
        public static bool LeavesPlay(string action)
        {
            var name = action.ToLowerInvariant();
            return new[] { "pause", "menu", "quit", "back", "cancel", "escape" }.Any(name.Contains);
        }

        /// <summary>Presses what is due after <paramref name="played"/> seconds of game time.</summary>
        public void At(float played)
        {
            var step = (int)(played / StepSeconds);
            if (step == _step) return;
            _step = step;
            List<string> now;
            if (step == 0) now = new List<string> { "enter" };
            else if (step == 1 || _presses.Count == 0) now = new List<string> { "space" };
            else
            {
                now = new List<string> { _presses[(step - 2) % _presses.Count].key };
                var next = _presses[(step - 1) % _presses.Count].key;
                if (step % 3 == 0 && !now.Contains(next)) now.Add(next);
            }
            // The same keys again would be one long hold: a game that acts on a
            // press would see one. They are let go for this step instead.
            Hold(string.Join(" + ", now) == Held ? new List<string>() : now);
        }
    }
}
