using System;

public class BaleGameSave
{
    public BaleSavePart[] Parts;
    public Func<BaleSaveData, bool> CanUse;
    public Func<BaleSaveData, (string name, string value)[]> Describe;
    public Func<string, string> GetText;
    public BaleSaveQuestion.Popup ShowPopup;
    public Func<bool> CanAsk;
    public Action Reload;
    public Action<BaleSaveData> KeepPaid;
}
