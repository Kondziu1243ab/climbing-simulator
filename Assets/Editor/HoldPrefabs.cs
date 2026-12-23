using System.Collections.Generic;
using System.IO;
using ClimbingSim.Core;
using ClimbingSim.Game;
using UnityEditor;
using UnityEngine;
using static ClimbingSim.Editor.SceneKit;

namespace ClimbingSim.Editor
{
    /// <summary>Hold types and their prefabs. The numbers come from HoldCatalog, the shapes and colours are here.</summary>
    static class HoldPrefabs
    {
        /// <summary>One piece of a hold. The climber touches the hold at the origin, the wall is at z = 0 and the climber at negative z.</summary>
        struct Part
        {
            public string Name;
            public PrimitiveType Shape;
            public Vector3 Position, Size;
            /// <summary>Bright strip on the side that holds the hand. It keeps its colour, so the direction is always visible.</summary>
            public bool Grip;
        }

        /// <summary>One prefab for every kind of hold.</summary>
        public static Dictionary<HoldKind, GameObject> BuildAll(Material body, Material grip)
        {
            var prefabs = new Dictionary<HoldKind, GameObject>();
            foreach (HoldKind kind in System.Enum.GetValues(typeof(HoldKind))) prefabs[kind] = Build(kind, body, grip);
            return prefabs;
        }

        static GameObject Build(HoldKind kind, Material material, Material grip)
        {
            string typePath = $"Assets/Holds/{kind}.asset", prefabPath = $"Assets/Holds/{kind}.prefab";
            var type = AssetDatabase.LoadAssetAtPath<HoldType>(typePath);
            if (type == null)
            {
                type = ScriptableObject.CreateInstance<HoldType>();
                AssetDatabase.CreateAsset(type, typePath);
            }
            HoldData data = HoldCatalog.Get(kind).Data;
            type.direction = data.Direction;
            type.friction = data.Friction;
            type.handCapacity = data.HandCapacity;
            type.footCapacity = data.FootCapacity;
            type.twoHands = data.TwoHands;
            type.color = ColorOf(kind);
            EditorUtility.SetDirty(type);

            if (!File.Exists(prefabPath))
            {
                var empty = new GameObject(kind.ToString());
                PrefabUtility.SaveAsPrefabAsset(empty, prefabPath);
                Object.DestroyImmediate(empty);
            }
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Begin(root);
            var hold = GetOrAdd<Hold>(root);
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

        static Color ColorOf(HoldKind kind) => kind switch
        {
            HoldKind.Jug => new Color(0.95f, 0.80f, 0.25f),
            HoldKind.MiniJug => new Color(0.97f, 0.92f, 0.68f),
            HoldKind.Edge => new Color(0.66f, 0.45f, 0.88f),
            HoldKind.SmallEdge => new Color(0.95f, 0.50f, 0.75f),
            HoldKind.SloperEasy => new Color(0.93f, 0.66f, 0.42f),
            HoldKind.Sloper => new Color(0.72f, 0.50f, 0.32f),
            HoldKind.Side => new Color(0.40f, 0.45f, 0.85f),
            HoldKind.Foothold => new Color(0.45f, 0.75f, 0.80f),
            HoldKind.SmallFoothold => new Color(0.62f, 0.90f, 0.70f),
            HoldKind.Smear => new Color(0.56f, 0.60f, 0.66f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "has no colour")
        };

        static Part[] ShapeOf(HoldKind kind) => kind switch
        {
            // Deep, with a raised lip to hook the fingers behind.
            HoldKind.Jug => new[]
            {
                Cube("Shape", 0f, -0.03f, -0.035f, 0.12f, 0.06f, 0.07f), Cube("Lip", 0f, 0.004f, -0.065f, 0.12f, 0.024f, 0.014f, true)
            },
            // Room for the fingers only.
            HoldKind.MiniJug => new[]
            {
                Cube("Shape", 0f, -0.021f, -0.0175f, 0.08f, 0.042f, 0.035f), Cube("Lip", 0f, 0.003f, -0.032f, 0.08f, 0.016f, 0.01f, true)
            },
            HoldKind.Edge => new[]
            {
                Cube("Shape", 0f, -0.018f, -0.01f, 0.14f, 0.036f, 0.02f), Cube("Lip", 0f, 0f, -0.011f, 0.14f, 0.006f, 0.022f, true)
            },
            HoldKind.SmallEdge => new[]
            {
                Cube("Shape", 0f, -0.011f, -0.006f, 0.07f, 0.022f, 0.012f), Cube("Lip", 0f, 0f, -0.007f, 0.07f, 0.005f, 0.014f, true)
            },
            // Domes that sit half inside the wall. Where the hand lies, they fall away from it by 20 and by 35 degrees.
            HoldKind.SloperEasy => new[] { Dome(-0.078f, 0.069f, 0.36f, 0.18f, 0.28f), Cube("Lip", 0f, -0.007f, -0.02f, 0.16f, 0.012f, 0.014f, true) },
            HoldKind.Sloper => new[] { Dome(-0.08f, 0.067f, 0.28f, 0.2f, 0.22f), Cube("Lip", 0f, -0.009f, -0.014f, 0.1f, 0.012f, 0.012f, true) },
            HoldKind.Side => new[]
            {
                Cube("Shape", -0.02f, 0f, -0.02f, 0.04f, 0.13f, 0.04f), Cube("Lip", 0f, 0f, -0.021f, 0.006f, 0.13f, 0.042f, true)
            },
            HoldKind.Foothold => new[] { Cube("Shape", 0f, -0.015f, -0.02f, 0.06f, 0.03f, 0.04f) },
            // Room for the tip of the shoe only.
            HoldKind.SmallFoothold => new[] { Cube("Shape", 0f, -0.01f, -0.0075f, 0.03f, 0.02f, 0.015f) },
            // A painted square: nothing sticks out.
            HoldKind.Smear => new[] { Cube("Shape", 0f, 0f, -0.001f, 0.16f, 0.16f, 0.004f) },
            _ => throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "has no shape")
        };

        static Part Dome(float y, float z, float width, float height, float depth) => new Part
        {
            Name = "Shape", Shape = PrimitiveType.Sphere, Position = new Vector3(0f, y, z), Size = new Vector3(width, height, depth)
        };

        static Part Cube(string name, float x, float y, float z, float width, float height, float depth, bool grip = false) => new Part
        {
            Name = name, Shape = PrimitiveType.Cube, Position = new Vector3(x, y, z), Size = new Vector3(width, height, depth), Grip = grip
        };
    }
}
