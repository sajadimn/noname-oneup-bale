using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BaleConfigGenerator
{
    public const string ConfigPath = "Assets/Settings/Bale/Resources/" + BaleConfig.FileName + ".asset";
    public const string TemplateFolder = "Assets/WebGLTemplates/Bale";
    public const string TemplateName = "PROJECT:Bale";

    private const string PackageTemplate = "Packages/noname-oneup-bale/WebTemplate~/Bale";

    static BaleConfigGenerator()
    {
        EditorApplication.delayCall += Generate;
    }

    [MenuItem("OneUp/Bale/Create Missing Files")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        CreateConfig();
        if (!Directory.Exists(TemplateFolder))
            CopyTemplate();
    }

    [MenuItem("OneUp/Bale/Config")]
    public static void SelectConfig()
    {
        CreateConfig();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<BaleConfig>(ConfigPath);
    }

    [MenuItem("OneUp/Bale/Reset Web Page To Package Version")]
    public static void CopyTemplate()
    {
        Directory.CreateDirectory(TemplateFolder);
        foreach (string file in Directory.GetFiles(Path.GetFullPath(PackageTemplate)))
            File.Copy(file, Path.Combine(TemplateFolder, Path.GetFileName(file)), true);
        AssetDatabase.Refresh();
    }

    private static void CreateConfig()
    {
        if (File.Exists(ConfigPath))
            return;

        Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
        AssetDatabase.Refresh();
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<BaleConfig>(), ConfigPath);
        Debug.Log($"BaleConfigGenerator - Created {ConfigPath}");
    }
}
