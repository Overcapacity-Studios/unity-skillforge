// Anticrunch's play check: the done-check of every code and level item.
// Copied into the game as Assets/Anticrunch/ by the work-plan skill.
//
//   unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml
//   unity test . --mode PlayMode --filter Anticrunch.Checks.PlayCheck --output Logs/anticrunch-playcheck.xml -- -anticrunchScene Assets/_Project/Scenes/Level2.unity
//
// It plays the first scene of the build's scene list (or the one named) for
// twenty seconds of game time with scripted input, a frame every sixtieth of a
// second however fast the machine is, and fails on a compile error, a scene
// that does not load, an exception or a Debug.LogError on the way: the Test
// Framework fails a test on any error it logs. It draws nothing anyone sees:
// that the game can be seen is what the capture proves.
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Anticrunch.Checks
{
    public class PlayCheck
    {
        private const float PlaySeconds = 20f;
        private const float Fps = 60f;

        [UnityTest]
        [Timeout(180000)] // Real milliseconds: a game that stops making progress fails here.
        public IEnumerator PlaysForTwentySeconds()
        {
            yield return Launch.Scene(Args.Value("-anticrunchScene"));
            // Played time is counted in frames, so a game that pauses itself
            // (Time.timeScale = 0 on a game-over screen) is still played to the end.
            var frames = 0;
            Time.captureDeltaTime = 1f / Fps;
            using (var input = new ScriptedInput())
            {
                Debug.Log($"ANTICRUNCH playcheck: {input.OwnPresses} keys of the game's own, {PlaySeconds:0} s");
                try
                {
                    for (; frames < PlaySeconds * Fps; frames++)
                    {
                        input.At(frames / Fps);
                        yield return null;
                    }
                }
                finally
                {
                    Time.captureDeltaTime = 0f;
                }
            }
            Debug.Log($"ANTICRUNCH playcheck passed: {frames / Fps:0} s played, no error");
        }
    }
}
