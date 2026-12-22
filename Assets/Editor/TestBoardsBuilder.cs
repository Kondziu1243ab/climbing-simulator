using System.Collections.Generic;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClimbingSim.Editor
{
    /// <summary>
    /// Builds hold types, prefabs and the test scene from BoardLayouts, so the scene and the tests share one source.
    /// Existing assets are updated in place. The scene is overwritten.
    /// </summary>
    public static class TestBoardsBuilder
    {
        const string ScenePath = "Assets/Scenes/TestBoards.unity";

        [MenuItem("Climbing/Rebuild Test Boards")]
        public static void Build()
        {
            foreach (string folder in new[] { "Materials", "Holds", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder)) AssetDatabase.CreateFolder("Assets", folder);

            Material lit = Material("Capsule", "Universal Render Pipeline/Lit", Color.white);
            Material wallMaterial = Material("Wall", "Universal Render Pipeline/Lit", new Color(0.36f, 0.38f, 0.42f));
            Material groundMaterial = Material("Ground", "Universal Render Pipeline/Lit", new Color(0.22f, 0.23f, 0.25f));
            Material line = Material("Line", "Universal Render Pipeline/Particles/Unlit", Color.white);
            Material point = Material("Point", "Universal Render Pipeline/Unlit", Color.magenta);

            GameObject jug = HoldPrefab("Jug", HoldPresets.Jug(0, 0), new Color(0.95f, 0.80f, 0.25f), new Vector3(0.10f, 0.05f, 0.06f), lit);
            GameObject foothold = HoldPrefab("Foothold", HoldPresets.Foothold(0, 0), new Color(0.45f, 0.75f, 0.80f), new Vector3(0.06f, 0.03f, 0.04f), lit);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(40f, 25f, 0f);

            GameObject ground = Box("Ground", null, new Vector3(3f, -0.05f, 0f), new Vector3(20f, 0.1f, 12f), groundMaterial);
            ground.isStatic = true;

            Board p1 = CreateBoard("P1", "P1: drabinka z klam, pion", new Vector3(0f, 0f, 2f), BoardLayouts.P1(), jug, foothold, wallMaterial, groundMaterial);
            Board p9 = CreateBoard("P9", "P9: daleki chwyt (najpierw podnieś stopy)", new Vector3(6f, 0f, 2f), BoardLayouts.P9(), jug, foothold, wallMaterial, groundMaterial);

            var climber = new GameObject("Climber").AddComponent<Climber>();
            SetArray(climber, "boards", p1, p9);
            var view = climber.gameObject.AddComponent<ClimberView>();
            Set(view, "climber", climber);
            Set(view, "material", lit);

            var camera = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            camera.gameObject.AddComponent<AudioListener>();
            Set(camera.gameObject.AddComponent<ClimberCamera>(), "climber", climber);

            var overlay = new GameObject("TuningOverlay").AddComponent<TuningOverlay>();
            Set(overlay, "climber", climber);
            Set(overlay, "lineMaterial", line);
            Set(overlay, "pointMaterial", point);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Time.fixedDeltaTime = 0.01f;    // short step: the hand answers the stick without visible delay
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            AssetDatabase.SaveAssets();
        }

        static Board CreateBoard(string name, string title, Vector3 position, List<HoldData> layout,
            GameObject jug, GameObject foothold, Material wall, Material stripe)
        {
            var board = new GameObject(name).AddComponent<Board>();
            board.transform.position = position;
            Box("Wall", board.transform, new Vector3(0f, 2.2f, 0.1f), new Vector3(2.4f, 4.4f, 0.2f), wall);
            for (int i = 1; i <= 4; i++)    // height marks every metre
                Box(i + " m", board.transform, new Vector3(0f, i, 0f), new Vector3(2.4f, 0.01f, 0.004f), stripe);

            var start = new Object[4];
            for (int i = 0; i < layout.Count; i++)
            {
                var hold = (GameObject)PrefabUtility.InstantiatePrefab(layout[i].ForHands ? jug : foothold, board.transform);
                hold.name = $"{hold.name} {i}";
                hold.transform.localPosition = new Vector3(layout[i].Position.x, layout[i].Position.y, 0f);
                int slot = System.Array.IndexOf(BoardLayouts.Start, i);
                if (slot >= 0) start[slot] = hold.GetComponent<Hold>();
            }
            SetArray(board, "start", start);
            var serialized = new SerializedObject(board);
            serialized.FindProperty("title").stringValue = title;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return board;
        }

        static GameObject HoldPrefab(string name, HoldData data, Color color, Vector3 size, Material material)
        {
            string typePath = $"Assets/Holds/{name}.asset";
            var type = AssetDatabase.LoadAssetAtPath<HoldType>(typePath);
            if (type == null)
            {
                type = ScriptableObject.CreateInstance<HoldType>();
                AssetDatabase.CreateAsset(type, typePath);
            }
            type.direction = data.Direction;
            type.friction = data.Friction;
            type.capacity = data.Capacity;
            type.forHands = data.ForHands;
            type.color = color;
            EditorUtility.SetDirty(type);

            var root = new GameObject(name);
            var hold = root.AddComponent<Hold>();
            GameObject shape = Box("Shape", root.transform, new Vector3(0f, -size.y / 2f, -size.z / 2f), size, material);
            Set(hold, "type", type);
            Set(hold, "body", shape.GetComponent<Renderer>());
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Holds/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }

        static Material Material(string name, string shader, Color color)
        {
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
