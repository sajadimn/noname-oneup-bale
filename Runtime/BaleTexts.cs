public static class BaleTexts
{
    public const string CloudTitle = "CLOUD_TITLE";
    public const string CloudMessage = "CLOUD_MESSAGE";
    public const string CloudLoad = "CLOUD_LOAD";
    public const string CloudKeepMessage = "CLOUD_KEEP_MESSAGE";
    public const string CloudKeep = "CLOUD_KEEP";
    public const string WeeklyLoading = "WEEKLY_LOADING";
    public const string WeeklyFailed = "WEEKLY_FAILED";
    public const string WeeklyEmpty = "WEEKLY_EMPTY";
    public const string WeeklyPlayer = "WEEKLY_PLAYER";
    public const string WeeklyYou = "WEEKLY_YOU";
    public const string WeeklyEnds = "WEEKLY_ENDS";

    public static readonly BaleText[] All =
    {
        new BaleText(CloudTitle, "Two saved games", "دو بازی ذخیره\u200cشده"),
        new BaleText(CloudMessage,
            "Other device: {otherCoins} coins at level {otherLevel}\nThis device: {coins} coins at level {level}\nLoad the other one?",
            "دستگاه دیگه: {otherCoins} سکه در سطح {otherLevel}\nاین دستگاه: {coins} سکه در سطح {level}\nبازی دستگاه دیگه رو بیاریم؟"),
        new BaleText(CloudLoad, "Load", "بیار"),
        new BaleText(CloudKeepMessage, "Keep this device's game? The other one will be replaced.", "بازی همین دستگاه بمونه؟ بازی دستگاه دیگه پاک می\u200cشه."),
        new BaleText(CloudKeep, "Keep", "بمونه"),
        new BaleText(WeeklyLoading, "Loading", "یه لحظه صبر کن"),
        new BaleText(WeeklyFailed, "Couldn't load the players.\nCheck your internet.", "لیست بازیکن\u200cها نیومد.\nاینترنتت رو چک کن."),
        new BaleText(WeeklyEmpty, "Nobody has played this week yet.\nPlay and be the first!", "این هفته هنوز کسی بازی نکرده.\nبازی کن و اولین نفر باش!"),
        new BaleText(WeeklyPlayer, "Player", "بازیکن"),
        new BaleText(WeeklyYou, "You", "تو"),
        new BaleText(WeeklyEnds, "Ends in {value}", "زمان باقی\u200cمونده: {value}")
    };
}
