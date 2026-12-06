using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Crownfall.EditorSetup
{
    /// <summary>
    /// Creates Assets/Scenes/Main.unity (a scene holding just the GameBootstrap object)
    /// the first time the project is opened, and adds it to the build settings.
    /// You can also run it any time from the menu: Crownfall > Create Main Scene.
    /// </summary>
    [InitializeOnLoad]
    public static class CrownfallSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static CrownfallSetup()
        {
            if (SessionState.GetBool("Crownfall.SetupChecked", false)) return;
            SessionState.SetBool("Crownfall.SetupChecked", true);
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) && !EditorApplication.isPlayingOrWillChangePlaymode)
                    CreateMainScene();
            };
        }

        [MenuItem("Crownfall/Create Main Scene")]
        public static void CreateMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Crownfall Game").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Crownfall: created " + ScenePath + ". Press Play to start the game.");
        }

        [MenuItem("Crownfall/Open Main Scene")]
        public static void OpenMainScene()
        {
            if (!File.Exists(ScenePath)) { CreateMainScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
