using System;
using System.Collections.Generic;

public enum BaleImpact
{
    Light = 0,
    Medium = 1,
    Heavy = 2,
    Rigid = 3,
    Soft = 4,
}

public enum BaleNotice
{
    Success = 0,
    Warning = 1,
    Error = 2,
}

public enum BaleShareResult
{
    Failed = 0,
    Shared = 1,
    Copied = 2,
    Cancelled = 3,
}

public enum BaleInvoiceStatus
{
    Failed = 0,
    Paid = 1,
    Cancelled = 2,
    Pending = 3,
}

public enum BaleHapticKind
{
    Impact = 0,
    Notice = 1,
    Selection = 2,
}

[Serializable]
public class BaleUser
{
    public long id;
    public string first_name;
    public string username;
    public string photo_url;
}

[Serializable]
public class BaleProduct
{
    public string sku;
    public string title;
    public long price;
}

[Serializable]
public class BaleProductList
{
    public List<BaleProduct> products = new List<BaleProduct>();
}

[Serializable]
public class BaleInvoice
{
    public string orderId;
    public string invoice;
}

[Serializable]
public class BalePurchase
{
    public string sku;
    public string orderId;
}

[Serializable]
public class BalePurchaseList
{
    public List<BalePurchase> purchases = new List<BalePurchase>();
}

[Serializable]
public class BaleSession
{
    public int invited;
}

[Serializable]
public class BaleCloudSave
{
    public int revision;
    public string data;
}

[Serializable]
public class BaleRank
{
    public int rank;
    public long score;
}

[Serializable]
public class BaleLeaderboardRow
{
    public int rank;
    public string name;
    public long score;
    public bool isMe;
}

[Serializable]
public class BaleLeaderboard
{
    public List<BaleLeaderboardRow> top = new List<BaleLeaderboardRow>();
    public BaleRank me;
}

[Serializable]
public class BaleWeekly
{
    public List<BaleLeaderboardRow> top = new List<BaleLeaderboardRow>();
    public BaleRank me;
    public int secondsLeft;
}

[Serializable]
public class BaleWeeklyRequest
{
    public string board;
    public int amount;
    public string batch;
}

[Serializable]
public class BaleWeeklyPending
{
    public int amount;
    public int batchAmount;
    public string batch = "";
}

[Serializable]
public class BaleSaveText
{
    public string name;
    public string text;
}

[Serializable]
public class BaleSaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public List<BaleSaveText> parts = new List<BaleSaveText>();

    public string Get(string name)
    {
        return parts.Find(part => part.name == name)?.text ?? "";
    }
}

public class BaleText
{
    public BaleText(string key, string english, string persian)
    {
        Key = key;
        English = english;
        Persian = persian;
    }

    public string Key { get; }
    public string English { get; }
    public string Persian { get; }
}

public enum BaleWeeklyState
{
    Loading = 0,
    Ready = 1,
    Empty = 2,
    Failed = 3,
}

[Serializable]
public class BaleSkuRequest
{
    public string sku;
}

[Serializable]
public class BaleOrderRequest
{
    public string orderId;
}

[Serializable]
public class BaleScoreRequest
{
    public string board;
    public long score;
}

[Serializable]
public class BaleServerError
{
    public string error;
}

[Serializable]
public class BaleError
{
    public string message;
    public string stack;
    public string version;
    public string device;
}
