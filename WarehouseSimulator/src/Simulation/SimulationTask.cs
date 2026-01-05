using WarehouseSimulator.Models;

namespace WarehouseSimulator.Simulation;

/// <summary>
/// Base class for simulation tasks
/// </summary>
public abstract class SimulationTask
{
    public string TaskId { get; set; } = Guid.NewGuid().ToString();
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public bool IsComplete => EndTime.HasValue;
    public double Duration => EndTime.HasValue ? (EndTime.Value - StartTime).TotalSeconds : 0;

    public abstract string GetDescription();
}

/// <summary>
/// Task for moving the elevator
/// </summary>
public class MoveTask : SimulationTask
{
    public Coordinate From { get; set; }
    public Coordinate To { get; set; }
    public double EstimatedDuration { get; set; }

    public override string GetDescription() =>
        $"Move elevator from {From} to {To} (~{EstimatedDuration:F2}s)";
}

/// <summary>
/// Task for picking up items from conveyor
/// </summary>
public class PickupFromConveyorTask : SimulationTask
{
    public List<Item> Items { get; set; } = new();
    public Coordinate Location { get; set; }
    public double EstimatedDuration { get; set; }

    public override string GetDescription() =>
        $"Pick up {Items.Count} item(s) from conveyor at {Location} (~{EstimatedDuration:F2}s)";
}

/// <summary>
/// Task for dropping off items to output/order point
/// </summary>
public class DropoffToOutputTask : SimulationTask
{
    public List<Item> Items { get; set; } = new();
    public Coordinate Location { get; set; }
    public string? OrderId { get; set; }
    public double EstimatedDuration { get; set; }

    public override string GetDescription() =>
        $"Drop off {Items.Count} item(s) to output at {Location}" +
        (OrderId != null ? $" for order {OrderId}" : "") +
        $" (~{EstimatedDuration:F2}s)";
}

/// <summary>
/// Task for fetching items from a channel
/// </summary>
public class FetchFromChannelTask : SimulationTask
{
    public Coordinate ChannelLocation { get; set; }
    public int ItemCount { get; set; }
    public List<Item> FetchedItems { get; set; } = new();
    public double EstimatedDuration { get; set; }

    public override string GetDescription() =>
        $"Fetch {ItemCount} item(s) from channel {ChannelLocation} (~{EstimatedDuration:F2}s)";
}

/// <summary>
/// Task for pushing items to a channel
/// </summary>
public class PushToChannelTask : SimulationTask
{
    public Coordinate ChannelLocation { get; set; }
    public List<Item> Items { get; set; } = new();
    public double EstimatedDuration { get; set; }

    public override string GetDescription() =>
        $"Push {Items.Count} item(s) to channel {ChannelLocation} (~{EstimatedDuration:F2}s)";
}

/// <summary>
/// Composite task representing a complete operation (e.g., store items, fulfill order)
/// </summary>
public class CompositeTask : SimulationTask
{
    public string Name { get; set; } = string.Empty;
    public List<SimulationTask> SubTasks { get; set; } = new();

    public override string GetDescription() => Name;

    public void AddSubTask(SimulationTask task)
    {
        SubTasks.Add(task);
    }
}
