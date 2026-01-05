namespace WarehouseSimulator.Models;

/// <summary>
/// Represents a deep channel storage location (FILO - First In, Last Out)
/// </summary>
public class Channel
{
    public Coordinate Location { get; set; }
    public int MaxDepth { get; set; }
    public Stack<Item> Items { get; set; } = new Stack<Item>();

    public int CurrentDepth => Items.Count;
    public int AvailableSpace => MaxDepth - CurrentDepth;
    public bool IsFull => CurrentDepth >= MaxDepth;
    public bool IsEmpty => CurrentDepth == 0;

    public Channel(Coordinate location, int maxDepth)
    {
        Location = location;
        MaxDepth = maxDepth;
    }

    /// <summary>
    /// Push items into the channel (FILO)
    /// </summary>
    public bool TryPush(Item item)
    {
        if (IsFull)
            return false;

        Items.Push(item);
        return true;
    }

    /// <summary>
    /// Push multiple items
    /// </summary>
    public bool TryPushMultiple(IEnumerable<Item> items)
    {
        var itemList = items.ToList();
        if (itemList.Count > AvailableSpace)
            return false;

        foreach (var item in itemList)
            Items.Push(item);

        return true;
    }

    /// <summary>
    /// Pop items from the channel (FILO)
    /// </summary>
    public List<Item> Pop(int count)
    {
        count = Math.Min(count, CurrentDepth);
        var result = new List<Item>(count);

        for (int i = 0; i < count; i++)
            result.Add(Items.Pop());

        return result;
    }

    /// <summary>
    /// Peek at items without removing them
    /// </summary>
    public List<Item> Peek(int count)
    {
        count = Math.Min(count, CurrentDepth);
        return Items.Take(count).ToList();
    }

    /// <summary>
    /// Get items of a specific SKU (for inventory queries)
    /// </summary>
    public int GetSkuCount(string skuCode)
    {
        return Items.Count(i => i.Sku.SkuCode == skuCode);
    }

    public override string ToString() => $"Channel[{Location}, {CurrentDepth}/{MaxDepth}]";
}
