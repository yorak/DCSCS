namespace WarehouseSimulator.Models;

/// <summary>
/// Represents elevator state
/// </summary>
public enum ElevatorState
{
    Idle,
    MovingToPickup,
    PickingUp,
    MovingToDropoff,
    DroppingOff,
    MovingToChannel,
    PushingToChannel,
    FetchingFromChannel
}

/// <summary>
/// Configuration for elevator physics
/// </summary>
public class ElevatorConfig
{
    public double MaxSpeedX { get; set; } = 2.0; // m/s horizontal travel
    public double MaxSpeedY { get; set; } = 1.0; // m/s vertical elevation
    public double MaxSpeedZ { get; set; } = 0.5; // m/s channel push/fetch
    public double AccelerationX { get; set; } = 1.0; // m/s²
    public double AccelerationY { get; set; } = 0.8; // m/s²
    public double AccelerationZ { get; set; } = 0.5; // m/s²
    public int MaxCarryCapacity { get; set; } = 4; // items
    public double PickupTimePerItem { get; set; } = 2.0; // seconds
    public double DropoffTimePerItem { get; set; } = 2.0; // seconds
    public double WeightSpeedFactor { get; set; } = 0.0001; // speed reduction per gram
    public double CellSize { get; set; } = 1.5; // meters per coordinate unit
}

/// <summary>
/// Represents the elevator/crane that moves items
/// </summary>
public class Elevator
{
    public ElevatorConfig Config { get; set; }
    public Coordinate CurrentPosition { get; set; }
    public ElevatorState State { get; set; } = ElevatorState.Idle;
    public List<Item> CarriedItems { get; set; } = new List<Item>();

    public int AvailableCapacity => Config.MaxCarryCapacity - CarriedItems.Count;
    public bool IsAtCapacity => CarriedItems.Count >= Config.MaxCarryCapacity;
    public double CurrentLoad => CarriedItems.Sum(i => i.Sku.Weight);

    public Elevator(ElevatorConfig config, Coordinate startPosition)
    {
        Config = config;
        CurrentPosition = startPosition;
    }

    /// <summary>
    /// Calculate movement time with acceleration/deceleration
    /// Uses trapezoidal velocity profile: accelerate, cruise, decelerate
    /// </summary>
    public double CalculateMovementTime(Coordinate from, Coordinate to)
    {
        // Adjust speed based on current load
        double loadFactor = 1.0 - (CurrentLoad * Config.WeightSpeedFactor);
        loadFactor = Math.Max(0.5, Math.Min(1.0, loadFactor)); // Clamp between 50% and 100%

        double maxSpeedX = Config.MaxSpeedX * loadFactor;
        double maxSpeedY = Config.MaxSpeedY * loadFactor;

        // Calculate distances in meters
        double distanceX = Math.Abs(to.X - from.X) * Config.CellSize;
        double distanceY = Math.Abs(to.Y - from.Y) * Config.CellSize;

        // Add penalty for changing handedness
        if (from.Handedness != to.Handedness)
            distanceX += 2.0 * Config.CellSize;

        // Calculate time for each axis using trapezoidal motion profile
        double timeX = CalculateAxisTime(distanceX, maxSpeedX, Config.AccelerationX);
        double timeY = CalculateAxisTime(distanceY, maxSpeedY, Config.AccelerationY);

        // Elevator moves in both axes simultaneously, so use the maximum
        return Math.Max(timeX, timeY);
    }

    /// <summary>
    /// Calculate movement time for a single axis with acceleration
    /// </summary>
    private double CalculateAxisTime(double distance, double maxSpeed, double acceleration)
    {
        if (distance <= 0)
            return 0;

        // Time to reach max speed
        double accelTime = maxSpeed / acceleration;
        double accelDistance = 0.5 * acceleration * accelTime * accelTime;

        // Check if we reach max speed
        if (2 * accelDistance <= distance)
        {
            // Trapezoidal profile: accelerate, cruise, decelerate
            double cruiseDistance = distance - 2 * accelDistance;
            double cruiseTime = cruiseDistance / maxSpeed;
            return 2 * accelTime + cruiseTime;
        }
        else
        {
            // Triangular profile: accelerate then decelerate (never reach max speed)
            // d = 0.5 * a * t² + 0.5 * a * t² = a * t²
            double peakTime = Math.Sqrt(distance / acceleration);
            return 2 * peakTime;
        }
    }

    /// <summary>
    /// Calculate time to push/fetch items from channel
    /// </summary>
    public double CalculateChannelTime(int itemCount, double channelDepth)
    {
        // Distance is proportional to depth (items already in channel)
        double distance = channelDepth * 0.3; // assume 30cm per item depth

        // Time to move in/out of channel
        double travelTime = CalculateAxisTime(distance, Config.MaxSpeedZ, Config.AccelerationZ);

        // Time per item for mechanical operations
        double itemTime = itemCount * Config.PickupTimePerItem;

        return travelTime + itemTime;
    }

    /// <summary>
    /// Calculate time to pickup items from conveyor
    /// </summary>
    public double CalculatePickupTime(int itemCount)
    {
        return itemCount * Config.PickupTimePerItem;
    }

    /// <summary>
    /// Calculate time to dropoff items to conveyor/order point
    /// </summary>
    public double CalculateDropoffTime(int itemCount)
    {
        return itemCount * Config.DropoffTimePerItem;
    }

    /// <summary>
    /// Load items onto elevator
    /// </summary>
    public bool TryLoadItems(List<Item> items)
    {
        if (items.Count > AvailableCapacity)
            return false;

        CarriedItems.AddRange(items);
        return true;
    }

    /// <summary>
    /// Unload items from elevator
    /// </summary>
    public List<Item> UnloadItems(int count = int.MaxValue)
    {
        count = Math.Min(count, CarriedItems.Count);
        var items = CarriedItems.Take(count).ToList();
        CarriedItems.RemoveRange(0, count);
        return items;
    }

    /// <summary>
    /// Unload all items
    /// </summary>
    public List<Item> UnloadAll()
    {
        var items = new List<Item>(CarriedItems);
        CarriedItems.Clear();
        return items;
    }

    public override string ToString() =>
        $"Elevator[{CurrentPosition}, {State}, Carrying:{CarriedItems.Count}/{Config.MaxCarryCapacity}]";
}
