using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BaleTargetSwitch
{
    [MenuItem("OneUp/Bale/Switch Test And Release Bot")]
    private static void RunFromMenu()
    {
        Debug.Log("BaleTargetSwitch - " + Run(BaleServerSettingsEditor.GetOrCreate()));
    }

    public static string Run(BaleServerSettings settings)
    {
        BaleConfigGenerator.Generate();
        BaleConfig config = AssetDatabase.LoadAssetAtPath<BaleConfig>(BaleConfigGenerator.ConfigPath);
        Undo.RecordObjects(new Object[] { config, settings }, "Switch Bale bot");
        Swap(config, settings);
        EditorUtility.SetDirty(config);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();

        string now = settings.testBot ? "Now on the test bot." : "Now on the release bot.";
        if (string.IsNullOrWhiteSpace(config.botUsername))
            now += " Enter its username in OneUp/Bale/Config, and its web address here.";
        if (!File.Exists(settings.filePath))
            return now;

        List<string> problems = BaleServerSettingsEditor.WriteFile(settings);
        return problems.Count == 0
            ? now + " The server's file is written again: run the server's setup with it."
            : now + " The server's file is still the old one:\n" + string.Join("\n", problems);
    }

    public static void Swap(BaleConfig config, BaleServerSettings settings)
    {
        BaleTarget next = settings.other ?? new BaleTarget();
        settings.other = new BaleTarget
        {
            isSet = true,
            botUsername = config.botUsername,
            webAddress = settings.webAddress,
            uploadTo = settings.uploadTo,
            useServer = config.useServer,
            serverUrl = config.serverUrl
        };

        config.botUsername = next.botUsername;
        settings.webAddress = next.webAddress;
        settings.uploadTo = next.uploadTo;
        if (next.isSet)
        {
            config.useServer = next.useServer;
            config.serverUrl = next.serverUrl;
        }

        settings.testBot = !settings.testBot;
    }
}
