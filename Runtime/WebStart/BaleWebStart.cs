using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

public class BaleWebStart : MonoBehaviour
{
    private static readonly List<Func<bool>> Waits = new List<Func<bool>>();

    [SerializeField] private float maxWaitSeconds = 8f;
    [HideInInspector] public List<string> textTables = new List<string>();
    [HideInInspector] public List<BaleWebStartAsset> assets = new List<BaleWebStartAsset>();

    public static bool IsStarting { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadInTheBackground()
    {
        LocalizationSettings.InitializeSynchronously = false;
        LocalizationSettings.PreloadBehavior = PreloadBehavior.NoPreloading;
    }
#endif

    public static void WaitFor(Func<bool> isReady)
    {
        if (isReady != null)
            Waits.Add(isReady);
    }

    private void Awake()
    {
        IsStarting = true;
    }

    private IEnumerator Start()
    {
        float giveUpTime = Time.realtimeSinceStartup + maxWaitSeconds;
        yield return LocalizationSettings.InitializationOperation;
        foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
        {
            foreach (string table in textTables)
                yield return Keep(LocalizationSettings.StringDatabase.GetTableAsync(table, locale));

            yield return LoadAssets(locale);
        }

        yield return new WaitUntil(() => (!BaleGameSaves.IsLoading && Waits.TrueForAll(isReady => isReady())) || Time.realtimeSinceStartup > giveUpTime);
        Waits.Clear();
        IsStarting = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    private void OnDestroy()
    {
        IsStarting = false;
    }

    private IEnumerator LoadAssets(Locale locale)
    {
        Dictionary<string, AssetTable> tables = new Dictionary<string, AssetTable>();
        foreach (BaleWebStartAsset asset in assets)
        {
            if (!tables.TryGetValue(asset.table, out AssetTable table))
            {
                AsyncOperationHandle<AssetTable> loading = Keep(LocalizationSettings.AssetDatabase.GetTableAsync(asset.table, locale));
                yield return loading;
                table = loading.Result;
                tables.Add(asset.table, table);
            }

            AssetTableEntry entry = table == null ? null : table.GetEntry(asset.key);
            if (entry != null && !entry.IsEmpty)
                yield return Load(table, entry.KeyId, asset.kind);
        }
    }

    private static IEnumerator Load(AssetTable table, long id, BaleWebStartKind kind)
    {
        if (kind == BaleWebStartKind.Font)
            yield return Keep(table.GetAssetAsync<TMP_FontAsset>(id));
        else
            yield return Keep(table.GetAssetAsync<Material>(id));
    }

    private static AsyncOperationHandle<T> Keep<T>(AsyncOperationHandle<T> handle)
    {
        Addressables.ResourceManager.Acquire(handle);
        return handle;
    }
}
