using System;
using UnityEngine;
using UnityEngine.Scripting;

public class BaleManager : MonoSingleton<BaleManager>
{
    private Action<BaleShareResult> onShared;
    private Action<BaleInvoiceStatus> onInvoiceClosed;

    public event Action BackPressed;

    public static bool IsInBale => BaleBridge.IsAvailable();

    public BaleConfig Config { get; private set; }
    public BaleUser User { get; private set; }
    public string StartParam { get; private set; } = "";
    public string InitData { get; private set; } = "";
    public BaleServer Server { get; private set; }

    public bool HasServer => Server != null;
    public bool IsDark => BaleBridge.GetColorScheme() == "dark";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void StartInBale()
    {
        if (!IsInBale)
            return;

        BaleManager manager = Instance;
        BaleBridge.Start(manager.Config.expandOnStart, manager.Config.confirmClosing, manager.Config.headerColor);
        manager.ReportErrors();
    }

    protected override void OnCreateSingleton()
    {
        gameObject.name = nameof(BaleManager);
        Config = Resources.Load<BaleConfig>(BaleConfig.FileName);
        if (Config == null)
            Config = ScriptableObject.CreateInstance<BaleConfig>();

        if (!IsInBale)
            return;

        InitData = BaleBridge.GetInitData();
        StartParam = BaleBridge.GetStartParam();
        string user = BaleBridge.GetUser();
        User = string.IsNullOrEmpty(user) ? null : JsonUtility.FromJson<BaleUser>(user);
        if (Config.HasServer)
            Server = new BaleServer(this, Config, InitData);
    }

    public void SetBackButton(bool visible)
    {
        BaleBridge.SetBackButton(visible);
    }

    public void Close()
    {
        BaleBridge.Close();
    }

    public void Impact(BaleImpact impact)
    {
        BaleBridge.Haptic(BaleHapticKind.Impact, impact.ToString().ToLowerInvariant());
    }

    public void Notice(BaleNotice notice)
    {
        BaleBridge.Haptic(BaleHapticKind.Notice, notice.ToString().ToLowerInvariant());
    }

    public void SelectionChanged()
    {
        BaleBridge.Haptic(BaleHapticKind.Selection, "");
    }

    public void OpenLink(string url)
    {
        BaleBridge.OpenLink(url);
    }

    public void AddToHomeScreen()
    {
        BaleBridge.AddToHomeScreen();
    }

    public void AskReview(int delaySeconds = 0)
    {
        BaleBridge.AskReview(delaySeconds);
    }

    public string GetInviteLink()
    {
        return BaleRules.GetLink(Config.botUsername, BaleRules.GetInviteParam(User?.id ?? 0));
    }

    public void ShareInvite(string message, Action<BaleShareResult> onDone = null)
    {
        Share($"{message}\n{GetInviteLink()}", onDone);
    }

    public void Share(string text, Action<BaleShareResult> onDone = null)
    {
        onShared = onDone;
        if (!BaleBridge.ShareText(text))
            OnShared("copied");
    }

    public void OpenInvoice(string invoice, Action<BaleInvoiceStatus> onClosed)
    {
        if (!IsInBale || onInvoiceClosed != null)
        {
            onClosed?.Invoke(BaleInvoiceStatus.Failed);
            return;
        }

        onInvoiceClosed = onClosed ?? (_ => { });
        BaleBridge.OpenInvoice(invoice);
    }

    public void FlushSaves()
    {
        BaleBridge.FlushFiles();
    }

    private void ReportErrors()
    {
        if (!HasServer || !Config.sendErrors)
            return;

        BaleErrors errors = new BaleErrors(Server.SendError);
        errors.Report(BaleBridge.TakePageError(), "The page, before the game started");
        errors.Listen();
    }

    [Preserve]
    private void OnBackPressed(string unused)
    {
        BackPressed?.Invoke();
    }

    [Preserve]
    private void OnShared(string result)
    {
        Action<BaleShareResult> done = onShared;
        onShared = null;
        done?.Invoke(BaleRules.ParseShareResult(result));
    }

    [Preserve]
    private void OnInvoiceClosed(string status)
    {
        Action<BaleInvoiceStatus> closed = onInvoiceClosed;
        onInvoiceClosed = null;
        closed?.Invoke(BaleRules.ParseInvoiceStatus(status));
    }
}
