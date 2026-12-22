using System.Collections.Generic;
using System.IO;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>
    /// Builds hold types, prefabs and the test scene from BoardLayouts, so the scene and the tests share one source.
    /// Everything in the scene that does not come from here is removed.
    /// </summary>
    public static class TestBoardsBuilder
    {
        const string ScenePath = "Assets/Scenes/TestBoards.unity";
        const float GapBetweenBoards = 3.6f;

        [MenuItem("Climbing/Rebuild Test Boards")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            foreach (string folder in new[] { "Materials", "Holds", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder)) AssetDatabase.CreateFolder("Assets", folder);

            Material lit = MaterialAsset("Capsule", "Universal Render Pipeline/Lit", Color.white);
            Material wall = MaterialAsset("Wall", "Universal Render Pipeline/Lit", new Color(0.36f, 0.38f, 0.42f));
            Material dark = MaterialAsset("Ground", "Universal Render Pipeline/Lit", new Color(0.22f, 0.23f, 0.25f));
            Material grip = MaterialAsset("Grip", "Universal Render Pipeline/Lit", new Color(0.95f, 0.95f, 0.92f));
            Material line = MaterialAsset("Line", "Universal Render Pipeline/Particles/Unlit", Color.white);
            Material point = MaterialAsset("Point", "Universal Render Pipeline/Unlit", Color.magenta);
            Dictionary<HoldKind, GameObject> prefabs = HoldPrefabs.BuildAll(lit, grip);

            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Begin();

            Light sun = GetOrAdd<Light>(Node("Light", null));
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            // Low sun, because a high one leaves overhanging walls in the dark.
            sun.transform.rotation = Quaternion.Euler(18f, 25f, 0f);

            int count = BoardLayouts.All.Count;
            var boards = new Object[count];
            float edge = 0f;
            for (int i = 0; i < count; i++)
            {
                BoardLayout layout = BoardLayouts.All[i];
                boards[i] = BoardBuilder.Build(layout, edge + layout.Width / 2f, prefabs, wall, dark);
                edge += layout.Width + GapBetweenBoards;
            }
            Box("Ground", null, new Vector3(edge / 2f, -0.05f, 0f), new Vector3(edge + 14f, 0.1f, 14f), dark).isStatic = true;

            var climber = GetOrAdd<Climber>(Node("Climber", null));
            SetArray(climber, "boards", boards);
            var view = GetOrAdd<ClimberView>(climber.gameObject);
            Set(view, "climber", climber);
            Set(view, "material", lit);

            var camera = GetOrAdd<Camera>(Node("Camera", null));
            camera.tag = "MainCamera";
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            GetOrAdd<AudioListener>(camera.gameObject);
            Set(GetOrAdd<ClimberCamera>(camera.gameObject), "climber", climber);

            var overlay = GetOrAdd<TuningOverlay>(Node("TuningOverlay", null));
            Set(overlay, "climber", climber);
            Set(overlay, "lineMaterial", line);
            Set(overlay, "pointMaterial", point);

            foreach (GameObject root in scene.GetRootGameObjects()) RemoveUnused(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Time.fixedDeltaTime = 0.01f;    // short step: the hand answers the stick without visible delay
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            AssetDatabase.SaveAssets();
        }
    }
}
