using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Core.EditorTools
{
    /// <summary>
    /// Writes an asset, with its default values, for every <see cref="SettingsAsset{T}"/> type that doesn't
    /// have one yet. Assets go in the project's existing Resources/Settings folder (Assets/Resources/Settings
    /// if there is none), named after their type, which is where <see cref="SettingsAsset{T}.Instance"/> looks.
    /// </summary>
    public static class SettingsAssetCreator
    {
        [MenuItem("Core/Create Missing Settings Assets")]
        public static void CreateMissing()
        {
            var made = CreateMissingAssets();
            Debug.Log(made.Count == 0 ? "Every settings asset already exists." : "Created " + string.Join(", ", made));
        }

        /// <summary>Returns the paths of the assets it created.</summary>
        public static List<string> CreateMissingAssets()
        {
            string folder = SettingsFolder();
            var made = new List<string>();
            foreach (var type in SettingsTypes())
            {
                string resourcePath = SettingsAsset<DummySettings>.Folder + "/" + type.Name;
                if (Resources.Load(resourcePath, type) != null) continue;
                var asset = ScriptableObject.CreateInstance(type);
                string path = $"{folder}/{type.Name}.asset";
                AssetDatabase.CreateAsset(asset, path);
                made.Add(path);
            }
            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>Every concrete class deriving from SettingsAsset&lt;T&gt;.</summary>
        public static IEnumerable<Type> SettingsTypes() =>
            TypeCache.GetTypesDerivedFrom<ScriptableObject>()
                .Where(t => !t.IsAbstract && !t.IsGenericType && t != typeof(DummySettings) && IsSettings(t) && !IsTestCode(t))
                .OrderBy(t => t.Name);

        /// <summary>Test doubles never get assets: skip anything from an assembly that references NUnit.</summary>
        static bool IsTestCode(Type t) =>
            t.Assembly.GetReferencedAssemblies().Any(a => a.Name.StartsWith("nunit", StringComparison.OrdinalIgnoreCase));

        static bool IsSettings(Type t)
        {
            for (var b = t.BaseType; b != null; b = b.BaseType)
                if (b.IsGenericType && b.GetGenericTypeDefinition() == typeof(SettingsAsset<>)) return true;
            return false;
        }

        static string SettingsFolder()
        {
            var existing = Directory.GetDirectories("Assets", SettingsAsset<DummySettings>.Folder, SearchOption.AllDirectories)
                .Select(d => d.Replace('\\', '/'))
                .FirstOrDefault(d => Path.GetFileName(Path.GetDirectoryName(d)) == "Resources");
            if (existing != null) return existing;
            const string fallback = "Assets/Resources/" + SettingsAsset<DummySettings>.Folder;
            Directory.CreateDirectory(fallback);
            AssetDatabase.Refresh();
            return fallback;
        }

        /// <summary>Only here to read the generic base class's constants.</summary>
        sealed class DummySettings : SettingsAsset<DummySettings> { }
    }
}
