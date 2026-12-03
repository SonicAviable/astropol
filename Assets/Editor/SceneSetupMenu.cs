using NavalCommand.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NavalCommand.EditorTools
{
    /// <summary>Меню «Naval Command»: создание и открытие главной сцены.</summary>
    public static class SceneSetupMenu
    {
        const string MainScene = "Assets/Scenes/Main.unity";

        [MenuItem("Naval Command/Создать главную сцену", priority = 1)]
        static void CreateMainScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            new GameObject("NavalCommand").AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, MainScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            Debug.Log($"Naval Command: сцена создана ({MainScene}) и добавлена в Build Settings. Нажмите Play.");
        }

        [MenuItem("Naval Command/Открыть главную сцену", priority = 2)]
        static void OpenMainScene()
        {
            if (!System.IO.File.Exists(MainScene)) { CreateMainScene(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(MainScene);
        }
    }
}
