using System;
using UnityEngine;

public class BaleCloudSync
{
    public const string PlayerKey = "BaleCloudPlayer";
    public const string RevisionKey = "BaleCloudRevision";
    public const string ChangedKey = "BaleCloudChanged";

    private readonly IBaleCloud cloud;
    private readonly string playerId;
    private readonly Func<string> readSave;
    private readonly float secondsBetweenSaves;

    private BaleCloudSave other;
    private bool isSending;
    private bool flushWhenSent;
    private int changes;
    private float nextSaveTime;

    public BaleCloudSync(IBaleCloud cloud, long playerId, Func<string> readSave, float secondsBetweenSaves = 30f)
    {
        this.cloud = cloud;
        this.playerId = playerId.ToString();
        this.readSave = readSave;
        this.secondsBetweenSaves = secondsBetweenSaves;
    }

    public bool HasConflict => other != null;
    public string OtherSave => other?.data;

    private bool IsKnownPlayer => PlayerPrefs.GetString(PlayerKey, "") == playerId;
    private int Revision => IsKnownPlayer ? PlayerPrefs.GetInt(RevisionKey, 0) : 0;
    private bool IsChanged => PlayerPrefs.GetInt(ChangedKey, 0) == 1;

    public void LoadNewer(bool hasLocalSave, Func<string, bool> tryUse, Action onDone)
    {
        bool neverSynced = !PlayerPrefs.HasKey(PlayerKey);
        bool keepsLocal = hasLocalSave && (neverSynced || (IsKnownPlayer && IsChanged));
        cloud.LoadCloudSave(save =>
        {
            bool isNewer = !string.IsNullOrEmpty(save.data) && save.revision > Revision;
            if (isNewer && !keepsLocal && tryUse(save.data))
                Remember(save.revision, false);
            onDone?.Invoke();
        }, _ => onDone?.Invoke());
    }

    public void MarkChanged()
    {
        changes++;
        if (IsChanged)
            return;

        PlayerPrefs.SetInt(ChangedKey, 1);
        PlayerPrefs.Save();
    }

    public void Update(float time)
    {
        if (time < nextSaveTime || !IsChanged || isSending || HasConflict)
            return;

        nextSaveTime = time + secondsBetweenSaves;
        Flush();
    }

    public void Flush()
    {
        if (isSending)
        {
            flushWhenSent = true;
            return;
        }

        if (!IsChanged || HasConflict)
            return;

        string data = readSave();
        if (string.IsNullOrEmpty(data))
            return;

        isSending = true;
        int sentChanges = changes;
        cloud.WriteCloudSave(new BaleCloudSave { revision = Revision, data = data }, saved =>
        {
            Remember(saved.revision, changes != sentChanges);
            Finish();
        }, OnConflict, _ => Finish());
    }

    public void KeepThisDevice()
    {
        if (!HasConflict)
            return;

        Remember(other.revision, true);
        other = null;
        Flush();
    }

    public void UseOther()
    {
        if (!HasConflict)
            return;

        Remember(other.revision, false);
        other = null;
    }

    private void OnConflict(BaleCloudSave newer)
    {
        isSending = false;
        bool isServerBehind = string.IsNullOrEmpty(newer.data) || newer.revision < Revision;
        if (!isServerBehind)
        {
            flushWhenSent = false;
            other = newer;
            return;
        }

        Remember(newer.revision, true);
        nextSaveTime = 0f;
        flushWhenSent = false;
    }

    private void Finish()
    {
        isSending = false;
        if (!flushWhenSent)
            return;

        flushWhenSent = false;
        Flush();
    }

    private void Remember(int revision, bool changed)
    {
        PlayerPrefs.SetString(PlayerKey, playerId);
        PlayerPrefs.SetInt(RevisionKey, revision);
        PlayerPrefs.SetInt(ChangedKey, changed ? 1 : 0);
        PlayerPrefs.Save();
    }
}
