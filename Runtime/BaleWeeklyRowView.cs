using System;
using UnityEngine;
using UnityEngine.Events;

public class BaleWeeklyRowView : MonoBehaviour
{
    [SerializeField] private UnityEvent<string> placeText = new UnityEvent<string>();
    [SerializeField] private UnityEvent<string> nameText = new UnityEvent<string>();
    [SerializeField] private UnityEvent<string> scoreText = new UnityEvent<string>();
    [SerializeField] private GameObject[] onlyForMe = Array.Empty<GameObject>();
    [SerializeField] private GameObject[] onlyForOthers = Array.Empty<GameObject>();

    public virtual void Show(BaleLeaderboardRow row, string playerName, int index)
    {
        placeText.Invoke(row.rank.ToString());
        nameText.Invoke(playerName);
        scoreText.Invoke(row.score.ToString());
        foreach (GameObject item in onlyForMe)
            item.SetActive(row.isMe);
        foreach (GameObject item in onlyForOthers)
            item.SetActive(!row.isMe);
    }
}
