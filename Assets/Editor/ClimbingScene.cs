using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>What every climbing scene has: materials, hold prefabs, light, climber and camera. Everything not built here is removed.</summary>
    sealed class ClimbingScene
    {
        public static readonly string TestBoardsPath = PathOf("TestBoards"), HoldLabPath = PathOf("HoldLab");

        public readonly Material Body, Wall, Ground, Finish, Line, Rope, Point, Aim, Outline;
        public readonly Dictionary<HoldKind, GameObject> Holds;
        readonly string path;
        readonly Scene scene;

        public static string PathOf(string name) => $"Assets/Scenes/{name}.unity";

        /// <summary>Opens the scene, or creates it.</summary>
        public ClimbingScene(string path)
        {
            this.path = path;
            foreach (string folder in new[] { "Materials", "Holds", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder)) AssetDatabase.CreateFolder("Assets", folder);

            const string lit = "Universal Render Pipeline/Lit", unlit = "Universal Render Pipeline/Unlit";
            Body = MaterialAsset("Capsule", lit, Color.white);
            Wall = MaterialAsset("Wall", lit, new Color(0.36f, 0.38f, 0.42f));
            Ground = MaterialAsset("Ground", lit, new Color(0.22f, 0.23f, 0.25f));
            Finish = MaterialAsset("Finish", unlit, Color.white);
            Line = MaterialAsset("Line", "Universal Render Pipeline/Particles/Unlit", Color.white);
            Rope = MaterialAsset("Rope", lit, new Color(0.85f, 0.75f, 0.45f));
            Point = MaterialAsset("Point", unlit, Color.magenta);
            Aim = MaterialAsset("Aim", "Climbing/Always Visible", Color.magenta);
            Outline = MaterialAsset("Outline", "Climbing/Always Visible", Color.white);
            Holds = HoldPrefabs.BuildAll(Body, MaterialAsset("Grip", lit, new Color(0.95f, 0.95f, 0.92f)), MaterialAsset("Hole", lit, new Color(0.05f, 0.05f, 0.06f)));

            scene = File.Exists(path)
                ? EditorSceneManager.OpenScene(path, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Begin();

            Light sun = GetOrAdd<Light>(Node("Light", null));
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            // Low sun, because a high one leaves overhanging walls in the dark.
            sun.transform.rotation = Quaternion.Euler(18f, 25f, 0f);
        }

        /// <summary>The climber with its body and the colours of holds.</summary>
        public Climber AddClimber(Object[] boards)
        {
            var climber = GetOrAdd<Climber>(Node("Climber", null));
            SetArray(climber, "boards", boards);
            var view = GetOrAdd<ClimberView>(climber.gameObject);
            Set(view, "climber", climber);
            Set(view, "material", Body);
            var rope = GetOrAdd<ClimberRope>(Node("Rope", null));
            Set(rope, "climber", climber);
            Set(rope, "material", Rope);
            var highlight = GetOrAdd<HoldHighlight>(Node("HoldHighlight", null));
            Set(highlight, "climber", climber);
            Set(highlight, "aimMaterial", Aim);
            Set(highlight, "outlineMaterial", Outline);
            return climber;
        }

        public ClimberCamera AddCamera(Climber climber)
        {
            var camera = GetOrAdd<Camera>(Node("Camera", null));
            camera.tag = "MainCamera";
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            GetOrAdd<AudioListener>(camera.gameObject);
            var follow = GetOrAdd<ClimberCamera>(camera.gameObject);
            Set(follow, "climber", climber);
            return follow;
        }

        /// <summary>Forces, sliders and the graph behind the Select button.</summary>
        public void AddOverlay(Climber climber)
        {
            var overlay = GetOrAdd<TuningOverlay>(Node("TuningOverlay", null));
            Set(overlay, "climber", climber);
            Set(overlay, "lineMaterial", Line);
            Set(overlay, "pointMaterial", Point);
        }

        public void Save()
        {
            foreach (GameObject root in scene.GetRootGameObjects()) RemoveUnused(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            // The game starts with the first scene. The laboratory is only for the editor.
            EditorBuildSettings.scenes = Walls.All.Select(wall => PathOf(wall.Name)).Append(TestBoardsPath).Where(File.Exists)
                .Select(scenePath => new EditorBuildSettingsScene(scenePath, true)).ToArray();
            Time.fixedDeltaTime = 0.01f;    // short step: the hand answers the stick without visible delay
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            AssetDatabase.SaveAssets();
        }
    }
}
