using System.Collections.Generic;
using System.IO;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClimbingSim.Editor
{
    /// <summary>
    /// Builds hold types, prefabs and the test scene from BoardLayouts, so the scene and the tests share one source.
    /// Objects are updated in place, so a rebuild without changes leaves the files alone.
    /// Everything in the scene that does not come from here is removed.
    /// </summary>
    public static class TestBoardsBuilder
    {
        const string ScenePath = "Assets/Scenes/TestBoards.unity";
        const float GapBetweenBoards = 3.6f;

        /// <summary>One piece of a hold. The climber touches the hold at the origin, the wall is at z = 0 and the climber at negative z.</summary>
        struct Part
        {
            public string Name;
            public PrimitiveType Shape;
            public Vector3 Position, Size;
            /// <summary>Bright strip on the side that holds the hand. It keeps its colour, so the direction is always visible.</summary>
            public bool Grip;
        }

        static readonly HashSet<GameObject> Used = new HashSet<GameObject>();

        [MenuItem("Climbing/Rebuild Test Boards")]
        static void BuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        public static void Build()
        {
            foreach (string folder in new[] { "Materials", "Holds", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/" + folder)) AssetDatabase.CreateFolder("Assets", folder);

            Material lit = Material("Capsule", "Universal Render Pipeline/Lit", Color.white);
            Material wall = Material("Wall", "Universal Render Pipeline/Lit", new Color(0.36f, 0.38f, 0.42f));
            Material dark = Material("Ground", "Universal Render Pipeline/Lit", new Color(0.22f, 0.23f, 0.25f));
            Material grip = Material("Grip", "Universal Render Pipeline/Lit", new Color(0.95f, 0.95f, 0.92f));
            Material line = Material("Line", "Universal Render Pipeline/Particles/Unlit", Color.white);
            Material point = Material("Point", "Universal Render Pipeline/Unlit", Color.magenta);
            var prefabs = new Dictionary<HoldKind, GameObject>();
            foreach (HoldKind kind in System.Enum.GetValues(typeof(HoldKind))) prefabs[kind] = HoldPrefab(kind, lit, grip);

            Scene scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Used.Clear();

            Light sun = Component<Light>(Node("Light", null));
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
                boards[i] = CreateBoard(layout, edge + layout.Width / 2f, prefabs, wall, dark);
                edge += layout.Width + GapBetweenBoards;
            }
            Box("Ground", null, new Vector3(edge / 2f, -0.05f, 0f), new Vector3(edge + 14f, 0.1f, 14f), dark).isStatic = true;

            var climber = Component<Climber>(Node("Climber", null));
            SetArray(climber, "boards", boards);
            var view = Component<ClimberView>(climber.gameObject);
            Set(view, "climber", climber);
            Set(view, "material", lit);

            var camera = Component<Camera>(Node("Camera", null));
            camera.tag = "MainCamera";
            camera.fieldOfView = 45f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.13f, 0.15f);
            Component<AudioListener>(camera.gameObject);
            Set(Component<ClimberCamera>(camera.gameObject), "climber", climber);

            var overlay = Component<TuningOverlay>(Node("TuningOverlay", null));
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

        static Board CreateBoard(BoardLayout layout, float x, Dictionary<HoldKind, GameObject> prefabs, Material wall, Material stripe)
        {
            var board = Component<Board>(Node(layout.Name, null));
            // Overhangs start higher, so the climber hangs above the ground and the camera fits below.
            float height = 1.5f * Mathf.Sin(layout.Overhang * Mathf.Deg2Rad);
            board.transform.SetPositionAndRotation(new Vector3(x, height, 2f), Quaternion.Euler(-layout.Overhang, 0f, 0f));

            float top = 0f;
            foreach (HoldPlacement hold in layout.Holds) top = Mathf.Max(top, hold.Position.y);
            float wallHeight = Mathf.Max(4.4f, top + 0.8f);
            Box("Wall", board.transform, new Vector3(0f, wallHeight / 2f, 0.1f), new Vector3(layout.Width, wallHeight, 0.2f), wall);
            for (int i = 1; i < wallHeight; i++)    // height marks every metre
                Box(i + " m", board.transform, new Vector3(0f, i, 0f), new Vector3(layout.Width, 0.01f, 0.004f), stripe);

            var start = new Object[4];
            for (int i = 0; i < layout.Holds.Count; i++)
            {
                HoldPlacement placement = layout.Holds[i];
                GameObject prefab = prefabs[placement.Kind];
                GameObject hold = Node($"{placement.Kind} {i}", board.transform, () => (GameObject)PrefabUtility.InstantiatePrefab(prefab));
                hold.transform.localPosition = placement.Position;
                hold.transform.localRotation = Quaternion.Euler(0f, 0f, placement.Rotation);
                hold.transform.SetAsLastSibling();  // Board reads the holds in this order
                int slot = System.Array.IndexOf(BoardLayouts.Start, i);
                if (slot >= 0) start[slot] = hold.GetComponent<Hold>();
            }
            SetArray(board, "start", start);
            SetValue(board, "title", property => property.stringValue = layout.Title);
            return board;
        }

        static Color ColorOf(HoldKind kind) => kind switch
        {
            HoldKind.Jug => new Color(0.95f, 0.80f, 0.25f),
            HoldKind.Edge => new Color(0.66f, 0.45f, 0.88f),
            HoldKind.SmallEdge => new Color(0.95f, 0.50f, 0.75f),
            HoldKind.Sloper => new Color(0.72f, 0.50f, 0.32f),
            HoldKind.Side => new Color(0.40f, 0.45f, 0.85f),
            HoldKind.Foothold => new Color(0.45f, 0.75f, 0.80f),
            _ => new Color(0.56f, 0.60f, 0.66f)
        };

        static Part[] ShapeOf(HoldKind kind) => kind switch
        {
            // Deep, with a raised lip to hook the fingers behind.
            HoldKind.Jug => new[]
            {
                Cube("Shape", 0f, -0.03f, -0.035f, 0.12f, 0.06f, 0.07f), Cube("Lip", 0f, 0.004f, -0.065f, 0.12f, 0.024f, 0.014f, true)
            },
            HoldKind.Edge => new[]
            {
                Cube("Shape", 0f, -0.018f, -0.01f, 0.14f, 0.036f, 0.02f), Cube("Lip", 0f, 0f, -0.011f, 0.14f, 0.006f, 0.022f, true)
            },
            HoldKind.SmallEdge => new[]
            {
                Cube("Shape", 0f, -0.011f, -0.006f, 0.07f, 0.022f, 0.012f), Cube("Lip", 0f, 0f, -0.007f, 0.07f, 0.005f, 0.014f, true)
            },
            HoldKind.Sloper => new[]
            {
                new Part { Name = "Shape", Shape = PrimitiveType.Sphere, Position = new Vector3(0f, -0.06f, 0f), Size = new Vector3(0.22f, 0.13f, 0.16f) },
                Cube("Lip", 0f, -0.008f, -0.047f, 0.08f, 0.01f, 0.012f, true)
            },
            HoldKind.Side => new[]
            {
                Cube("Shape", -0.02f, 0f, -0.02f, 0.04f, 0.13f, 0.04f), Cube("Lip", 0f, 0f, -0.021f, 0.006f, 0.13f, 0.042f, true)
            },
            HoldKind.Foothold => new[] { Cube("Shape", 0f, -0.015f, -0.02f, 0.06f, 0.03f, 0.04f) },
            // A painted square: nothing sticks out.
            _ => new[] { Cube("Shape", 0f, 0f, -0.001f, 0.16f, 0.16f, 0.004f) }
        };

        static Part Cube(string name, float x, float y, float z, float width, float height, float depth, bool grip = false) => new Part
        {
            Name = name, Shape = PrimitiveType.Cube, Position = new Vector3(x, y, z), Size = new Vector3(width, height, depth), Grip = grip
        };

        static GameObject HoldPrefab(HoldKind kind, Material material, Material grip)
        {
            string typePath = $"Assets/Holds/{kind}.asset", prefabPath = $"Assets/Holds/{kind}.prefab";
            var type = AssetDatabase.LoadAssetAtPath<HoldType>(typePath);
            if (type == null)
            {
                type = ScriptableObject.CreateInstance<HoldType>();
                AssetDatabase.CreateAsset(type, typePath);
            }
            HoldData data = HoldPresets.Get(kind);
            type.direction = data.Direction;
            type.friction = data.Friction;
            type.capacity = data.Capacity;
            type.forHands = data.ForHands;
            type.color = ColorOf(kind);
            EditorUtility.SetDirty(type);

            if (!File.Exists(prefabPath))
            {
                var empty = new GameObject(kind.ToString());
                PrefabUtility.SaveAsPrefabAsset(empty, prefabPath);
                Object.DestroyImmediate(empty);
            }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Used.Clear();
            Used.Add(root);
            var hold = Component<Hold>(root);
            foreach (Part part in ShapeOf(kind))
            {
                GameObject shape = Primitive(part.Name, root.transform, part.Shape, part.Position, part.Size, part.Grip ? grip : material);
                if (!part.Grip) Set(hold, "body", shape.GetComponent<Renderer>());
            }
            Set(hold, "type", type);
            RemoveUnused(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            return prefab;
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material) =>
            Primitive(name, parent, PrimitiveType.Cube, position, size, material);

        static GameObject Primitive(string name, Transform parent, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
        {
            GameObject part = Node(name, parent, () =>
            {
                GameObject created = GameObject.CreatePrimitive(shape);
                Object.DestroyImmediate(created.GetComponent<Collider>());
                return created;
            });
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part;
        }

        /// <summary>The object with this name from the previous build, or a new one.</summary>
        static GameObject Node(string name, Transform parent, System.Func<GameObject> create = null)
        {
            GameObject node = null;
            if (parent != null) node = parent.Find(name)?.gameObject;
            else
                foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                    if (root.name == name) node = root;
            if (node == null)
            {
                node = create != null ? create() : new GameObject();
                node.name = name;
                if (parent != null) node.transform.SetParent(parent, false);
            }
            Used.Add(node);
            return node;
        }

        static T Component<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        static void RemoveUnused(GameObject node)
        {
            if (!Used.Contains(node))
            {
                Object.DestroyImmediate(node);
                return;
            }
            if (PrefabUtility.IsAnyPrefabInstanceRoot(node)) return;
            for (int i = node.transform.childCount - 1; i >= 0; i--) RemoveUnused(node.transform.GetChild(i).gameObject);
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

        static void Set(Object target, string field, Object value) => SetValue(target, field, property => property.objectReferenceValue = value);

        static void SetArray(Object target, string field, Object[] values) => SetValue(target, field, array =>
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

        static void SetValue(Object target, string field, System.Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(target);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
