using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class MenuBuilder3
{
    [MenuItem("Tools/Build Menu Scene")]
    static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.16f, 0.30f);
        }

        string menuPath = "Assets/Scenes/Menu.unity";
        EditorSceneManager.SaveScene(scene, menuPath);

        // порядок сцен: Menu -> Level1 -> Level2 -> World
        var list = new List<EditorBuildSettingsScene>();
        foreach (string p in new[] { menuPath, "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity", "Assets/Scenes/World.unity" })
        {
            if (System.IO.File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            else Debug.LogWarning("Не нашла сцену " + p);
        }
        EditorBuildSettings.scenes = list.ToArray();

        Debug.Log("Сцена Menu создана, порядок сцен настроен. Нажми Play.");
    }
}