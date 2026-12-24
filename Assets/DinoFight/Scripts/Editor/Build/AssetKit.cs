using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DinoFight.EditorTools
{
    /// <summary>Utilidades para crear assets y rellenar sus campos serializados privados.</summary>
    internal static class AssetKit
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Devuelve el asset existente o lo crea, conservando siempre su GUID.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new FileNotFoundException($"Falta {typeof(T).Name} en {path}");
            return asset;
        }

        public static Sprite[] LoadSprites(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();

        public static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{ProjectPaths.Meshes}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = name;
                return existing;
            }
            EnsureFolder(ProjectPaths.Meshes);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static T Wire<T>(T target, params (string path, object value)[] fields) where T : Object
        {
            var serialized = new SerializedObject(target);
            foreach ((string path, object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(path)
                    ?? throw new ArgumentException($"{target.GetType().Name} no tiene el campo {path}");
                Assign(property, value);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
            return target;
        }

        private static void Assign(SerializedProperty property, object value)
        {
            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                var items = ((IEnumerable)value).Cast<object>().ToArray();
                property.arraySize = items.Length;
                for (int i = 0; i < items.Length; i++) Assign(property.GetArrayElementAtIndex(i), items[i]);
                return;
            }
            // Un conjunto de pares describe una estructura anidada.
            if (value is (string, object)[] nested)
            {
                foreach ((string path, object child) in nested)
                    Assign(property.FindPropertyRelative(path) ?? throw new ArgumentException($"Falta {property.propertyPath}.{path}"), child);
                return;
            }
            if (value is Object or null) property.objectReferenceValue = value as Object;
            else property.boxedValue = value switch
            {
                Enum e => Convert.ToInt32(e),
                int i when property.propertyType == SerializedPropertyType.Float => (float)i,
                _ => value
            };
        }
    }
}
