using System;

public class BaleSaveQuestion
{
    public delegate void Popup(string title, string message, string button, Action<bool> onAnswer);

    private readonly BaleSaves saves;
    private readonly Func<string, string> getText;
    private readonly Popup showPopup;
    private bool isAnswered;

    public BaleSaveQuestion(BaleSaves saves, Func<string, string> getText, Popup showPopup)
    {
        this.saves = saves;
        this.getText = getText;
        this.showPopup = showPopup;
    }

    public bool IsNeeded => !isAnswered && saves.HasOtherSave;

    public void Ask(Action onUseOther, Action onKeepThis, params (string name, string value)[] values)
    {
        if (!IsNeeded)
            return;

        string message = getText(BaleTexts.CloudMessage);
        foreach ((string name, string value) in values)
            message = message.Replace("{" + name + "}", value);

        showPopup(getText(BaleTexts.CloudTitle), message, getText(BaleTexts.CloudLoad), useOther =>
        {
            isAnswered = true;
            if (useOther)
                onUseOther();
            else
                AskToKeepThis(onKeepThis);
        });
    }

    private void AskToKeepThis(Action onKeepThis)
    {
        showPopup(getText(BaleTexts.CloudTitle), getText(BaleTexts.CloudKeepMessage), getText(BaleTexts.CloudKeep), keep =>
        {
            if (keep)
                onKeepThis();
        });
    }
}
