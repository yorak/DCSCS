using WarehouseSimulator.Core;
using WarehouseSimulator.Models;
using WarehouseSimulator.Simulation;
using WarehouseSimulator.IO;
using Newtonsoft.Json;

namespace WarehouseSimulator.API;

/// <summary>
/// Python-compatible API for controlling and querying the warehouse simulator
/// This class provides a simplified interface for external control
/// </summary>
public class SimulatorAPI
{
    private Warehouse? _warehouse;
    private SimulationEngine? _engine;
    private WarehouseConfig _config = new WarehouseConfig();

    public SimulatorAPI() { }

    /// <summary>
    /// Initialize warehouse with configuration
    /// </summary>
    public void Initialize(string configJson)
    {
        _config = JsonConvert.DeserializeObject<WarehouseConfig>(configJson) ?? new WarehouseConfig();
        _warehouse = new Warehouse(_config);
    }

    /// <summary>
    /// Initialize with default configuration
    /// </summary>
    public void InitializeDefault()
    {
        _warehouse = new Warehouse(_config);
    }

    /// <summary>
    /// Load inventory from file
    /// </summary>
    public void LoadInventory(string filePath)
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var skus = DataReader.ReadInventory(filePath);
        foreach (var sku in skus)
        {
            _warehouse.RegisterSKU(sku);
        }
    }

    /// <summary>
    /// Load initial warehouse placement
    /// </summary>
    public void LoadInitialPlacement(string filePath)
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var placements = DataReader.ReadInitialPlacement(filePath);
        long itemId = 1000000;

        foreach (var (coord, items) in placements)
        {
            var channel = _warehouse.GetChannel(coord);
            if (channel == null)
                continue;

            foreach (var (skuCode, count) in items)
            {
                if (!_warehouse.SkuCatalog.TryGetValue(skuCode, out var sku))
                    continue;

                for (int i = 0; i < count; i++)
                {
                    var item = new Item(itemId++, sku, DateTime.Now);
                    channel.TryPush(item);
                }
            }
        }
    }

    /// <summary>
    /// Start simulation with infeed and orders
    /// </summary>
    public void StartSimulation(string infeedPath, string ordersPath, DateTime startTime, DateTime endTime)
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        _engine = new SimulationEngine(_warehouse, startTime);

        // Load infeed items
        var infeedItems = DataReader.ReadInfeed(infeedPath, _warehouse.SkuCatalog);
        foreach (var (item, createTime) in infeedItems)
        {
            _engine.ScheduleInfeed(item, createTime);
        }

        // Load orders
        var orders = DataReader.ReadOrders(ordersPath);
        foreach (var order in orders)
        {
            _engine.ScheduleOrder(order);
        }

        // Run simulation
        _engine.Run(endTime);
    }

    /// <summary>
    /// Get current warehouse state as JSON
    /// </summary>
    public string GetWarehouseState()
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var state = _warehouse.GetState();
        return JsonConvert.SerializeObject(state, Formatting.Indented);
    }

    /// <summary>
    /// Get inventory summary as JSON
    /// </summary>
    public string GetInventory()
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var inventory = _warehouse.GetInventory();
        return JsonConvert.SerializeObject(inventory, Formatting.Indented);
    }

    /// <summary>
    /// Get infeed queue state
    /// </summary>
    public string GetInfeedQueue()
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var items = _warehouse.InfeedConveyor.GetAllItems();
        var result = items.Select(i => new
        {
            ItemId = i.Item.Id,
            SkuCode = i.Item.Sku.SkuCode,
            ArrivalTime = i.ArrivalTime.ToString("yyyy-MM-dd HH:mm:ss")
        }).ToList();

        return JsonConvert.SerializeObject(result, Formatting.Indented);
    }

    /// <summary>
    /// Find SKU locations in warehouse
    /// </summary>
    public string FindSKU(string skuCode)
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var locations = _warehouse.FindSKU(skuCode);
        var result = locations.Select(l => new
        {
            Location = l.Location.ToString(),
            Count = l.Count
        }).ToList();

        return JsonConvert.SerializeObject(result, Formatting.Indented);
    }

    /// <summary>
    /// Get simulation report
    /// </summary>
    public string GetSimulationReport()
    {
        if (_engine == null)
            throw new InvalidOperationException("Simulation not started");

        var report = _engine.GenerateReport();
        return JsonConvert.SerializeObject(report, Formatting.Indented);
    }

    /// <summary>
    /// Get current simulation time
    /// </summary>
    public string GetCurrentTime()
    {
        if (_engine == null)
            throw new InvalidOperationException("Simulation not started");

        return _engine.CurrentTime.ToString("yyyy-MM-dd HH:mm:ss");
    }

    /// <summary>
    /// Step simulation forward by one event
    /// </summary>
    public bool Step()
    {
        if (_engine == null)
            throw new InvalidOperationException("Simulation not started");

        return _engine.Step();
    }

    /// <summary>
    /// Save simulation report to file
    /// </summary>
    public void SaveReport(string filePath)
    {
        if (_engine == null)
            throw new InvalidOperationException("Simulation not started");

        var report = _engine.GenerateReport();
        DataWriter.WriteReport(report, filePath);
    }

    /// <summary>
    /// Save warehouse state to file
    /// </summary>
    public void SaveWarehouseState(string filePath)
    {
        if (_warehouse == null)
            throw new InvalidOperationException("Warehouse not initialized");

        var state = _warehouse.GetState();
        DataWriter.WriteWarehouseState(state, filePath);
    }
}

/// <summary>
/// API query helper for planning horizon
/// </summary>
public class PlanningHorizonQuery
{
    private SimulatorAPI _api;

    public PlanningHorizonQuery(SimulatorAPI api)
    {
        _api = api;
    }

    /// <summary>
    /// Get warehouse state within planning horizon
    /// </summary>
    public string GetWarehouseProjection(int hoursAhead)
    {
        // This would require more complex forecasting
        // For now, return current state
        return _api.GetWarehouseState();
    }

    /// <summary>
    /// Get upcoming orders within planning horizon
    /// </summary>
    public string GetUpcomingOrders(int hoursAhead)
    {
        // Would filter orders by time horizon
        return "[]"; // Placeholder
    }

    /// <summary>
    /// Get upcoming infeed within planning horizon
    /// </summary>
    public string GetUpcomingInfeed(int hoursAhead)
    {
        return _api.GetInfeedQueue();
    }
}
