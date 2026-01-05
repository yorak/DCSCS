using WarehouseSimulator.Core;
using WarehouseSimulator.Models;

namespace WarehouseSimulator.Simulation;

/// <summary>
/// Event-driven simulation engine for warehouse operations
/// </summary>
public class SimulationEngine
{
    public Warehouse Warehouse { get; private set; }
    public DateTime CurrentTime { get; private set; }
    public bool IsRunning { get; private set; }

    // Event queues
    private PriorityQueue<SimulationEvent, DateTime> _eventQueue = new();
    private Queue<Order> _pendingOrders = new();
    private Queue<Item> _pendingInfeedItems = new();

    // Current state
    private SimulationTask? _currentTask = null;
    private List<SimulationTask> _completedTasks = new();
    private Dictionary<string, Order> _orders = new();

    // Statistics
    public SimulationStats Stats { get; private set; } = new();

    public SimulationEngine(Warehouse warehouse, DateTime startTime)
    {
        Warehouse = warehouse;
        CurrentTime = startTime;
    }

    /// <summary>
    /// Schedule an infeed item to arrive on the conveyor
    /// </summary>
    public void ScheduleInfeed(Item item, DateTime arrivalTime)
    {
        _eventQueue.Enqueue(
            new InfeedArrivalEvent { Item = item },
            arrivalTime
        );
    }

    /// <summary>
    /// Schedule an order to be processed
    /// </summary>
    public void ScheduleOrder(Order order)
    {
        _orders[order.OrderId] = order;
        _eventQueue.Enqueue(
            new OrderArrivalEvent { Order = order },
            order.StartTime
        );
    }

    /// <summary>
    /// Run the simulation until a specified end time
    /// </summary>
    public void Run(DateTime endTime)
    {
        IsRunning = true;

        while (CurrentTime < endTime && (_eventQueue.Count > 0 || _currentTask != null))
        {
            // Process current task if any
            if (_currentTask != null && !_currentTask.IsComplete)
            {
                // Task is still running, advance time to its completion
                if (_currentTask.EndTime.HasValue && CurrentTime < _currentTask.EndTime.Value)
                {
                    // Check if there are events before task completion
                    if (_eventQueue.TryPeek(out var nextEvent, out var eventTime) &&
                        eventTime < _currentTask.EndTime.Value)
                    {
                        CurrentTime = eventTime;
                        var evt = _eventQueue.Dequeue();
                        ProcessEvent(evt);
                    }
                    else
                    {
                        // Advance to task completion
                        CurrentTime = _currentTask.EndTime.Value;
                        CompleteCurrentTask();
                    }
                }
            }
            else
            {
                // No current task, process next event
                if (_eventQueue.TryDequeue(out var evt, out var eventTime))
                {
                    CurrentTime = eventTime;
                    ProcessEvent(evt);
                }

                // Try to start a new task
                TryStartNextTask();
            }
        }

        IsRunning = false;
        CurrentTime = endTime;
    }

    /// <summary>
    /// Step the simulation forward by processing one event
    /// </summary>
    public bool Step()
    {
        if (_currentTask != null && !_currentTask.IsComplete)
        {
            if (_currentTask.EndTime.HasValue)
            {
                CurrentTime = _currentTask.EndTime.Value;
                CompleteCurrentTask();
                return true;
            }
        }

        if (_eventQueue.TryDequeue(out var evt, out var eventTime))
        {
            CurrentTime = eventTime;
            ProcessEvent(evt);
            TryStartNextTask();
            return true;
        }

        return false;
    }

    private void ProcessEvent(SimulationEvent evt)
    {
        switch (evt)
        {
            case InfeedArrivalEvent infeed:
                Warehouse.InfeedConveyor.AddItem(infeed.Item, CurrentTime);
                Stats.InfeedItemsReceived++;
                break;

            case OrderArrivalEvent orderEvt:
                _pendingOrders.Enqueue(orderEvt.Order);
                Stats.OrdersReceived++;
                break;
        }
    }

    private void TryStartNextTask()
    {
        if (_currentTask != null && !_currentTask.IsComplete)
            return; // Already busy

        // Priority: First handle pending orders, then store incoming items
        if (_pendingOrders.Count > 0 && Warehouse.Elevator.State == ElevatorState.Idle)
        {
            var order = _pendingOrders.Peek();
            if (TryStartOrderFulfillment(order))
            {
                _pendingOrders.Dequeue();
            }
        }
        else if (Warehouse.InfeedConveyor.HasItemsReady(CurrentTime) &&
                 Warehouse.Elevator.State == ElevatorState.Idle)
        {
            TryStartInfeedStorage();
        }
    }

    private bool TryStartOrderFulfillment(Order order)
    {
        // Find items for the first incomplete line
        var line = order.Lines.FirstOrDefault(l => !l.IsComplete);
        if (line == null)
            return false;

        // Find SKU location
        var location = Warehouse.FindNearestSKU(line.SkuCode, Warehouse.Elevator.CurrentPosition);
        if (!location.HasValue)
            return false; // SKU not in warehouse

        // Create task to fetch and deliver
        var fetchCount = Math.Min(line.RemainingAmount, Warehouse.Elevator.Config.MaxCarryCapacity);
        var task = CreateOrderFulfillmentTask(line, location.Value.Location, fetchCount);

        StartTask(task);
        return true;
    }

    private bool TryStartInfeedStorage()
    {
        var items = Warehouse.InfeedConveyor.GetReadyItems(
            CurrentTime,
            Warehouse.Elevator.AvailableCapacity
        );

        if (items.Count == 0)
            return false;

        // Find storage location (simple strategy: nearest available)
        var storageLocation = Warehouse.FindStorageLocation(
            Warehouse.Elevator.CurrentPosition,
            items.Count
        );

        if (!storageLocation.HasValue)
            return false; // No space available

        var task = CreateStorageTask(items, storageLocation.Value);
        StartTask(task);
        return true;
    }

    private CompositeTask CreateOrderFulfillmentTask(OrderLine line, Coordinate fetchLocation, int count)
    {
        var composite = new CompositeTask
        {
            Name = $"Fulfill order {line.OrderId} line {line.LineNumber}"
        };

        // Move to fetch location
        if (Warehouse.Elevator.CurrentPosition != fetchLocation)
        {
            var moveTime = Warehouse.Elevator.CalculateMovementTime(
                Warehouse.Elevator.CurrentPosition,
                fetchLocation
            );
            composite.AddSubTask(new MoveTask
            {
                From = Warehouse.Elevator.CurrentPosition,
                To = fetchLocation,
                EstimatedDuration = moveTime
            });
        }

        // Fetch from channel
        var channel = Warehouse.GetChannel(fetchLocation)!;
        var fetchTime = Warehouse.Elevator.CalculateChannelTime(count, channel.CurrentDepth);
        composite.AddSubTask(new FetchFromChannelTask
        {
            ChannelLocation = fetchLocation,
            ItemCount = count,
            EstimatedDuration = fetchTime
        });

        // Move to dropoff location
        var dropoffLocation = line.DropoffLocation ?? Warehouse.Config.OutputLocations[0];
        var moveTime2 = Warehouse.Elevator.CalculateMovementTime(fetchLocation, dropoffLocation);
        composite.AddSubTask(new MoveTask
        {
            From = fetchLocation,
            To = dropoffLocation,
            EstimatedDuration = moveTime2
        });

        // Dropoff
        var dropoffTime = Warehouse.Elevator.CalculateDropoffTime(count);
        composite.AddSubTask(new DropoffToOutputTask
        {
            Location = dropoffLocation,
            OrderId = line.OrderId,
            EstimatedDuration = dropoffTime
        });

        return composite;
    }

    private CompositeTask CreateStorageTask(List<Item> items, Coordinate storageLocation)
    {
        var composite = new CompositeTask
        {
            Name = $"Store {items.Count} items"
        };

        // Move to pickup location
        var pickupLocation = Warehouse.Config.InfeedPickupLocation;
        if (Warehouse.Elevator.CurrentPosition != pickupLocation)
        {
            var moveTime = Warehouse.Elevator.CalculateMovementTime(
                Warehouse.Elevator.CurrentPosition,
                pickupLocation
            );
            composite.AddSubTask(new MoveTask
            {
                From = Warehouse.Elevator.CurrentPosition,
                To = pickupLocation,
                EstimatedDuration = moveTime
            });
        }

        // Pickup from conveyor
        var pickupTime = Warehouse.Elevator.CalculatePickupTime(items.Count);
        composite.AddSubTask(new PickupFromConveyorTask
        {
            Items = items,
            Location = pickupLocation,
            EstimatedDuration = pickupTime
        });

        // Move to storage location
        var moveTime2 = Warehouse.Elevator.CalculateMovementTime(pickupLocation, storageLocation);
        composite.AddSubTask(new MoveTask
        {
            From = pickupLocation,
            To = storageLocation,
            EstimatedDuration = moveTime2
        });

        // Push to channel
        var channel = Warehouse.GetChannel(storageLocation)!;
        var pushTime = Warehouse.Elevator.CalculateChannelTime(items.Count, channel.CurrentDepth);
        composite.AddSubTask(new PushToChannelTask
        {
            ChannelLocation = storageLocation,
            Items = items,
            EstimatedDuration = pushTime
        });

        return composite;
    }

    private void StartTask(SimulationTask task)
    {
        task.StartTime = CurrentTime;

        if (task is CompositeTask composite)
        {
            // Start first subtask
            if (composite.SubTasks.Count > 0)
            {
                StartSubTask(composite, 0);
            }
        }
        else
        {
            // Calculate end time
            task.EndTime = CurrentTime.AddSeconds(GetTaskDuration(task));
            ExecuteTask(task);
        }

        _currentTask = task;
    }

    private void StartSubTask(CompositeTask composite, int index)
    {
        if (index >= composite.SubTasks.Count)
            return;

        var subTask = composite.SubTasks[index];
        subTask.StartTime = CurrentTime;
        subTask.EndTime = CurrentTime.AddSeconds(GetTaskDuration(subTask));
        ExecuteTask(subTask);
    }

    private double GetTaskDuration(SimulationTask task)
    {
        return task switch
        {
            MoveTask move => move.EstimatedDuration,
            PickupFromConveyorTask pickup => pickup.EstimatedDuration,
            DropoffToOutputTask dropoff => dropoff.EstimatedDuration,
            FetchFromChannelTask fetch => fetch.EstimatedDuration,
            PushToChannelTask push => push.EstimatedDuration,
            _ => 0
        };
    }

    private void ExecuteTask(SimulationTask task)
    {
        switch (task)
        {
            case MoveTask move:
                Warehouse.Elevator.CurrentPosition = move.To;
                Warehouse.Elevator.State = ElevatorState.MovingToChannel;
                break;

            case PickupFromConveyorTask pickup:
                Warehouse.Elevator.TryLoadItems(pickup.Items);
                Warehouse.Elevator.State = ElevatorState.PickingUp;
                foreach (var item in pickup.Items)
                    item.PickupTime = CurrentTime;
                break;

            case DropoffToOutputTask dropoff:
                var items = Warehouse.Elevator.UnloadAll();
                dropoff.Items = items;
                Warehouse.Elevator.State = ElevatorState.DroppingOff;
                Stats.ItemsDelivered += items.Count;
                break;

            case FetchFromChannelTask fetch:
                var channel = Warehouse.GetChannel(fetch.ChannelLocation);
                if (channel != null)
                {
                    fetch.FetchedItems = channel.Pop(fetch.ItemCount);
                    Warehouse.Elevator.TryLoadItems(fetch.FetchedItems);
                }
                Warehouse.Elevator.State = ElevatorState.FetchingFromChannel;
                break;

            case PushToChannelTask push:
                var targetChannel = Warehouse.GetChannel(push.ChannelLocation);
                if (targetChannel != null)
                {
                    targetChannel.TryPushMultiple(push.Items);
                    Warehouse.Elevator.UnloadAll();
                }
                Warehouse.Elevator.State = ElevatorState.PushingToChannel;
                Stats.ItemsStored += push.Items.Count;
                break;
        }
    }

    private void CompleteCurrentTask()
    {
        if (_currentTask == null)
            return;

        if (_currentTask is CompositeTask composite)
        {
            // Find next incomplete subtask
            int nextIndex = composite.SubTasks.FindIndex(t => !t.IsComplete);
            if (nextIndex >= 0)
            {
                StartSubTask(composite, nextIndex);
                return; // Composite not complete yet
            }

            // All subtasks complete
            composite.EndTime = CurrentTime;
        }

        // Task complete
        _currentTask.EndTime = CurrentTime;
        _completedTasks.Add(_currentTask);
        Warehouse.Elevator.State = ElevatorState.Idle;

        Stats.TasksCompleted++;
        Stats.TotalOperationTime += _currentTask.Duration;

        _currentTask = null;
    }

    public SimulationReport GenerateReport()
    {
        return new SimulationReport
        {
            StartTime = _completedTasks.Count > 0 ? _completedTasks[0].StartTime : CurrentTime,
            EndTime = CurrentTime,
            Stats = Stats,
            CompletedTasks = _completedTasks,
            WarehouseState = Warehouse.GetState()
        };
    }
}

/// <summary>
/// Base class for simulation events
/// </summary>
public abstract class SimulationEvent { }

public class InfeedArrivalEvent : SimulationEvent
{
    public Item Item { get; set; } = null!;
}

public class OrderArrivalEvent : SimulationEvent
{
    public Order Order { get; set; } = null!;
}

/// <summary>
/// Statistics tracking
/// </summary>
public class SimulationStats
{
    public int InfeedItemsReceived { get; set; }
    public int ItemsStored { get; set; }
    public int ItemsDelivered { get; set; }
    public int OrdersReceived { get; set; }
    public int TasksCompleted { get; set; }
    public double TotalOperationTime { get; set; }
}

/// <summary>
/// Simulation report
/// </summary>
public class SimulationReport
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public SimulationStats Stats { get; set; } = new();
    public List<SimulationTask> CompletedTasks { get; set; } = new();
    public WarehouseState WarehouseState { get; set; } = new();
}
