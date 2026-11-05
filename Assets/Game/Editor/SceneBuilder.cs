using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gloop.EditorTools
{
    /// <summary>Creates the single scene the game needs: one GameObject carrying GameRoot.</summary>
    public static class SceneBuilder
    {
        const string ScenePath = "Assets/Game/Scenes/Main.unity";

        [MenuItem("Gloop/Rebuild Main Scene")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ScenePath));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("GameRoot").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Grudge & Gloop";
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
            Debug.Log("Gloop: main scene rebuilt.");
        }
    }
}
