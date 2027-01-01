using System;
using System.Linq;

public static class BaleRules
{
    public const string InvitePrefix = "inv_";

    private const string LinkBase = "https://ble.ir/";

    public static string GetTimeText(TimeSpan time)
    {
        int seconds = Math.Max(0, (int)Math.Ceiling(time.TotalSeconds));
        return $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}";
    }

    public static string GetLink(string botUsername, string startParam)
    {
        string bot = (botUsername ?? "").Trim().TrimStart('@');
        if (bot.Length == 0)
            return "";

        return string.IsNullOrEmpty(startParam)
            ? LinkBase + bot
            : $"{LinkBase}{bot}?startapp={Uri.EscapeDataString(startParam)}";
    }

    public static string GetInviteParam(long userId)
    {
        return userId > 0 ? InvitePrefix + userId : "";
    }

    public static long GetInviter(string startParam)
    {
        if (string.IsNullOrEmpty(startParam) || !startParam.StartsWith(InvitePrefix, StringComparison.Ordinal))
            return 0;

        return long.TryParse(startParam.Substring(InvitePrefix.Length), out long id) && id > 0 ? id : 0;
    }

    public static bool IsLatinOrPersian(char letter)
    {
        bool isLatin = letter >= ' ' && letter < '\u0180' && !char.IsControl(letter);
        bool isPersian = letter >= '\u0600' && letter <= '\u06FF' && char.IsLetterOrDigit(letter);
        return isLatin || isPersian || letter == '\u200c';
    }

    public static string GetReadableName(string name, Func<char, bool> canDraw)
    {
        string readable = new string((name ?? "").Where(canDraw).ToArray()).Trim();
        return readable.Any(char.IsLetterOrDigit) ? readable : "";
    }

    public static BaleInvoiceStatus ParseInvoiceStatus(string status)
    {
        switch (status)
        {
            case "paid":
                return BaleInvoiceStatus.Paid;
            case "cancelled":
                return BaleInvoiceStatus.Cancelled;
            case "pending":
                return BaleInvoiceStatus.Pending;
            default:
                return BaleInvoiceStatus.Failed;
        }
    }

    public static BaleShareResult ParseShareResult(string result)
    {
        switch (result)
        {
            case "shared":
                return BaleShareResult.Shared;
            case "copied":
                return BaleShareResult.Copied;
            case "cancelled":
                return BaleShareResult.Cancelled;
            default:
                return BaleShareResult.Failed;
        }
    }

    public static string GetServerUrl(string serverUrl, string gameId, string action)
    {
        return $"{serverUrl.Trim().TrimEnd('/')}/v1/{Uri.EscapeDataString(gameId.Trim())}/{action}";
    }
}
