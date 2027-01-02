#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

public static class BaleBridge
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int BaleIsAvailable();
    [DllImport("__Internal")] private static extern string BaleGetInitData();
    [DllImport("__Internal")] private static extern string BaleGetUser();
    [DllImport("__Internal")] private static extern string BaleGetStartParam();
    [DllImport("__Internal")] private static extern string BaleGetColorScheme();
    [DllImport("__Internal")] private static extern void BaleStart(int expand, int confirmClosing, string headerColor);
    [DllImport("__Internal")] private static extern void BaleClose();
    [DllImport("__Internal")] private static extern void BaleSetBackButton(int visible);
    [DllImport("__Internal")] private static extern void BaleHaptic(int kind, string style);
    [DllImport("__Internal")] private static extern void BaleOpenLink(string url);
    [DllImport("__Internal")] private static extern void BaleAddToHomeScreen();
    [DllImport("__Internal")] private static extern void BaleAskReview(int delaySeconds);
    [DllImport("__Internal")] private static extern void BaleShareText(string text);
    [DllImport("__Internal")] private static extern void BaleOpenInvoice(string invoice);
    [DllImport("__Internal")] private static extern void BaleFlushFiles();
    [DllImport("__Internal")] private static extern string BaleTakePageError();

    public static bool IsAvailable() => BaleIsAvailable() == 1;
    public static string GetInitData() => BaleGetInitData();
    public static string GetUser() => BaleGetUser();
    public static string GetStartParam() => BaleGetStartParam();
    public static string GetColorScheme() => BaleGetColorScheme();
    public static void Start(bool expand, bool confirmClosing, string headerColor) => BaleStart(expand ? 1 : 0, confirmClosing ? 1 : 0, headerColor ?? "");
    public static void Close() => BaleClose();
    public static void SetBackButton(bool visible) => BaleSetBackButton(visible ? 1 : 0);
    public static void Haptic(BaleHapticKind kind, string style) => BaleHaptic((int)kind, style);
    public static void OpenLink(string url) => BaleOpenLink(url);
    public static void AddToHomeScreen() => BaleAddToHomeScreen();
    public static void AskReview(int delaySeconds) => BaleAskReview(delaySeconds);
    public static bool ShareText(string text)
    {
        BaleShareText(text);
        return true;
    }

    public static void OpenInvoice(string invoice) => BaleOpenInvoice(invoice);
    public static void FlushFiles() => BaleFlushFiles();
    public static string TakePageError() => BaleTakePageError();
#else
    public static bool IsAvailable() => false;
    public static string GetInitData() => "";
    public static string GetUser() => "";
    public static string GetStartParam() => "";
    public static string GetColorScheme() => "";
    public static void Start(bool expand, bool confirmClosing, string headerColor) { }
    public static void Close() { }
    public static void SetBackButton(bool visible) { }
    public static void Haptic(BaleHapticKind kind, string style) { }
    public static void OpenLink(string url) => UnityEngine.Application.OpenURL(url);
    public static void AddToHomeScreen() { }
    public static void AskReview(int delaySeconds) { }
    public static bool ShareText(string text)
    {
        UnityEngine.GUIUtility.systemCopyBuffer = text;
        return false;
    }

    public static void OpenInvoice(string invoice) { }
    public static void FlushFiles() { }
    public static string TakePageError() => "";
#endif
}
