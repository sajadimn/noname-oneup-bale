using System;
using System.Collections.Generic;
using UnityEngine;

public class BaleSaves
{
    private readonly BaleSavePart[] parts;
    private readonly Func<BaleSaveData, bool> canUse;
    private readonly BaleCloudSync sync;

    public BaleSaves(IBaleCloud cloud, long playerId, BaleSavePart[] parts, Func<BaleSaveData, bool> canUse = null)
    {
        if (parts == null || parts.Length == 0)
            throw new ArgumentException("At least one part is needed", nameof(parts));

        this.parts = parts;
        this.canUse = canUse;
        sync = new BaleCloudSync(cloud, playerId, Pack);
    }

    public bool HasOtherSave => Other != null;

    public BaleSaveData Other => sync.HasConflict && TryUnpack(sync.OtherSave, out BaleSaveData data) ? data : null;

    public static BaleSaves InBale(BaleSavePart[] parts, Func<BaleSaveData, bool> canUse = null)
    {
        if (!BaleManager.IsInBale || !BaleManager.Instance.HasServer || BaleManager.Instance.User == null)
            return null;

        return new BaleSaves(BaleManager.Instance.Server, BaleManager.Instance.User.id, parts, canUse);
    }

    public void LoadNewer(Func<bool> isStillWanted, Action onDone)
    {
        bool hasLocalSave = !string.IsNullOrEmpty(parts[0].Read());
        sync.LoadNewer(hasLocalSave, save => isStillWanted() && TryWrite(save), onDone);
    }

    public void MarkChanged()
    {
        sync.MarkChanged();
    }

    public void Update(float time)
    {
        sync.Update(time);
    }

    public void Flush()
    {
        sync.Flush();
    }

    public void KeepThisDevice()
    {
        sync.KeepThisDevice();
    }

    public bool UseOther()
    {
        if (!sync.HasConflict || !TryWrite(sync.OtherSave))
            return false;

        sync.UseOther();
        return true;
    }

    public string Pack()
    {
        if (string.IsNullOrEmpty(parts[0].Read()))
            return null;

        BaleSaveData data = new BaleSaveData();
        foreach (BaleSavePart part in parts)
            data.parts.Add(new BaleSaveText { name = part.Name, text = part.Read() ?? "" });
        return JsonUtility.ToJson(data);
    }

    public bool TryUnpack(string save, out BaleSaveData data)
    {
        data = null;
        if (string.IsNullOrEmpty(save))
            return false;

        try
        {
            BaleSaveData parsed = JsonUtility.FromJson<BaleSaveData>(save);
            bool isReadable = parsed != null && parsed.version == BaleSaveData.CurrentVersion && !string.IsNullOrEmpty(parsed.Get(parts[0].Name));
            if (!isReadable || (canUse != null && !canUse(parsed)))
                return false;

            data = parsed;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private bool TryWrite(string save)
    {
        if (!TryUnpack(save, out BaleSaveData data))
            return false;

        foreach (BaleSavePart part in parts)
            part.Write(data.Get(part.Name));
        return true;
    }
}
