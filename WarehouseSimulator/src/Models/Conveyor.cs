namespace WarehouseSimulator.Models;

/// <summary>
/// Represents a conveyor belt with FIFO buffering
/// </summary>
public class Conveyor
{
    public Coordinate PickupLocation { get; set; }
    public double Length { get; set; } // in meters
    public double Speed { get; set; } // in m/s
    public double TravelTime => Length / Speed; // time for item to reach pickup

    private Queue<(Item Item, DateTime ArrivalTime)> _buffer = new Queue<(Item, DateTime)>();

    public int BufferCount => _buffer.Count;
    public bool HasItemsReady(DateTime currentTime) =>
        _buffer.Count > 0 && _buffer.Peek().ArrivalTime <= currentTime;

    public Conveyor(Coordinate pickupLocation, double length, double speed)
    {
        PickupLocation = pickupLocation;
        Length = length;
        Speed = speed;
    }

    /// <summary>
    /// Add an item to the conveyor at the specified time
    /// </summary>
    public void AddItem(Item item, DateTime currentTime)
    {
        var arrivalTime = currentTime.AddSeconds(TravelTime);
        _buffer.Enqueue((item, arrivalTime));
    }

    /// <summary>
    /// Get items that are ready to be picked up
    /// </summary>
    public List<Item> GetReadyItems(DateTime currentTime, int maxCount = int.MaxValue)
    {
        var items = new List<Item>();

        while (_buffer.Count > 0 &&
               _buffer.Peek().ArrivalTime <= currentTime &&
               items.Count < maxCount)
        {
            items.Add(_buffer.Dequeue().Item);
        }

        return items;
    }

    /// <summary>
    /// Peek at the next arrival time without removing
    /// </summary>
    public DateTime? GetNextArrivalTime()
    {
        return _buffer.Count > 0 ? _buffer.Peek().ArrivalTime : null;
    }

    /// <summary>
    /// Get all items currently on the conveyor (for state queries)
    /// </summary>
    public List<(Item Item, DateTime ArrivalTime)> GetAllItems()
    {
        return _buffer.ToList();
    }

    public override string ToString() =>
        $"Conveyor[{PickupLocation}, {BufferCount} items, {Length}m @ {Speed}m/s]";
}
