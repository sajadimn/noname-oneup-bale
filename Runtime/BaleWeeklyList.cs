using System;
using System.Collections.Generic;
using System.Linq;

public class BaleWeeklyList
{
    private readonly BaleWeeklyBoard board;
    private readonly int rowCount;
    private readonly Func<DateTime> utcNow;
    private readonly Func<char, bool> canDraw;

    private readonly List<BaleLeaderboardRow> rows = new List<BaleLeaderboardRow>();
    private DateTime endUtc;
    private int request;

    public BaleWeeklyList(IBaleWeekly server, string board, long playerId, int rowCount, Func<DateTime> utcNow = null, Func<char, bool> canDraw = null)
    {
        this.board = new BaleWeeklyBoard(server, board, playerId);
        this.rowCount = rowCount;
        this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        this.canDraw = canDraw ?? BaleRules.IsLatinOrPersian;
    }

    public event Action Changed;

    public BaleWeeklyState State { get; private set; }
    public IReadOnlyList<BaleLeaderboardRow> Rows => rows;

    public TimeSpan TimeLeft
    {
        get
        {
            TimeSpan left = endUtc - utcNow();
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public string TextKey
    {
        get
        {
            switch (State)
            {
                case BaleWeeklyState.Loading: return BaleTexts.WeeklyLoading;
                case BaleWeeklyState.Failed: return BaleTexts.WeeklyFailed;
                case BaleWeeklyState.Empty: return BaleTexts.WeeklyEmpty;
                default: return "";
            }
        }
    }

    public static BaleWeeklyList InBale(string board, int rowCount, Func<DateTime> utcNow = null, Func<char, bool> canDraw = null)
    {
        if (!BaleManager.IsInBale || !BaleManager.Instance.HasServer || BaleManager.Instance.User == null)
            return null;

        return new BaleWeeklyList(BaleManager.Instance.Server, board, BaleManager.Instance.User.id, rowCount, utcNow, canDraw);
    }

    public void Add(int amount)
    {
        board.Add(amount);
    }

    public void Update(float time)
    {
        board.Update(time);
    }

    public void Load()
    {
        int current = ++request;
        if (State == BaleWeeklyState.Failed)
            State = BaleWeeklyState.Loading;

        board.Load(rowCount, week =>
        {
            if (current != request)
                return;

            SetRows(week);
            endUtc = utcNow().AddSeconds(week.secondsLeft);
            State = rows.Count > 0 ? BaleWeeklyState.Ready : BaleWeeklyState.Empty;
            Changed?.Invoke();
        }, _ =>
        {
            if (current != request)
                return;

            rows.Clear();
            State = BaleWeeklyState.Failed;
            Changed?.Invoke();
        });
    }

    private void SetRows(BaleWeekly week)
    {
        rows.Clear();
        rows.AddRange(week.top.Take(rowCount));
        foreach (BaleLeaderboardRow row in rows)
            row.name = BaleRules.GetReadableName(row.name, canDraw);

        if (week.me == null || rows.Exists(row => row.isMe))
            return;

        if (rows.Count == rowCount)
            rows.RemoveAt(rowCount - 1);
        rows.Add(new BaleLeaderboardRow { rank = week.me.rank, score = week.me.score, name = "", isMe = true });
    }
}
