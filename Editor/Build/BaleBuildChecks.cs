using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BaleBuildChecks
{
    private const string Define = "BALE";
    private const int MaxShown = 12;

    static BaleBuildChecks()
    {
        BuildChecks.Add(Find);
        WebUpload.GetDefaultDestination = GetDestination;
    }

    [MenuItem("OneUp/Bale/Check Before Publishing")]
    public static void Check()
    {
        BuildTypesConfig types = AssetDatabase.LoadAssetAtPath<BuildTypesConfig>(BuildPipelinePaths.BuildTypesConfig);
        List<BuildConfig> configs = types == null
            ? new List<BuildConfig>()
            : types.buildTypesConfig.Select(x => x.buildConfig).Where(x => x != null && !x.isDevelopVersion && IsBale(x)).ToList();
        if (configs.Count == 0)
        {
            EditorUtility.DisplayDialog("Bale", "There is no Bale build config. Run OneUp/Build/Create Store Build Configs.", "Ok");
            return;
        }

        List<BuildProblem> problems = configs.SelectMany(BuildChecks.Find).ToList();
        foreach (BuildProblem problem in problems)
            Debug.LogWarning("BaleBuildChecks - " + problem.Text);
        string text = problems.Count == 0 ? "No problems found." : string.Join("\n\n", problems.Take(MaxShown).Select(x => x.Text));
        if (problems.Count > MaxShown)
            text += $"\n\nand {problems.Count - MaxShown} more in the Console.";
        EditorUtility.DisplayDialog("Bale", text, "Ok");
    }

    public static List<BuildProblem> Find(BuildConfig build)
    {
        if (!IsBale(build))
            return new List<BuildProblem>();

        return Find(build, AssetDatabase.LoadAssetAtPath<BaleConfig>(BaleConfigGenerator.ConfigPath),
            AssetDatabase.LoadAssetAtPath<BaleServerSettings>(BaleServerSettingsEditor.SettingsPath), BaleServerSettings.GameProducts);
    }

    public static List<BuildProblem> Find(BuildConfig build, BaleConfig config, BaleServerSettings settings, Func<IEnumerable<BaleServerProduct>> gameProducts)
    {
        List<BuildProblem> problems = new List<BuildProblem>();
        if (build.extraScriptingDefines == null || !build.extraScriptingDefines.Contains(Define))
            problems.Add(new BuildProblem($"The define {Define} is missing in the build config {build.name}.", true));
        if (config == null)
        {
            problems.Add(new BuildProblem("There is no Bale config. Run OneUp/Bale/Create Missing Files.", true));
            return problems;
        }

        List<string> texts = new List<string>();
        if (config.useServer && !config.HasServer)
            texts.Add("The server is on, but its address or the game id is empty, so the game runs without it.");
        if (config.HasServer && !config.serverUrl.Trim().StartsWith("https://"))
            texts.Add("The server's address must start with https://.");

        if (config.useServer && settings != null)
        {
            texts.AddRange(BaleServerFile.FindProblems(config, settings));
            if (gameProducts != null)
                texts.AddRange(gameProducts().Where(x => settings.products.All(y => y.sku != x.sku)).Select(x => x.sku + " is sold in the game but has no price in OneUp/Bale/Server Settings."));
        }
        else if (string.IsNullOrWhiteSpace(config.botUsername))
        {
            texts.Add("The bot's username is empty. Enter it in OneUp/Bale/Config.");
        }

        if (settings != null && settings.testBot != build.isDevelopVersion)
            texts.Add(settings.testBot
                ? $"This is a release build on the test bot ({config.botUsername}). Switch with OneUp/Bale/Switch Test And Release Bot."
                : $"This is a test build on the release bot ({config.botUsername}). Switch with OneUp/Bale/Switch Test And Release Bot.");

        problems.AddRange(texts.Select(x => new BuildProblem(x, false)));
        return problems;
    }

    private static WebUploadDestination GetDestination(WebBuildConfig build)
    {
        BaleServerSettings settings = AssetDatabase.LoadAssetAtPath<BaleServerSettings>(BaleServerSettingsEditor.SettingsPath);
        return settings != null && IsBale(build) ? new WebUploadDestination(settings.uploadTo, settings.webAddress) : null;
    }

    private static bool IsBale(BuildConfig build)
    {
        return build is WebBuildConfig web && web.template == BaleConfigGenerator.TemplateName;
    }
}
