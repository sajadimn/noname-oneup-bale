using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BaleSetup
{
    private static readonly string[] ConfigNames = { "BaleWeb", "BaleDevelop" };

    [MenuItem("OneUp/Bale/Set Up This Game", false, 0)]
    private static void RunFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        List<string> done = Run();
        List<string> left = FindLeft();
        foreach (string line in done)
            Debug.Log("BaleSetup - " + line);
        foreach (string line in left)
            Debug.LogWarning("BaleSetup - " + line);
        EditorUtility.DisplayDialog("Bale", $"{Join("Done", done, "Nothing to do, everything was there.")}\n\n{Join("Left for you", left, "Nothing.")}", "Ok");
    }

    public static List<string> Run()
    {
        List<string> done = new List<string>();
        bool hadConfig = File.Exists(BaleConfigGenerator.ConfigPath);
        bool hadPage = Directory.Exists(BaleConfigGenerator.TemplateFolder);
        BaleConfigGenerator.Generate();
        if (!hadConfig)
            done.Add("Created the Bale config");
        if (!hadPage)
            done.Add("Created the web page");

        BuildPipelineConfigGenerator.Generate();
        BuildTypesConfig types = AssetDatabase.LoadAssetAtPath<BuildTypesConfig>(BuildPipelinePaths.BuildTypesConfig);
        BuildConfig source = types.buildTypesConfig.Select(x => x.buildConfig).FirstOrDefault(x => x != null && !(x is WebBuildConfig) && !string.IsNullOrEmpty(x.projectName));
        List<WebBuildConfig> builds = ConfigNames.Select(name => AddBuild(types, name, source, done)).ToList();

        BaleConfig config = AssetDatabase.LoadAssetAtPath<BaleConfig>(BaleConfigGenerator.ConfigPath);
        string gameId = BaleSetupSteps.GetGameId(builds[0].projectName);
        if (string.IsNullOrWhiteSpace(config.gameId) && gameId != "")
        {
            config.gameId = gameId;
            EditorUtility.SetDirty(config);
            done.Add("Set the game id to " + gameId);
        }

        if (!File.Exists(BaleServerSettingsEditor.SettingsPath))
        {
            BaleServerSettingsEditor.GetOrCreate();
            done.Add("Created the server settings");
        }

        AddStartScene(builds, done);
        AssetDatabase.SaveAssets();
        return done;
    }

    private static List<string> FindLeft()
    {
        List<string> left = new List<string>();
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            left.Add("Install Web Build Support for this Unity version in Unity Hub.");

        WebBuildConfig build = AssetDatabase.LoadAssetAtPath<WebBuildConfig>(GetPath(ConfigNames[0]));
        if (build == null)
            return left;

        left.AddRange(BuildRules.FindEmptySettings(build).Select(x => $"Fill {x} in the build config {build.name}."));
        left.AddRange(BuildChecks.Find(build).Select(x => x.Text));
        return left;
    }

    private static WebBuildConfig AddBuild(BuildTypesConfig types, string name, BuildConfig source, List<string> done)
    {
        BuildStoreConfig store = BuildStoreConfigs.All.First(x => x.name == name);
        BuildTypeConfig row = types.buildTypesConfig.Find(x => x.buildType == store.buildType);
        WebBuildConfig build = row?.buildConfig as WebBuildConfig;
        if (build == null)
            build = AssetDatabase.LoadAssetAtPath<WebBuildConfig>(GetPath(name));
        if (build == null)
        {
            build = ScriptableObject.CreateInstance<WebBuildConfig>();
            build.buildTargetGroup = BuildTargetGroup.WebGL;
            build.buildTarget = BuildTarget.WebGL;
            build.buildType = store.buildType;
            build.exportType = store.exportType;
            build.isDevelopVersion = store.isDevelopVersion;
            build.extraScriptingDefines = store.extraScriptingDefines.ToArray();
            build.template = BaleConfigGenerator.TemplateName;
            AssetDatabase.CreateAsset(build, GetPath(name));
            done.Add("Created the build config " + name);
        }

        if (source != null)
        {
            build.projectName = Fill(build.projectName, source.projectName);
            build.companyName = Fill(build.companyName, source.companyName);
            build.productName = Fill(build.productName, source.productName);
            build.packageName = Fill(build.packageName, source.packageName);
        }

        build.projectName = Fill(build.projectName, PlayerSettings.productName);
        build.companyName = Fill(build.companyName, PlayerSettings.companyName);
        build.productName = Fill(build.productName, PlayerSettings.productName);
        build.packageName = Fill(build.packageName, PlayerSettings.applicationIdentifier);

        if (build.scenes == null || build.scenes.Length == 0)
            build.scenes = source != null && source.scenes != null && source.scenes.Length > 0
                ? source.scenes.ToArray()
                : EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        EditorUtility.SetDirty(build);

        if (row == null)
            types.buildTypesConfig.Add(new BuildTypeConfig { buildType = store.buildType, buildConfig = build });
        else
            row.buildConfig = build;
        EditorUtility.SetDirty(types);
        return build;
    }

    private static void AddStartScene(List<WebBuildConfig> builds, List<string> done)
    {
        foreach (WebBuildConfig build in builds)
        {
            bool hasOwn = string.IsNullOrEmpty(build.startScene) || build.scenes.Any(x => Path.GetFileName(x) == Path.GetFileName(build.startScene));
            if (hasOwn || BaleSetupSteps.CreateStartScene == null)
                continue;

            string created = BaleSetupSteps.CreateStartScene(build.startScene);
            if (created != "")
                done.Add(created);
        }
    }

    private static string Fill(string current, string other)
    {
        return string.IsNullOrEmpty(current) ? other : current;
    }

    private static string GetPath(string name)
    {
        return $"{BuildPipelinePaths.Folder}/{name}.asset";
    }

    private static string Join(string title, List<string> lines, string empty)
    {
        return title + ":\n" + (lines.Count == 0 ? empty : string.Join("\n", lines.Select(x => "• " + x)));
    }
}
