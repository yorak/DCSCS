namespace WarehouseSimulator.Models;

/// <summary>
/// Represents an order line item
/// </summary>
public class OrderLine
{
    public string OrderId { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public int Amount { get; set; }
    public DateTime StartTime { get; set; }
    public Coordinate? DropoffLocation { get; set; } // Optional specific dropoff point

    public int PickedAmount { get; set; } = 0;
    public bool IsComplete => PickedAmount >= Amount;
    public int RemainingAmount => Amount - PickedAmount;

    public override string ToString() =>
        $"OrderLine[{OrderId}:{LineNumber}, {SkuCode} x{Amount}, Start:{StartTime:HH:mm:ss}]";
}

/// <summary>
/// Represents a complete order with multiple lines
/// </summary>
public class Order
{
    public string OrderId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public List<OrderLine> Lines { get; set; } = new List<OrderLine>();
    public DateTime? CompletionTime { get; set; }

    public bool IsComplete => Lines.All(l => l.IsComplete);
    public int TotalItems => Lines.Sum(l => l.Amount);
    public int PickedItems => Lines.Sum(l => l.PickedAmount);

    public Order() { }

    public Order(string orderId, DateTime startTime)
    {
        OrderId = orderId;
        StartTime = startTime;
    }

    public void AddLine(OrderLine line)
    {
        Lines.Add(line);
    }

    public override string ToString() =>
        $"Order[{OrderId}, {Lines.Count} lines, {PickedItems}/{TotalItems} items]";
}
