using System.Globalization;
using System.Text;
using WarehouseSimulator.Core;
using WarehouseSimulator.Models;
using WarehouseSimulator.Simulation;

namespace WarehouseSimulator.IO;

/// <summary>
/// Writes simulation results and warehouse state to files
/// </summary>
public class DataWriter
{
    /// <summary>
    /// Write simulation report to file
    /// </summary>
    public static void WriteReport(SimulationReport report, string filePath)
    {
        var sb = new StringBuilder();

        sb.AppendLine("=== Warehouse Simulation Report ===");
        sb.AppendLine($"Simulation Period: {report.StartTime:yyyy-MM-dd HH:mm:ss} to {report.EndTime:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Duration: {(report.EndTime - report.StartTime).TotalHours:F2} hours");
        sb.AppendLine();

        sb.AppendLine("=== Statistics ===");
        sb.AppendLine($"Infeed Items Received: {report.Stats.InfeedItemsReceived}");
        sb.AppendLine($"Items Stored: {report.Stats.ItemsStored}");
        sb.AppendLine($"Items Delivered: {report.Stats.ItemsDelivered}");
        sb.AppendLine($"Orders Received: {report.Stats.OrdersReceived}");
        sb.AppendLine($"Tasks Completed: {report.Stats.TasksCompleted}");
        sb.AppendLine($"Total Operation Time: {report.Stats.TotalOperationTime:F2} seconds");

        if (report.Stats.TasksCompleted > 0)
        {
            sb.AppendLine($"Average Task Time: {report.Stats.TotalOperationTime / report.Stats.TasksCompleted:F2} seconds");
        }
        sb.AppendLine();

        sb.AppendLine("=== Final Inventory ===");
        foreach (var kvp in report.WarehouseState.Inventory.OrderByDescending(x => x.Value))
        {
            sb.AppendLine($"{kvp.Key}: {kvp.Value} items");
        }
        sb.AppendLine();

        sb.AppendLine("=== Completed Tasks ===");
        foreach (var task in report.CompletedTasks.TakeLast(50))
        {
            sb.AppendLine($"[{task.StartTime:HH:mm:ss}] {task.GetDescription()} - Duration: {task.Duration:F2}s");
        }

        File.WriteAllText(filePath, sb.ToString());
    }

    /// <summary>
    /// Write warehouse state to CSV
    /// </summary>
    public static void WriteWarehouseState(WarehouseState state, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Location\tOccupancy\tMaxDepth\tUtilization\tSKUs");

        foreach (var channel in state.ChannelStates.Where(c => c.Occupancy > 0).OrderBy(c => c.Location.ToString()))
        {
            var utilization = (double)channel.Occupancy / channel.MaxDepth * 100;
            var skus = string.Join(", ", channel.Items.GroupBy(i => i.SkuCode)
                .Select(g => $"{g.Key}({g.Count()})"));

            sb.AppendLine($"{channel.Location}\t{channel.Occupancy}\t{channel.MaxDepth}\t{utilization:F1}%\t{skus}");
        }

        File.WriteAllText(filePath, sb.ToString());
    }

    /// <summary>
    /// Write task log to CSV
    /// </summary>
    public static void WriteTaskLog(List<SimulationTask> tasks, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("TaskId\tStartTime\tEndTime\tDuration\tDescription");

        foreach (var task in tasks)
        {
            sb.AppendLine($"{task.TaskId}\t{task.StartTime:yyyy-MM-dd HH:mm:ss}\t" +
                         $"{task.EndTime:yyyy-MM-dd HH:mm:ss}\t{task.Duration:F2}\t{task.GetDescription()}");
        }

        File.WriteAllText(filePath, sb.ToString());
    }

    /// <summary>
    /// Export warehouse state as JSON for Python API
    /// </summary>
    public static string ExportStateAsJson(WarehouseState state)
    {
        return Newtonsoft.Json.JsonConvert.SerializeObject(state, Newtonsoft.Json.Formatting.Indented);
    }
}
