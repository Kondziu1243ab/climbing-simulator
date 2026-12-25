using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClimbingSim.Editor
{
    /// <summary>
    /// Tools for building scenes and prefabs from code. Objects are found by name and updated in place,
    /// so a rebuild without changes leaves the files alone. Whatever was not touched since Begin can be removed.
    /// </summary>
    static class SceneKit
    {
        static readonly HashSet<GameObject> Used = new HashSet<GameObject>();

        /// <param name="prefab">Root of an opened prefab, or null for the active scene.</param>
        public static void Begin(GameObject prefab = null)
        {
            Used.Clear();
            if (prefab != null) Used.Add(prefab);
        }

        public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material) =>
            Primitive(name, parent, PrimitiveType.Cube, position, size, material);

        /// <summary>A box that stops a falling body.</summary>
        public static GameObject SolidBox(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = Box(name, parent, position, size, material);
            GetOrAdd<BoxCollider>(box);
            return box;
        }

        public static GameObject Primitive(string name, Transform parent, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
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
        public static GameObject Node(string name, Transform parent, System.Func<GameObject> create = null)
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

        public static T GetOrAdd<T>(GameObject target) where T : Component =>
            target.TryGetComponent(out T component) ? component : target.AddComponent<T>();

        public static void RemoveUnused(GameObject node)
        {
            if (!Used.Contains(node))
            {
                Object.DestroyImmediate(node);
                return;
            }
            if (PrefabUtility.IsAnyPrefabInstanceRoot(node)) return;
            for (int i = node.transform.childCount - 1; i >= 0; i--) RemoveUnused(node.transform.GetChild(i).gameObject);
        }

        public static Material MaterialAsset(string name, string shader, Color color)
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

        public static void Set(Object target, string field, Object value) => SetValue(target, field, property => property.objectReferenceValue = value);

        public static void SetArray(Object target, string field, Object[] values) => SetValue(target, field, array =>
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

        public static void SetValue(Object target, string field, System.Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(target);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
