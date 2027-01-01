using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

public static class BaleServerFile
{
    private const string WinnersTag = "{winners}";

    public static List<string> FindProblems(BaleConfig config, BaleServerSettings settings)
    {
        List<string> problems = new List<string>();
        if (string.IsNullOrWhiteSpace(config.botUsername))
            problems.Add("The bot's username is empty. Enter it in OneUp/Bale/Config.");
        if (!Regex.IsMatch(config.gameId ?? "", "^[a-z0-9]+(-[a-z0-9]+)*$"))
            problems.Add("The game id must look like my-game: small letters, digits and dashes. Enter it in OneUp/Bale/Config.");
        if (!IsWebAddress(settings.webAddress))
            problems.Add("The web address must start with https://.");
        if (string.IsNullOrWhiteSpace(settings.startText) || string.IsNullOrWhiteSpace(settings.startButton))
            problems.Add("The /start reply needs a text and a button text.");

        if (!string.IsNullOrWhiteSpace(settings.weeklyBoard) && !string.IsNullOrWhiteSpace(settings.group))
        {
            if (!(settings.weeklyText ?? "").Contains(WinnersTag))
                problems.Add("The weekly post's text needs " + WinnersTag + ".");
            if (string.IsNullOrWhiteSpace(settings.weeklyLine) || string.IsNullOrWhiteSpace(settings.weeklyNoName))
                problems.Add("The weekly post needs a line and a word for players with no name.");
        }

        foreach (BaleServerProduct product in settings.products)
        {
            if (string.IsNullOrWhiteSpace(product.sku))
                problems.Add("A product has no store id.");
            else if (string.IsNullOrWhiteSpace(product.title))
                problems.Add(product.sku + " has no title.");
            if (product.priceInRials <= 0)
                problems.Add(product.sku + " has no price.");
        }

        foreach (IGrouping<string, BaleServerProduct> same in settings.products.GroupBy(x => x.sku).Where(x => x.Count() > 1))
            problems.Add(same.Key + " is in the list " + same.Count() + " times.");

        return problems;
    }

    public static string Create(BaleConfig config, BaleServerSettings settings)
    {
        string token = config.gameId.ToUpperInvariant().Replace('-', '_') + (settings.testBot ? "_TEST" : "");
        BaleJsonObject game = new BaleJsonObject { { "botToken", "env:" + token + "_BOT_TOKEN" } };
        if (settings.products.Count > 0)
            game.Add("providerToken", "env:" + token + "_WALLET_TOKEN");

        game.Add("start", new BaleJsonObject
        {
            { "text", settings.startText },
            { "button", settings.startButton },
            { "url", settings.webAddress }
        });
        if (!string.IsNullOrWhiteSpace(settings.linkName))
            game.Add("link", "https://ble.ir/" + config.botUsername.TrimStart('@') + "/" + settings.linkName);
        if (!string.IsNullOrWhiteSpace(settings.weeklyBoard))
            game.Add("weekly", CreateWeekly(settings));

        List<object> news = new[] { settings.channel, settings.group }.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => (object)GetChat(x)).ToList();
        if (news.Count > 0)
            game.Add("news", news);

        BaleJsonObject products = new BaleJsonObject();
        foreach (BaleServerProduct product in settings.products)
            products.Add(product.sku, CreateProduct(product));
        game.Add("products", products);

        return BaleJsonWriter.Write(new BaleJsonObject
        {
            { "database", "bale.db" },
            { "backups", "backups" },
            { "origins", new List<object> { new Uri(settings.webAddress).GetLeftPart(UriPartial.Authority) } },
            { "games", new BaleJsonObject { { config.gameId, game } } }
        });
    }

    private static BaleJsonObject CreateWeekly(BaleServerSettings settings)
    {
        BaleJsonObject weekly = new BaleJsonObject { { "board", settings.weeklyBoard } };
        if (string.IsNullOrWhiteSpace(settings.group))
            return weekly;

        weekly.Add("chat", GetChat(settings.group));
        weekly.Add("hour", (long)settings.weeklyHour);
        weekly.Add("winners", (long)settings.weeklyWinners);
        weekly.Add("text", settings.weeklyText);
        weekly.Add("line", settings.weeklyLine);
        weekly.Add("noName", settings.weeklyNoName);
        return weekly;
    }

    private static BaleJsonObject CreateProduct(BaleServerProduct product)
    {
        BaleJsonObject json = new BaleJsonObject { { "title", product.title } };
        if (!string.IsNullOrWhiteSpace(product.description))
            json.Add("description", product.description);
        json.Add("price", product.priceInRials);
        return json;
    }

    private static string GetChat(string username)
    {
        return "@" + username.Trim().TrimStart('@');
    }

    private static bool IsWebAddress(string text)
    {
        return Uri.TryCreate(text, UriKind.Absolute, out Uri address) && address.Scheme == Uri.UriSchemeHttps;
    }
}
