using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

public class BaleWebStartFiller : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (BaleWebStart start in root.GetComponentsInChildren<BaleWebStart>(true))
                Fill(start);
        }
    }

    public static void Fill(BaleWebStart start)
    {
        start.textTables = new List<string>();
        foreach (StringTableCollection collection in LocalizationEditorSettings.GetStringTableCollections())
            start.textTables.Add(collection.TableCollectionName);

        start.assets = new List<BaleWebStartAsset>();
        foreach (AssetTableCollection collection in LocalizationEditorSettings.GetAssetTableCollections())
        {
            foreach (SharedTableData.SharedTableEntry entry in collection.SharedData.Entries)
            {
                Type type = collection.GetEntryAssetType(entry.Id);
                bool isFont = typeof(TMP_FontAsset).IsAssignableFrom(type);
                if (isFont || typeof(Material).IsAssignableFrom(type))
                    start.assets.Add(new BaleWebStartAsset { table = collection.TableCollectionName, key = entry.Key, kind = isFont ? BaleWebStartKind.Font : BaleWebStartKind.Material });
            }
        }
    }
}
