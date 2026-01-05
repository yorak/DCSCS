using WarehouseSimulator.Models;

namespace WarehouseSimulator.Core;

/// <summary>
/// Configuration for warehouse layout
/// </summary>
public class WarehouseConfig
{
    // Shelf dimensions
    public int LeftShelfMaxX { get; set; } = 20;
    public int LeftShelfMaxY { get; set; } = 10;
    public int RightShelfMaxX { get; set; } = 20;
    public int RightShelfMaxY { get; set; } = 10;
    public int ChannelDepth { get; set; } = 10;

    // Conveyor settings
    public Coordinate InfeedPickupLocation { get; set; } = new(Handedness.Left, -2, 0);
    public double InfeedLength { get; set; } = 10.0; // meters
    public double InfeedSpeed { get; set; } = 0.5; // m/s

    public List<Coordinate> OutputLocations { get; set; } = new()
    {
        new(Handedness.Left, -2, 0)
    };

    // Elevator configuration
    public ElevatorConfig ElevatorConfig { get; set; } = new ElevatorConfig();
    public Coordinate ElevatorStartPosition { get; set; } = new(Handedness.Left, -2, 0);
}

/// <summary>
/// Represents the complete warehouse with shelves, elevator, and conveyors
/// </summary>
public class Warehouse
{
    public WarehouseConfig Config { get; private set; }
    public Dictionary<Coordinate, Channel> Channels { get; private set; }
    public Elevator Elevator { get; private set; }
    public Conveyor InfeedConveyor { get; private set; }
    public Dictionary<string, SKU> SkuCatalog { get; private set; }

    public Warehouse(WarehouseConfig config)
    {
        Config = config;
        Channels = new Dictionary<Coordinate, Channel>();
        SkuCatalog = new Dictionary<string, SKU>();

        // Initialize channels for both shelves
        InitializeChannels();

        // Initialize elevator
        Elevator = new Elevator(config.ElevatorConfig, config.ElevatorStartPosition);

        // Initialize infeed conveyor
        InfeedConveyor = new Conveyor(
            config.InfeedPickupLocation,
            config.InfeedLength,
            config.InfeedSpeed
        );
    }

    private void InitializeChannels()
    {
        // Left shelf
        for (int x = 0; x < Config.LeftShelfMaxX; x++)
        {
            for (int y = 0; y < Config.LeftShelfMaxY; y++)
            {
                var coord = new Coordinate(Handedness.Left, x, y);
                Channels[coord] = new Channel(coord, Config.ChannelDepth);
            }
        }

        // Right shelf
        for (int x = 0; x < Config.RightShelfMaxX; x++)
        {
            for (int y = 0; y < Config.RightShelfMaxY; y++)
            {
                var coord = new Coordinate(Handedness.Right, x, y);
                Channels[coord] = new Channel(coord, Config.ChannelDepth);
            }
        }
    }

    /// <summary>
    /// Register a SKU in the catalog
    /// </summary>
    public void RegisterSKU(SKU sku)
    {
        SkuCatalog[sku.SkuCode] = sku;
    }

    /// <summary>
    /// Get a channel at the specified coordinate
    /// </summary>
    public Channel? GetChannel(Coordinate coord)
    {
        return Channels.TryGetValue(coord, out var channel) ? channel : null;
    }

    /// <summary>
    /// Find all channels containing a specific SKU
    /// </summary>
    public List<(Coordinate Location, int Count)> FindSKU(string skuCode)
    {
        var results = new List<(Coordinate, int)>();

        foreach (var (coord, channel) in Channels)
        {
            int count = channel.GetSkuCount(skuCode);
            if (count > 0)
                results.Add((coord, count));
        }

        return results.OrderBy(r => r.Location.Y).ThenBy(r => r.Location.X).ToList();
    }

    /// <summary>
    /// Find the nearest channel with a specific SKU
    /// </summary>
    public (Coordinate Location, int Count)? FindNearestSKU(string skuCode, Coordinate from)
    {
        var locations = FindSKU(skuCode);
        if (locations.Count == 0)
            return null;

        return locations
            .OrderBy(l => l.Location.DistanceTo(from))
            .First();
    }

    /// <summary>
    /// Find an empty or partially filled channel for storage
    /// </summary>
    public Coordinate? FindStorageLocation(Coordinate preferredNear, int requiredSpace = 1)
    {
        return Channels
            .Where(c => c.Value.AvailableSpace >= requiredSpace)
            .OrderBy(c => c.Key.DistanceTo(preferredNear))
            .Select(c => (Coordinate?)c.Key)
            .FirstOrDefault();
    }

    /// <summary>
    /// Get inventory snapshot
    /// </summary>
    public Dictionary<string, int> GetInventory()
    {
        var inventory = new Dictionary<string, int>();

        foreach (var channel in Channels.Values)
        {
            foreach (var item in channel.Items)
            {
                if (!inventory.ContainsKey(item.Sku.SkuCode))
                    inventory[item.Sku.SkuCode] = 0;
                inventory[item.Sku.SkuCode]++;
            }
        }

        return inventory;
    }

    /// <summary>
    /// Get warehouse state for API queries
    /// </summary>
    public WarehouseState GetState()
    {
        return new WarehouseState
        {
            Inventory = GetInventory(),
            ChannelStates = Channels.Select(c => new ChannelState
            {
                Location = c.Key,
                Occupancy = c.Value.CurrentDepth,
                MaxDepth = c.Value.MaxDepth,
                Items = c.Value.Items.Select(i => new ItemState
                {
                    SkuCode = i.Sku.SkuCode,
                    ItemId = i.Id
                }).ToList()
            }).ToList(),
            ElevatorState = new ElevatorStateInfo
            {
                Position = Elevator.CurrentPosition,
                State = Elevator.State.ToString(),
                CarriedItems = Elevator.CarriedItems.Count,
                Capacity = Elevator.Config.MaxCarryCapacity
            }
        };
    }
}

/// <summary>
/// Snapshot of warehouse state for API queries
/// </summary>
public class WarehouseState
{
    public Dictionary<string, int> Inventory { get; set; } = new();
    public List<ChannelState> ChannelStates { get; set; } = new();
    public ElevatorStateInfo ElevatorState { get; set; } = new();
}

public class ChannelState
{
    public Coordinate Location { get; set; }
    public int Occupancy { get; set; }
    public int MaxDepth { get; set; }
    public List<ItemState> Items { get; set; } = new();
}

public class ItemState
{
    public string SkuCode { get; set; } = string.Empty;
    public long ItemId { get; set; }
}

public class ElevatorStateInfo
{
    public Coordinate Position { get; set; }
    public string State { get; set; } = string.Empty;
    public int CarriedItems { get; set; }
    public int Capacity { get; set; }
}
