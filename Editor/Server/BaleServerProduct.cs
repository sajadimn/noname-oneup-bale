using System;

[Serializable]
public class BaleServerProduct
{
    public string sku = "";
    public string title = "";
    public string description = "";
    public long priceInRials;

    public BaleServerProduct()
    {
    }

    public BaleServerProduct(string sku, string title, long priceInRials = 0)
    {
        this.sku = sku;
        this.title = title;
        this.priceInRials = priceInRials;
    }
}
