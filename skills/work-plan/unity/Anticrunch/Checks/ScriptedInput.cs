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
    /// other, each held with the one before it every third step. The keys are
    /// in a fixed order, so two runs press the same things. A game with no
    /// keyboard binding gets the keys most games use. With only the old Input
    /// Manager there is nothing to press: the game is played with no input.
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

        /// <param name="only">The action names to press, in this order; null: every action of the game.</param>
        public ScriptedInput(IList<string> only = null)
        {
            // Input reaches the game in the Editor's play mode whatever has the
            // focus: a test has no Game view to focus. The project's own settings
            // asset is left as it is; a copy is used while the check runs.
            _settings = InputSystem.settings;
            var copy = UnityEngine.Object.Instantiate(_settings);
            copy.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            copy.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings = copy;
            _keyboard = InputSystem.AddDevice<Keyboard>("AnticrunchKeyboard");
            _keyboard.MakeCurrent();
            foreach (var press in OwnKeys(only)) _presses.Add(press);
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
        private IEnumerable<(string label, string key)> OwnKeys(IList<string> only)
        {
            var asset = InputSystem.actions;
            if (asset == null) yield break;
            var found = new List<(string label, string key)>();
            foreach (var action in asset.actionMaps.SelectMany(map => map.actions))
            {
                if (only != null && !only.Contains(action.name)) continue;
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
            InputSystem.settings = _settings;
        }
#else
        public ScriptedInput(IList<string> only = null)
        {
            Debug.Log("ANTICRUNCH: the Input System package is not in the project; the game is played with no input.");
        }

        private void Hold(IEnumerable<string> keys)
        {
            Held = "";
        }

        public void Dispose()
        {
        }
#endif

        /// <summary>Presses what is due after <paramref name="played"/> seconds of game time.</summary>
        public void At(float played)
        {
            var step = (int)(played / StepSeconds);
            if (step == _step) return;
            _step = step;
            if (step == 0) Hold(new[] { "enter" });
            else if (step == 1 || _presses.Count == 0) Hold(new[] { "space" });
            else
            {
                var now = new List<string> { _presses[(step - 2) % _presses.Count].key };
                var before = _presses[(step - 1) % _presses.Count].key;
                if (step % 3 == 0 && !now.Contains(before)) now.Add(before);
                Hold(now);
            }
        }
    }
}
