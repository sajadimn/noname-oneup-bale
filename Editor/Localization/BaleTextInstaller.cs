using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

[InitializeOnLoad]
public static class BaleTextInstaller
{
    public const string TableName = "UI";
    public const string TableFolder = "Assets/Localization/Tables";
    public const string EnglishLocale = "en-US";
    public const string PersianLocale = "fa-IR";

    private static readonly string[] Locales = { EnglishLocale, PersianLocale };

    static BaleTextInstaller()
    {
        if (!Application.isBatchMode)
            EditorApplication.delayCall += AutoRun;
    }

    [MenuItem("OneUp/Bale/Add Texts")]
    private static void RunFromMenu()
    {
        Debug.Log(Install() ? "BaleTextInstaller - Texts added" : "BaleTextInstaller - Nothing to add");
    }

    public static bool Install()
    {
        List<Locale> locales = Locales.Select(code => LocalizationEditorSettings.GetLocale(code)).Where(locale => locale != null).ToList();
        if (locales.Count < Locales.Length)
        {
            Debug.LogWarning("BaleTextInstaller - English and Persian locales are not set up yet, texts not added");
            return false;
        }

        bool changed = false;
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
        if (collection == null)
        {
            collection = LocalizationEditorSettings.CreateStringTableCollection(TableName, TableFolder, locales);
            changed = true;
        }

        foreach (string locale in Locales)
        {
            if (collection.GetTable(locale) != null)
                continue;

            collection.AddNewTable(locale);
            changed = true;
        }

        foreach (BaleText text in BaleTexts.All)
        {
            changed |= AddText(collection, EnglishLocale, text.Key, text.English);
            changed |= AddText(collection, PersianLocale, text.Key, text.Persian);
        }

        if (!changed)
            return false;

        EditorUtility.SetDirty(collection.SharedData);
        AssetDatabase.SaveAssets();
        return true;
    }

    private static void AutoRun()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += AutoRun;
            return;
        }

        BaleConfig config = AssetDatabase.LoadAssetAtPath<BaleConfig>(BaleConfigGenerator.ConfigPath);
        if (config != null && config.HasServer && LocalizationEditorSettings.ActiveLocalizationSettings != null && Install())
            Debug.Log("BaleTextInstaller - Texts added");
    }

    private static bool AddText(StringTableCollection collection, string locale, string key, string value)
    {
        StringTable table = collection.GetTable(locale) as StringTable;
        if (table == null || !string.IsNullOrEmpty(table.GetEntry(key)?.Value))
            return false;

        table.AddEntry(key, value);
        EditorUtility.SetDirty(table);
        return true;
    }
}
