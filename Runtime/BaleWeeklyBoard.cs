using System;
using UnityEngine;

public class BaleWeeklyBoard
{
    public const string SaveKey = "BaleWeekly";

    private const int MaxAmount = 5000;

    private readonly IBaleWeekly server;
    private readonly string board;
    private readonly float secondsBetweenSends;
    private readonly string saveKey;
    private readonly BaleWeeklyPending pending;

    private bool isSending;
    private float nextSendTime;
    private Action onSent;

    public BaleWeeklyBoard(IBaleWeekly server, string board, long playerId, float secondsBetweenSends = 20f)
    {
        this.server = server;
        this.board = board;
        this.secondsBetweenSends = secondsBetweenSends;
        saveKey = $"{SaveKey}_{board}_{playerId}";
        pending = JsonUtility.FromJson<BaleWeeklyPending>(PlayerPrefs.GetString(saveKey, "")) ?? new BaleWeeklyPending();
    }

    private bool HasPending => pending.batchAmount > 0 || pending.amount > 0;

    public void Add(int amount)
    {
        if (amount <= 0)
            return;

        pending.amount += amount;
        Save();
    }

    public void Update(float time)
    {
        if (time < nextSendTime || isSending || !HasPending)
            return;

        nextSendTime = time + secondsBetweenSends;
        Send();
    }

    public void Load(int limit, Action<BaleWeekly> onDone, Action<string> onError = null)
    {
        Action load = () => server.GetWeekly(board, limit, onDone, onError);
        if (!HasPending)
        {
            load();
            return;
        }

        onSent += load;
        if (!isSending)
            Send();
    }

    private void Send()
    {
        if (pending.batchAmount <= 0)
        {
            pending.batchAmount = Mathf.Min(pending.amount, MaxAmount);
            pending.amount -= pending.batchAmount;
            pending.batch = Guid.NewGuid().ToString("N");
            Save();
        }

        isSending = true;
        server.AddWeekly(board, pending.batchAmount, pending.batch, _ =>
        {
            pending.batchAmount = 0;
            Save();
            Finish();
        }, _ => Finish());
    }

    private void Finish()
    {
        isSending = false;
        Action waiting = onSent;
        onSent = null;
        waiting?.Invoke();
    }

    private void Save()
    {
        PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(pending));
        PlayerPrefs.Save();
    }
}
