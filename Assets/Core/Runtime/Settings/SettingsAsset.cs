using UnityEngine;

namespace Core
{
    /// <summary>
    /// A ScriptableObject of tunable values with one instance per project, found by convention at
    /// <c>Resources/Settings/&lt;TypeName&gt;</c>. Code reads values through <see cref="Instance"/> every time it
    /// needs them, never caching them, so edits in the Inspector take effect immediately, in play mode too.
    /// If the asset is missing, a default instance is used and a warning is logged once; the editor menu
    /// Core > Create Missing Settings Assets writes any missing asset with its default values.
    /// </summary>
    public abstract class SettingsAsset<T> : ScriptableObject where T : SettingsAsset<T>
    {
        /// <summary>The Resources sub-folder every settings asset lives in.</summary>
        public const string Folder = "Settings";

        static T _instance;

        /// <summary>The path to load from, relative to a Resources folder and without an extension.</summary>
        public static string ResourcePath => Folder + "/" + typeof(T).Name;

        public static T Instance
        {
            get
            {
                if (_instance != null) return _instance;
                _instance = Resources.Load<T>(ResourcePath);
                if (_instance == null)
                {
                    Debug.LogWarning($"No {typeof(T).Name} asset at Resources/{ResourcePath}; using defaults. Core > Create Missing Settings Assets makes one.");
                    _instance = CreateInstance<T>();
                    _instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return _instance;
            }
        }
    }
}
