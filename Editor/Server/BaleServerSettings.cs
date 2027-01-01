using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BaleServerSettings : ScriptableObject
{
    public static Func<IEnumerable<BaleServerProduct>> GameProducts;

    public string filePath = "Docs/Bale/server-config.json";
    public bool testBot = true;
    public string webAddress = "";
    public string uploadTo = "";
    public string startText = "";
    public string startButton = "";
    public string linkName = "play";
    public string channel = "";
    public string group = "";

    public string weeklyBoard = "";
    [Range(0, 23)] public int weeklyHour = 10;
    [Min(1)] public int weeklyWinners = 3;
    [TextArea(2, 6)] public string weeklyText = "";
    public string weeklyLine = "{place}. {name}: {score}";
    public string weeklyNoName = "";

    public List<BaleServerProduct> products = new List<BaleServerProduct>();

    [HideInInspector] public BaleTarget other = new BaleTarget();

    public List<string> AddMissing(IEnumerable<BaleServerProduct> gameProducts)
    {
        List<string> added = new List<string>();
        foreach (BaleServerProduct product in gameProducts)
        {
            if (string.IsNullOrWhiteSpace(product?.sku) || products.Any(x => x.sku == product.sku))
                continue;

            products.Add(new BaleServerProduct(product.sku, product.title, product.priceInRials) { description = product.description });
            added.Add(product.sku);
        }

        return added;
    }

    public List<string> GetUnknown(IEnumerable<BaleServerProduct> gameProducts)
    {
        HashSet<string> known = new HashSet<string>(gameProducts.Select(x => x.sku));
        return products.Select(x => x.sku).Where(x => !known.Contains(x)).ToList();
    }
}
