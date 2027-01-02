using System;
using System.Collections.Generic;
using UnityEngine;

public class BaleGameSaver
{
    public const string SeenKey = "BaleGameSaveSeen";

    private const float MaxLoadSeconds = 6f;
    private const float SecondsBetweenLooks = 5f;

    private readonly BaleGameSave game;
    private readonly BaleSaves saves;
    private readonly BaleSaveQuestion question;

    private bool isAsked;
    private float loadEnd;
    private float nextLook;

    public BaleGameSaver(IBaleCloud cloud, long playerId, BaleGameSave game)
    {
        if (game.GetText == null || game.ShowPopup == null || game.Reload == null)
            throw new ArgumentException("GetText, ShowPopup and Reload are needed", nameof(game));

        this.game = game;
        saves = new BaleSaves(cloud, playerId, game.Parts, game.CanUse);
        question = new BaleSaveQuestion(saves, game.GetText, game.ShowPopup);
    }

    public bool IsLoading { get; private set; }

    public void Load(float time)
    {
        IsLoading = true;
        loadEnd = time + MaxLoadSeconds;
        string before = saves.Pack();
        saves.LoadNewer(() => IsLoading, () =>
        {
            if (IsLoading && saves.Pack() != before)
                MarkSeen();
            IsLoading = false;
        });
    }

    public void Update(float time)
    {
        if (IsLoading)
        {
            IsLoading = time < loadEnd;
            return;
        }

        if (time >= nextLook)
        {
            nextLook = time + SecondsBetweenLooks;
            FindChanges();
        }

        saves.Update(time);
        if (!isAsked && question.IsNeeded && (game.CanAsk == null || game.CanAsk()))
            Ask();
    }

    public void SendNow()
    {
        if (IsLoading)
            return;

        FindChanges();
        saves.Flush();
    }

    private void Ask()
    {
        isAsked = true;
        List<(string name, string value)> values = new List<(string name, string value)>();
        foreach ((string name, string value) in Describe(saves.Other))
            values.Add(("other" + char.ToUpperInvariant(name[0]) + name.Substring(1), value));
        values.AddRange(Describe(ReadCurrent()));
        question.Ask(UseOther, KeepThisDevice, values.ToArray());
    }

    private void UseOther()
    {
        BaleSaveData current = ReadCurrent();
        if (!saves.UseOther())
            return;

        MarkSeen();
        game.Reload();
        if (current != null)
            game.KeepPaid?.Invoke(current);
    }

    private void KeepThisDevice()
    {
        BaleSaveData other = saves.Other;
        if (other != null)
            game.KeepPaid?.Invoke(other);
        MarkSeen();
        saves.KeepThisDevice();
    }

    private BaleSaveData ReadCurrent()
    {
        return saves.TryUnpack(saves.Pack(), out BaleSaveData data) ? data : null;
    }

    private (string name, string value)[] Describe(BaleSaveData data)
    {
        return data == null || game.Describe == null ? Array.Empty<(string name, string value)>() : game.Describe(data);
    }

    private void FindChanges()
    {
        string save = saves.Pack();
        if (string.IsNullOrEmpty(save) || GetMark(save) == PlayerPrefs.GetString(SeenKey, ""))
            return;

        MarkSeen();
        saves.MarkChanged();
    }

    private void MarkSeen()
    {
        PlayerPrefs.SetString(SeenKey, GetMark(saves.Pack()));
        PlayerPrefs.Save();
    }

    private static string GetMark(string save)
    {
        return string.IsNullOrEmpty(save) ? "" : Hash128.Compute(save).ToString();
    }
}
