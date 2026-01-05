using Newtonsoft.Json;
using WarehouseSimulator.Models;

namespace WarehouseSimulator.Core;

/// <summary>
/// Loads warehouse configuration from JSON files
/// </summary>
public class ConfigLoader
{
    /// <summary>
    /// Load configuration from JSON file
    /// </summary>
    public static WarehouseConfig LoadFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonConvert.DeserializeObject<WarehouseConfig>(json) ?? new WarehouseConfig();
    }

    /// <summary>
    /// Save configuration to JSON file
    /// </summary>
    public static void SaveToFile(WarehouseConfig config, string filePath)
    {
        var json = JsonConvert.SerializeObject(config, Formatting.Indented);
        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// Create a default configuration file
    /// </summary>
    public static void CreateDefaultConfig(string filePath)
    {
        var config = new WarehouseConfig
        {
            LeftShelfMaxX = 20,
            LeftShelfMaxY = 10,
            RightShelfMaxX = 20,
            RightShelfMaxY = 10,
            ChannelDepth = 10,
            InfeedPickupLocation = new Coordinate(Handedness.Left, -2, 0),
            InfeedLength = 10.0,
            InfeedSpeed = 0.5,
            OutputLocations = new List<Coordinate>
            {
                new Coordinate(Handedness.Left, -2, 0),
                new Coordinate(Handedness.Left, -3, 0),
                new Coordinate(Handedness.Left, -4, 0)
            },
            ElevatorConfig = new ElevatorConfig
            {
                MaxSpeedX = 2.0,
                MaxSpeedY = 1.0,
                MaxSpeedZ = 0.5,
                AccelerationX = 1.0,
                AccelerationY = 0.8,
                AccelerationZ = 0.5,
                MaxCarryCapacity = 4,
                PickupTimePerItem = 2.0,
                DropoffTimePerItem = 2.0,
                WeightSpeedFactor = 0.0001,
                CellSize = 1.5
            },
            ElevatorStartPosition = new Coordinate(Handedness.Left, -2, 0)
        };

        SaveToFile(config, filePath);
    }
}
