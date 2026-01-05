using System;
using WarehouseSimulator.Core;
using WarehouseSimulator.Simulation;
using WarehouseSimulator.IO;
using WarehouseSimulator.API;

namespace WarehouseSimulator;

/// <summary>
/// Main entry point for the warehouse simulator
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== Deep Channel Warehouse Simulator ===");
        Console.WriteLine();

        if (args.Length > 0 && args[0] == "--help")
        {
            PrintHelp();
            return;
        }

        // Example usage
        RunExample();
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  WarehouseSimulator [options]");
        Console.WriteLine();
        Console.WriteLine("This is a C# library for warehouse simulation.");
        Console.WriteLine("Primary usage is through the Python API wrapper.");
        Console.WriteLine();
        Console.WriteLine("For C# usage:");
        Console.WriteLine("  1. Create a Warehouse instance");
        Console.WriteLine("  2. Create a SimulationEngine");
        Console.WriteLine("  3. Schedule infeed items and orders");
        Console.WriteLine("  4. Run the simulation");
        Console.WriteLine();
        Console.WriteLine("For Python usage:");
        Console.WriteLine("  See python/example_usage.py");
    }

    static void RunExample()
    {
        try
        {
            Console.WriteLine("Initializing warehouse...");

            // Create warehouse configuration
            var config = new WarehouseConfig
            {
                LeftShelfMaxX = 10,
                LeftShelfMaxY = 5,
                RightShelfMaxX = 10,
                RightShelfMaxY = 5,
                ChannelDepth = 8
            };

            // Create warehouse
            var warehouse = new Warehouse(config);
            Console.WriteLine($"Created warehouse with {warehouse.Channels.Count} channels");

            // Create simulation engine
            var startTime = new DateTime(2024, 1, 3, 12, 0, 0);
            var engine = new SimulationEngine(warehouse, startTime);

            Console.WriteLine("Warehouse simulator initialized successfully!");
            Console.WriteLine();
            Console.WriteLine("To run a full simulation:");
            Console.WriteLine("  1. Compile the project: dotnet build");
            Console.WriteLine("  2. Use the Python API wrapper (see python/example_usage.py)");
            Console.WriteLine("  3. Or use the SimulatorAPI class from C#");
            Console.WriteLine();
            Console.WriteLine("Example data can be generated using:");
            Console.WriteLine("  python python/data_generator.py");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
}
