using System;

public interface IBaleWeekly
{
    void AddWeekly(string board, int amount, string batch, Action<BaleRank> onDone = null, Action<string> onError = null);
    void GetWeekly(string board, int limit, Action<BaleWeekly> onDone, Action<string> onError = null);
}
