using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BaleServerSettings))]
public class BaleServerSettingsEditor : Editor
{
    public const string SettingsPath = "Assets/Settings/Bale/BaleServerSettings.asset";
    private const int RialsInToman = 10;

    private string message;

    [MenuItem("OneUp/Bale/Server Settings")]
    public static void Select()
    {
        Selection.activeObject = GetOrCreate();
    }

    public static BaleServerSettings GetOrCreate()
    {
        BaleServerSettings settings = AssetDatabase.LoadAssetAtPath<BaleServerSettings>(SettingsPath);
        if (settings != null)
            return settings;

        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        AssetDatabase.Refresh();
        settings = CreateInstance<BaleServerSettings>();
        if (BaleServerSettings.GameProducts != null)
            settings.AddMissing(BaleServerSettings.GameProducts());
        AssetDatabase.CreateAsset(settings, SettingsPath);
        return settings;
    }

    public static List<string> WriteFile(BaleServerSettings settings)
    {
        BaleConfigGenerator.Generate();
        BaleConfig config = AssetDatabase.LoadAssetAtPath<BaleConfig>(BaleConfigGenerator.ConfigPath);
        List<string> problems = BaleServerFile.FindProblems(config, settings);
        if (problems.Count > 0)
            return problems;

        string folder = Path.GetDirectoryName(settings.filePath);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);
        File.WriteAllText(settings.filePath, BaleServerFile.Create(config, settings));
        return problems;
    }

    public override void OnInspectorGUI()
    {
        BaleServerSettings settings = (BaleServerSettings)target;
        EditorGUILayout.LabelField("Bot", settings.testBot ? "Test bot" : "Release bot", EditorStyles.boldLabel);
        if (GUILayout.Button(settings.testBot ? "Switch To The Release Bot" : "Switch To The Test Bot"))
            message = BaleTargetSwitch.Run(settings);

        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", nameof(BaleServerSettings.testBot), nameof(BaleServerSettings.products));
        EditorGUILayout.PropertyField(serializedObject.FindProperty(nameof(BaleServerSettings.products)));
        serializedObject.ApplyModifiedProperties();

        foreach (BaleServerProduct product in settings.products.Where(x => x.priceInRials > 0))
            EditorGUILayout.LabelField(product.sku, (product.priceInRials / (float)RialsInToman).ToString("N0") + " toman");

        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(BaleServerSettings.GameProducts == null))
        {
            if (GUILayout.Button("Get Products From The Game"))
                GetProducts(settings);
        }

        if (GUILayout.Button("Create The Server's File"))
        {
            List<string> problems = WriteFile(settings);
            message = problems.Count > 0 ? "Not created:\n" + string.Join("\n", problems) : "Created " + settings.filePath;
        }

        if (!string.IsNullOrEmpty(message))
            EditorGUILayout.HelpBox(message, MessageType.Info);
        EditorGUILayout.HelpBox("Prices are in rials. Tokens are never written here: the server's setup asks for them.", MessageType.None);
    }

    private void GetProducts(BaleServerSettings settings)
    {
        List<BaleServerProduct> products = BaleServerSettings.GameProducts().ToList();
        Undo.RecordObject(settings, "Get products");
        List<string> added = settings.AddMissing(products);
        List<string> unknown = settings.GetUnknown(products);
        EditorUtility.SetDirty(settings);
        message = added.Count > 0 ? "Added: " + string.Join(", ", added) : "Nothing new.";
        if (unknown.Count > 0)
            message += "\nNot in the game any more: " + string.Join(", ", unknown);
    }
}
