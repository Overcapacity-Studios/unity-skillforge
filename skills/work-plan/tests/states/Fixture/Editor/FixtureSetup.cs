// Builds the states fixture's one scene, run by run.sh:
//
//   unity run . --no-tail --log-file Logs/fixture-import.log -- -executeMethod StFixture.FixtureSetup.Import
//   unity run . --no-tail --log-file Logs/fixture.log -- -executeMethod StFixture.FixtureSetup.Build -fixtureArt finished
//
// Import, in an Editor of its own before the first build, makes StGame.cs a
// script asset that the next Editor compiles as it starts. Imported inside the
// building Editor, the script asks for a compile that only an Editor after it
// does, and StGame is no class of the file until then (seen on fresh copies of
// the project); not imported at all, the scene could hold the script as an
// object of its own instead of naming the file.
//
// A camera over a ground of a few sprites wider than it sees, the player, and
// the UI document with StGame. -fixtureArt placeholder makes the player the
// placeholder PH_Player, its picture under Assets/_Project/Prototype/, and
// adds one of Unity's own cubes with a flat colour and an enemy drawn with
// Unity's own Square sprite: what the placeholder audit must find. finished (the default) has neither.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace StFixture
{
    public static class FixtureSetup
    {
        private const string Scene = "Assets/Fixture/Main.unity";
        private const string ScriptPath = "Assets/Fixture/StGame.cs";

        /// <summary>Imports the project, and StGame.cs again, and nothing else: run before Build, in an Editor of its own.</summary>
        public static void Import()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(ScriptPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("FIXTURE imported " + ScriptPath + " (" + AssetDatabase.AssetPathToGUID(ScriptPath) + ")");
        }

        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-fixtureArt");
            var art = at >= 0 && at + 1 < args.Length ? args[at + 1] : "finished";
            var placeholder = art == "placeholder";

            var ground = Sprite("Assets/_Project/Art/Ground.png", 64, 16, (x, y) =>
                (x / 8 + y / 4) % 2 == 0 ? new Color32(70, 120, 60, 255) : new Color32(90, 150, 70, 255));
            var player = placeholder
                ? Sprite("Assets/_Project/Prototype/PH_Player.png", 32, 32, (x, y) => new Color32(255, 0, 255, 255))
                : Sprite("Assets/_Project/Art/Player.png", 32, 32, (x, y) =>
                    (x - 16) * (x - 16) + (y - 16) * (y - 16) < 140 ? new Color32(240, 150, 40, 255) : new Color32(120, 60, 20, 255));
            var sky = Sprite("Assets/_Project/Art/Hill.png", 64, 32, (x, y) =>
                y < 32 - Mathf.Abs(x - 32) / 2 ? new Color32(60, 80, 120, 255) : new Color32(0, 0, 0, 0));

            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/Fixture/UI/Theme.tss");
            AssetDatabase.DeleteAsset("Assets/Fixture/UI/Panel.asset");
            AssetDatabase.CreateAsset(panel, "Assets/Fixture/UI/Panel.asset");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(32, 48, 74, 255);
            camera.transform.position = new Vector3(0f, 0f, -10f);
            for (var i = -6; i <= 6; i++)
            {
                Place($"Ground{i + 6}", ground, new Vector3(i * 2f, -3.5f, 0f), 1f, 0);
                if (i % 3 == 0) Place($"Hill{i + 6}", sky, new Vector3(i * 2.2f, -2f + (i % 2) * 0.5f, 1f), 2f, -1);
            }
            Place(placeholder ? "PH_Player" : "Player", player, new Vector3(-1f, -2.5f, 0f), 1f, 1);
            if (placeholder)
            {
                var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                crate.name = "Crate";
                crate.transform.position = new Vector3(3f, -2.5f, 0f);
                UnityEngine.Object.DestroyImmediate(crate.GetComponent<Collider>());
                // GameObject > 2D Object > Sprites > Square: a sprite of Unity's 2D package, tinted.
                var square = AssetDatabase.LoadAssetAtPath<Sprite>("Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png");
                if (square == null) throw new InvalidOperationException("Unity's Square sprite is not in com.unity.2d.sprite");
                Place("Enemy", square, new Vector3(5f, -2.5f, 0f), 1f, 1);
                GameObject.Find("Enemy").GetComponent<SpriteRenderer>().color = new Color(0.9f, 0.2f, 0.2f);
            }
            var ui = new GameObject("UI");
            var document = ui.AddComponent<UIDocument>();
            // The setter does not keep the settings on an object made in a batch Editor: they are written as a property.
            var serialized = new SerializedObject(document);
            serialized.FindProperty("m_PanelSettings").objectReferenceValue = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Fixture/UI/Panel.asset");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Fixture/UI/Screens.uxml");
            // The component names StGame.cs by its id, pointed at its script asset by hand (Import has made
            // it one); a script that is no class of its file yet stops the build, and run.sh imports and
            // builds once more.
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(ScriptPath);
            if (script == null || script.GetClass() != typeof(StGame)) throw new InvalidOperationException(ScriptPath + " is not the asset of the class StGame");
            var game = ui.AddComponent<StGame>();
            var named = new SerializedObject(game);
            named.FindProperty("m_Script").objectReferenceValue = script;
            named.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, Scene);
            var id = AssetDatabase.AssetPathToGUID(ScriptPath);
            if (!File.ReadAllText(Scene).Contains("guid: " + id)) throw new InvalidOperationException($"{Scene} does not name {ScriptPath} by its id {id}");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"FIXTURE built {Scene} ({art})");
        }

        private static void Place(string name, Sprite sprite, Vector3 at, float scale, int order)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * scale;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
        }

        private static Sprite Sprite(string path, int width, int height, Func<int, int, Color32> colour)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(Enumerable.Range(0, width * height).Select(i => colour(i % width, i / width)).ToArray());
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
