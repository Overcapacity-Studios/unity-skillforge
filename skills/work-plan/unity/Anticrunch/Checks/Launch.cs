// Anticrunch's checks: what a play check and a capture share. Copied into the
// game as Assets/Anticrunch/ by the work-plan skill. Do not edit it in the
// game: copy it again from the skill when it changes.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Anticrunch.Checks
{
    /// <summary>What the Unity CLI forwarded after <c>--</c>: <c>-anticrunchScene</c>, <c>-anticrunchItem</c>, <c>-anticrunchFrames</c>.</summary>
    public static class Args
    {
        /// <summary>True when the flag was given, with or without a value after it.</summary>
        public static bool Has(string name) =>
            Environment.GetCommandLineArgs().Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));

        public static string Value(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            }
            return null;
        }
    }

    /// <summary>Loads the scene a check plays: the build's first, or one named by its path.</summary>
    public static class Launch
    {
        /// <summary>The project folder: the one that holds Assets/.</summary>
        public static string ProjectFolder => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>The scene that is played when none is named: the first of the build's scene list.</summary>
        public static string FirstScene()
        {
#if UNITY_EDITOR
            // The project's own list: in a Play Mode test run the Test Framework
            // adds a scene of its own (InitTestScene...), which is not the game.
            var first = UnityEditor.EditorBuildSettings.scenes
                .Where(s => s.enabled && !Path.GetFileName(s.path).StartsWith("InitTestScene", StringComparison.Ordinal))
                .Select(s => s.path)
                .FirstOrDefault();
#else
            var first = SceneManager.sceneCountInBuildSettings > 0 ? SceneUtility.GetScenePathByBuildIndex(0) : null;
#endif
            if (string.IsNullOrEmpty(first))
            {
                Assert.Fail("No scene is in the build's scene list (File > Build Profiles > Scene List). " +
                    "The first scene of that list is where the game starts; add it there.");
            }
            return first;
        }

        /// <summary>Loads the scene alone and waits until it is loaded. Fails when it does not load.</summary>
        public static IEnumerator Scene(string path)
        {
            var scene = string.IsNullOrEmpty(path) ? FirstScene() : path;
            AsyncOperation loading;
            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
#if UNITY_EDITOR
            // In the Editor a scene that is not in the build's list loads by its path too.
            if (!File.Exists(Path.Combine(ProjectFolder, scene))) Assert.Fail(scene + " does not exist.");
            loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene, parameters);
#else
            loading = SceneManager.LoadSceneAsync(scene, parameters);
#endif
            if (loading == null) Assert.Fail(scene + " does not load.");
            while (!loading.isDone) yield return null;
            Debug.Log("ANTICRUNCH loaded " + scene);
        }
    }
}
