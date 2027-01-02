using UnityEngine;

public class BaleGameSaves : MonoBehaviour
{
    private static BaleGameSaves instance;

    private BaleGameSaver saver;

    public static bool IsLoading => instance != null && instance.saver.IsLoading;

    public static void Begin(BaleGameSave game)
    {
        if (instance != null || !BaleManager.IsInBale || !BaleManager.Instance.HasServer || BaleManager.Instance.User == null)
            return;

        BaleGameSaver saver = new BaleGameSaver(BaleManager.Instance.Server, BaleManager.Instance.User.id, game);
        instance = BaleManager.Instance.gameObject.AddComponent<BaleGameSaves>();
        instance.saver = saver;
        saver.Load(Time.realtimeSinceStartup);
    }

    public static void SendNow()
    {
        if (instance != null)
            instance.saver.SendNow();
    }

    private void Update()
    {
        saver.Update(Time.realtimeSinceStartup);
    }

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused)
            saver?.SendNow();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            saver?.SendNow();
    }
}
