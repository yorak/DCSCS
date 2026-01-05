namespace WarehouseSimulator.Models;

/// <summary>
/// Represents a Stock Keeping Unit with physical properties
/// </summary>
public class SKU
{
    public long Id { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public double Diameter { get; set; } // in mm
    public double Width { get; set; } // in mm
    public double Weight { get; set; } // in grams

    public SKU() { }

    public SKU(long id, string skuCode, double diameter, double width, double weight)
    {
        Id = id;
        SkuCode = skuCode;
        Diameter = diameter;
        Width = width;
        Weight = weight;
    }

    public override string ToString() => $"SKU[{Id}:{SkuCode}, W:{Width}mm, Wt:{Weight}g]";
}

/// <summary>
/// Represents a physical item instance of a SKU
/// </summary>
public class Item
{
    public long Id { get; set; }
    public SKU Sku { get; set; } = null!;
    public DateTime CreateTime { get; set; }
    public DateTime? PickupTime { get; set; }

    public Item() { }

    public Item(long id, SKU sku, DateTime createTime)
    {
        Id = id;
        Sku = sku;
        CreateTime = createTime;
    }

    public override string ToString() => $"Item[{Id}, {Sku.SkuCode}]";
}
