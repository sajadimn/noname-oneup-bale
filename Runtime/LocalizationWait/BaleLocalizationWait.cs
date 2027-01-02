using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

public static class BaleLocalizationWait
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        WebStart.WaitFor(() => !BaleGameSaves.IsLoading);
    }
}
