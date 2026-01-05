using System.Globalization;
using WarehouseSimulator.Models;

namespace WarehouseSimulator.IO;

/// <summary>
/// Reads warehouse data from TSV/CSV files
/// </summary>
public class DataReader
{
    /// <summary>
    /// Read SKUs from inventory file
    /// Format: id\tsku\tdiameter\twidth\tweight
    /// </summary>
    public static List<SKU> ReadInventory(string filePath)
    {
        var skus = new List<SKU>();
        var lines = File.ReadAllLines(filePath);

        // Skip header
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split('\t');
            if (parts.Length < 5)
                continue;

            try
            {
                var sku = new SKU
                {
                    Id = long.Parse(parts[0].Trim()),
                    SkuCode = parts[1].Trim(),
                    Diameter = double.Parse(parts[2].Trim(), CultureInfo.InvariantCulture),
                    Width = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture),
                    Weight = double.Parse(parts[4].Trim(), CultureInfo.InvariantCulture)
                };
                skus.Add(sku);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing inventory line {i}: {ex.Message}");
            }
        }

        return skus;
    }

    /// <summary>
    /// Read infeed items from file
    /// Format: id\tSku\tdiameter\twidth\tweight\tcreate_time
    /// </summary>
    public static List<(Item Item, DateTime CreateTime)> ReadInfeed(string filePath, Dictionary<string, SKU> skuCatalog)
    {
        var items = new List<(Item, DateTime)>();
        var lines = File.ReadAllLines(filePath);

        // Skip header
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split('\t');
            if (parts.Length < 6)
                continue;

            try
            {
                var id = long.Parse(parts[0].Trim());
                var skuCode = parts[1].Trim();
                var diameter = double.Parse(parts[2].Trim(), CultureInfo.InvariantCulture);
                var width = double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture);
                var weight = double.Parse(parts[4].Trim(), CultureInfo.InvariantCulture);
                var createTime = ParseDateTime(parts[5].Trim());

                // Get or create SKU
                SKU sku;
                if (!skuCatalog.TryGetValue(skuCode, out sku!))
                {
                    sku = new SKU(id, skuCode, diameter, width, weight);
                    skuCatalog[skuCode] = sku;
                }

                var item = new Item(id, sku, createTime);
                items.Add((item, createTime));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing infeed line {i}: {ex.Message}");
            }
        }

        return items.OrderBy(x => x.CreateTime).ToList();
    }

    /// <summary>
    /// Read orders from file
    /// Format: order_id\torder_line\tsku\tamount\tstart_time
    /// </summary>
    public static List<Order> ReadOrders(string filePath)
    {
        var orderDict = new Dictionary<string, Order>();
        var lines = File.ReadAllLines(filePath);

        // Skip header
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split('\t');
            if (parts.Length < 5)
                continue;

            try
            {
                var orderId = parts[0].Trim();
                var lineNumber = int.Parse(parts[1].Trim());
                var skuCode = parts[2].Trim();
                var amount = int.Parse(parts[3].Trim());
                var startTime = ParseDateTime(parts[4].Trim());

                // Get or create order
                if (!orderDict.TryGetValue(orderId, out var order))
                {
                    order = new Order(orderId, startTime);
                    orderDict[orderId] = order;
                }

                var orderLine = new OrderLine
                {
                    OrderId = orderId,
                    LineNumber = lineNumber,
                    SkuCode = skuCode,
                    Amount = amount,
                    StartTime = startTime
                };

                order.AddLine(orderLine);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing order line {i}: {ex.Message}");
            }
        }

        return orderDict.Values.OrderBy(o => o.StartTime).ToList();
    }

    /// <summary>
    /// Parse datetime in various formats
    /// </summary>
    private static DateTime ParseDateTime(string dateStr)
    {
        // Try common formats
        string[] formats = {
            "d.M.yyyy HH:mm",
            "d.M.yyyy H:mm",
            "dd.MM.yyyy HH:mm",
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "M/d/yyyy HH:mm",
            "M/d/yyyy H:mm"
        };

        foreach (var format in formats)
        {
            if (DateTime.TryParseExact(dateStr, format, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var result))
            {
                return result;
            }
        }

        // Fallback to default parsing
        return DateTime.Parse(dateStr);
    }

    /// <summary>
    /// Read initial warehouse state (placement of SKUs in channels)
    /// Format: handedness,x,y\tsku\tcount
    /// </summary>
    public static Dictionary<Coordinate, List<(string SkuCode, int Count)>> ReadInitialPlacement(string filePath)
    {
        var placements = new Dictionary<Coordinate, List<(string, int)>>();

        if (!File.Exists(filePath))
            return placements;

        var lines = File.ReadAllLines(filePath);

        // Skip header
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split('\t');
            if (parts.Length < 3)
                continue;

            try
            {
                var coord = Coordinate.Parse(parts[0].Trim());
                var skuCode = parts[1].Trim();
                var count = int.Parse(parts[2].Trim());

                if (!placements.ContainsKey(coord))
                    placements[coord] = new List<(string, int)>();

                placements[coord].Add((skuCode, count));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing placement line {i}: {ex.Message}");
            }
        }

        return placements;
    }
}
