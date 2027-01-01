using System;

public interface IBaleCloud
{
    void LoadCloudSave(Action<BaleCloudSave> onDone, Action<string> onError = null);
    void WriteCloudSave(BaleCloudSave save, Action<BaleCloudSave> onDone, Action<BaleCloudSave> onConflict, Action<string> onError = null);
}
