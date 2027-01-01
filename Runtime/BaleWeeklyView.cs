using System;
using UnityEngine;
using UnityEngine.Events;

public class BaleWeeklyView : MonoBehaviour
{
    private const float SecondsBetweenReloads = 30f;

    [SerializeField] private GameObject list;
    [SerializeField] private GameObject message;
    [SerializeField] private BaleWeeklyRowView[] rows = Array.Empty<BaleWeeklyRowView>();
    [SerializeField] private UnityEvent<string> messageText = new UnityEvent<string>();
    [SerializeField] private UnityEvent<string> timeText = new UnityEvent<string>();

    private BaleWeeklyList weekly;
    private Func<string, string> getText;
    private Func<TimeSpan, string> getTime;
    private int shownSeconds = -1;
    private float nextReload;

    public int RowCount => rows.Length;
    public bool ShowsList => list.activeSelf;

    public void Setup(BaleWeeklyList weeklyList, Func<string, string> textOfKey, Func<TimeSpan, string> textOfTime = null)
    {
        StopListening();
        weekly = weeklyList;
        getText = textOfKey;
        getTime = textOfTime ?? BaleRules.GetTimeText;
        if (weekly == null)
            return;

        weekly.Changed += Refresh;
        Refresh();
    }

    public void Load()
    {
        if (weekly == null)
            return;

        nextReload = Time.unscaledTime + SecondsBetweenReloads;
        weekly.Load();
        Refresh();
    }

    public void Refresh()
    {
        if (weekly == null)
            return;

        bool isReady = weekly.State == BaleWeeklyState.Ready;
        list.SetActive(isReady);
        message.SetActive(!isReady);
        if (!isReady)
        {
            messageText.Invoke(getText(weekly.TextKey));
            return;
        }

        for (int i = 0; i < rows.Length; i++)
        {
            bool isUsed = i < weekly.Rows.Count;
            rows[i].gameObject.SetActive(isUsed);
            if (isUsed)
                rows[i].Show(weekly.Rows[i], GetName(weekly.Rows[i]), i);
        }

        ShowTime(true);
    }

    private void Update()
    {
        if (weekly == null || weekly.State != BaleWeeklyState.Ready)
            return;

        ShowTime(false);
        if (weekly.TimeLeft <= TimeSpan.Zero && Time.unscaledTime >= nextReload)
            Load();
    }

    private void OnDestroy()
    {
        StopListening();
    }

    private void ShowTime(bool always)
    {
        TimeSpan left = weekly.TimeLeft;
        int seconds = (int)Math.Ceiling(left.TotalSeconds);
        if (!always && seconds == shownSeconds)
            return;

        shownSeconds = seconds;
        timeText.Invoke(getText(BaleTexts.WeeklyEnds).Replace("{value}", getTime(left)));
    }

    private string GetName(BaleLeaderboardRow row)
    {
        if (row.isMe)
            return getText(BaleTexts.WeeklyYou);

        return string.IsNullOrEmpty(row.name) ? getText(BaleTexts.WeeklyPlayer) : row.name;
    }

    private void StopListening()
    {
        if (weekly != null)
            weekly.Changed -= Refresh;
    }
}
