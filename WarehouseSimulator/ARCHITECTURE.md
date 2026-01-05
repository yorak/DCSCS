# Architecture & Physics Model

This document describes the technical architecture and physical modeling of the Deep Channel Warehouse Simulator.

## System Architecture

### Component Hierarchy

```
SimulationEngine
    ├── Warehouse
    │   ├── Channels (Dictionary<Coordinate, Channel>)
    │   ├── Elevator
    │   ├── InfeedConveyor
    │   └── SkuCatalog
    ├── Event Queue (PriorityQueue)
    ├── Order Queue
    └── Task Management
```

### Core Components

#### 1. Warehouse
- **Purpose**: Represents the physical warehouse structure
- **Responsibilities**:
  - Manage channel grid (left/right shelves)
  - Track SKU catalog
  - Provide spatial queries (find SKU, find storage location)
  - Maintain elevator and conveyor references

#### 2. Channel
- **Storage Model**: FILO (First-In-Last-Out) stack
- **Properties**:
  - Location (Coordinate)
  - Max depth (configurable, typically 10)
  - Current items (Stack<Item>)
- **Operations**:
  - Push: Add items to top of stack
  - Pop: Remove items from top of stack
  - Peek: View items without removing

#### 3. Elevator
- **Physics Model**: Trapezoidal velocity profile
- **State Machine**:
  - Idle
  - MovingToPickup
  - PickingUp
  - MovingToChannel
  - PushingToChannel
  - FetchingFromChannel
  - MovingToDropoff
  - DroppingOff
- **Carry Capacity**: 1-K items (configurable)
- **Load Effects**: Weight affects movement speed

#### 4. Conveyor
- **Model**: FIFO queue with time-based delivery
- **Properties**:
  - Length (meters)
  - Speed (m/s)
  - Buffered items with arrival times
- **Behavior**:
  - Items added at start, travel to pickup point
  - Virtual extension if buffer exceeds physical length

#### 5. SimulationEngine
- **Type**: Discrete event simulation
- **Event Queue**: Priority queue ordered by timestamp
- **Event Types**:
  - InfeedArrival: Item reaches infeed pickup
  - OrderArrival: Order becomes active
- **Task Execution**: Sequential task processing with time advancement

## Physics Models

### 1. Elevator Movement

The elevator uses realistic physics based on trapezoidal motion profiles.

#### Trapezoidal Velocity Profile

```
Speed
  ^
  │    ┌─────────┐  <- Max Speed
  │   /│         │\
  │  / │         │ \
  │ /  │         │  \
  └──────────────────> Time
    Acc  Cruise  Dec
```

**Phases**:
1. **Acceleration**: v = a × t
2. **Cruise**: v = v_max (if distance allows)
3. **Deceleration**: v = v_max - a × t

#### Movement Time Calculation

For a single axis (X or Y):

**Case 1: Trapezoidal (reaches max speed)**
```
t_accel = v_max / a
d_accel = 0.5 × a × t_accel²
d_cruise = d_total - 2 × d_accel
t_cruise = d_cruise / v_max
t_total = 2 × t_accel + t_cruise
```

**Case 2: Triangular (never reaches max speed)**
```
d_total = 2 × (0.5 × a × t²) = a × t²
t_peak = √(d_total / a)
t_total = 2 × t_peak
```

#### Multi-Axis Movement

The elevator moves in X and Y simultaneously:
```
t_total = max(t_x, t_y)
```

Distance calculation:
```
distance_x = |x_to - x_from| × cell_size
distance_y = |y_to - y_from| × cell_size
```

Handedness penalty (switching sides):
```
distance_x += 2 × cell_size  // if handedness changes
```

#### Load Effects

Weight affects maximum speed:
```
total_load = Σ item.weight
load_factor = 1.0 - (total_load × weight_speed_factor)
load_factor = clamp(load_factor, 0.5, 1.0)  // 50-100%

effective_max_speed = max_speed × load_factor
```

### 2. Channel Operations

#### Push to Channel
```
Time = travel_time + mechanical_time

travel_time = distance_to_depth / speed_z
distance_to_depth = current_depth × 0.3m  // 30cm per item

mechanical_time = item_count × pickup_time_per_item
```

#### Fetch from Channel
Same calculation as push, but retrieving items.

### 3. Conveyor Model

#### Item Arrival Time
```
travel_time = conveyor_length / conveyor_speed
arrival_time = create_time + travel_time
```

#### Buffer Management
- Physical capacity: `conveyor_length / avg_item_width`
- Virtual extension: Unlimited (time-based queue)
- FIFO: Items picked in arrival order

## Coordinate System

### 3D Addressing

**Format**: `(Handedness, X, Y)`

**Handedness**:
- `L` (Left): Left shelf
- `R` (Right): Right shelf

**X-Coordinate**:
- Origin (0): Closest to conveyor
- Increases: Moving away from conveyor
- Range: 0 to LeftShelfMaxX-1

**Y-Coordinate**:
- Origin (0): Ground level
- Increases: Moving upward
- Range: 0 to LeftShelfMaxY-1

**Examples**:
- `(L,0,0)`: Left shelf, ground level, nearest to conveyor
- `(R,10,5)`: Right shelf, middle height, interior position
- `(L,-2,0)`: Conveyor pickup location (negative X = off-shelf)

### Distance Calculation

Euclidean distance with handedness penalty:
```
dx = x2 - x1
dy = y2 - y1
handedness_penalty = (h1 != h2) ? 2.0 : 0.0

distance = √(dx² + dy²) + handedness_penalty
```

## Event-Driven Simulation

### Event Loop

```
while (current_time < end_time && events_pending):
    if current_task is not None:
        advance to task.end_time
        complete_task()
    else:
        event = event_queue.dequeue()
        current_time = event.time
        process_event(event)
        try_start_next_task()
```

### Task Model

**Task Hierarchy**:
- `SimulationTask` (base)
  - `MoveTask`
  - `PickupFromConveyorTask`
  - `DropoffToOutputTask`
  - `FetchFromChannelTask`
  - `PushToChannelTask`
  - `CompositeTask` (contains subtasks)

**Composite Task Example** (Order Fulfillment):
1. Move to storage location
2. Fetch items from channel
3. Move to dropoff location
4. Dropoff items

### Time Management

- **Discrete Events**: Time jumps between events
- **No Dead Time**: Simulation skips idle periods
- **Deterministic**: Same inputs → same outputs

## Data Flow

### Input Pipeline

```
TSV Files → DataReader → Domain Models → Warehouse/Engine
```

**Inventory**:
```
File → SKU objects → SkuCatalog dictionary
```

**Initial Placement**:
```
File → (Coordinate, SKU, Count) → Channel.Push(Items)
```

**Infeed**:
```
File → (Item, CreateTime) → ScheduleInfeed() → Event Queue
```

**Orders**:
```
File → Order/OrderLine objects → ScheduleOrder() → Event Queue
```

### Output Pipeline

```
Simulation State → API/DataWriter → JSON/TSV/Text
```

## API Architecture

### C# Core

**SimulatorAPI** provides high-level interface:
- Initialization
- Data loading
- Simulation control
- State queries
- Report generation

All returns are JSON strings for language interop.

### Python Wrapper

**WarehouseSimulator** uses Python.NET:
1. Load C# assembly via CLR
2. Instantiate `SimulatorAPI`
3. Convert Python types to/from C# types
4. Parse JSON responses

**Mock Mode**: Fallback when Python.NET unavailable.

## Performance Considerations

### Optimization Strategies

1. **Dictionary Lookups**: O(1) channel access by coordinate
2. **Priority Queue**: O(log n) event ordering
3. **Lazy Evaluation**: Only calculate when needed
4. **Compiled C#**: Fast execution vs. interpreted languages

### Typical Performance

- **Event Processing**: 1000+ events/sec
- **Channel Queries**: <1ms
- **Full Simulation** (2000 items, 500 orders): 1-5 seconds

### Memory Usage

- **Channels**: ~400 channels × 10 items = 4000 items max
- **Events**: Proportional to input data
- **Task History**: Optional (can disable for long runs)

## Extensibility Points

### Adding New Features

1. **Custom Elevator Strategies**:
   - Modify `TryStartNextTask()` logic
   - Implement priority algorithms

2. **Additional Storage Types**:
   - Extend `Channel` class
   - Add new coordinate types

3. **Complex Orders**:
   - Extend `OrderLine` with constraints
   - Add routing logic

4. **Multi-Elevator**:
   - Array of elevators in `Warehouse`
   - Dispatch algorithm in `SimulationEngine`

## Design Patterns

- **Strategy**: Configurable elevator behavior
- **Event Sourcing**: Event-driven simulation
- **Repository**: Channel dictionary
- **Facade**: SimulatorAPI
- **Adapter**: Python wrapper

## Thread Safety

**Current State**: Single-threaded
**Future**: Could parallelize:
- Multiple elevators
- Independent warehouse sections
- Batch event processing

## Validation

### Input Validation
- File format checking
- Coordinate bounds checking
- SKU existence verification
- Capacity constraints

### Output Validation
- Inventory conservation (items in = items out + stored)
- Time monotonicity
- Physical constraints (no overfilled channels)

## References

- **Motion Profiles**: Trapezoidal velocity (standard in robotics)
- **Discrete Event Simulation**: Standard DES methodology
- **Warehouse Operations**: Industry-standard FILO deep channels
