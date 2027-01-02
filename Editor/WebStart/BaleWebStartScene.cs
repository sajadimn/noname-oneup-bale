using System;
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class BaleWebStartScene
{
    private const string LocalizationStart = "WebStart, Noname.OneUp.Localization";

    static BaleWebStartScene()
    {
        BaleSetupSteps.CreateStartScene = Create;
    }

    public static string Create(string path)
    {
        if (File.Exists(path))
            return "";
        if (LocalizationEditorSettings.ActiveLocalizationSettings == null)
            return "";

        Type start = Type.GetType(LocalizationStart) ?? typeof(BaleWebStart);
        bool isUntitledOpen = string.IsNullOrEmpty(SceneManager.GetActiveScene().path);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, isUntitledOpen ? NewSceneMode.Single : NewSceneMode.Additive);
        SceneManager.MoveGameObjectToScene(new GameObject(start.Name, start), scene);
        EditorSceneManager.SaveScene(scene, path);
        if (!isUntitledOpen)
            EditorSceneManager.CloseScene(scene, true);
        return "Created the web start scene " + path;
    }
}
