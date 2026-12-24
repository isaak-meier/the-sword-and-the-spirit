using SwordAndSpirit.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SwordAndSpirit.Editor
{
    /// <summary>
    /// Makes sure Play always starts the game. After a crash Unity opens an empty scene, and Play would show nothing.
    /// Opens the arena when Unity starts on an empty scene, and starts Play from the arena when the open scene has no match in it.
    /// </summary>
    [InitializeOnLoad]
    static class ArenaFirst
    {
        const string AlreadyOpened = "ArenaFirst.AlreadyOpened";

        static ArenaFirst()
        {
            if (Application.isBatchMode) { return; }
            EditorApplication.delayCall += OnLoad;
            EditorApplication.hierarchyChanged += ChooseStart;
            EditorSceneManager.activeSceneChangedInEditMode += (from, to) => ChooseStart();
        }

        static void OnLoad()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { return; }
            if (!SessionState.GetBool(AlreadyOpened, false))
            {
                SessionState.SetBool(AlreadyOpened, true); // once per launch, so a new scene made on purpose stays open
                Scene open = SceneManager.GetActiveScene();
                if (open.path == "" && !open.isDirty && AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectSetup.ScenePath) != null) { EditorSceneManager.OpenScene(ProjectSetup.ScenePath); }
            }
            ChooseStart();
        }

        static void ChooseStart()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { return; }
            EditorSceneManager.playModeStartScene = HasMatch() ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectSetup.ScenePath);
        }

        static bool HasMatch()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i); if (!scene.isLoaded) { continue; }
                foreach (GameObject root in scene.GetRootGameObjects()) { if (root.GetComponentInChildren<DuelController>(true) != null) { return true; } }
            }
            return false;
        }
    }
}
