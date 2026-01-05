# Deep Channel Warehouse Simulator (DCSCS)

A high-performance warehouse operations simulator written in C# with a Python API for planning and optimization algorithms.

## Features

### Core Capabilities
- **Deep Channel Storage**: FILO (First-In-Last-Out) storage with configurable channel depth
- **Dual-Shelf System**: Left and right shelves with 3D coordinate addressing (handedness, x, y)
- **Advanced Elevator Physics**:
  - Simultaneous X/Y movement with independent speeds
  - Realistic acceleration/deceleration profiles (trapezoidal motion)
  - Load-dependent speed adjustment
  - Channel push/pull operations
- **Conveyor System**:
  - FIFO buffering for infeed items
  - Configurable length and speed
  - Automatic arrival time calculation
- **Time-Based Event Simulation**: Discrete event simulation with prioritized event queue
- **Python API**: Query warehouse state and control simulation from Python

### Physical Modeling
- **SKU Properties**: Diameter, width, and weight affect storage and movement
- **Elevator Capacity**: Configurable carry capacity (typically 1-K items)
- **Movement Physics**:
  - Independent acceleration/deceleration for X, Y, and Z axes
  - Speed affected by payload weight
  - Configurable maximum speeds and accelerations
- **Channel Operations**: Time-based push/fetch operations with depth consideration

## Project Structure

```
WarehouseSimulator/
├── src/
│   ├── Models/              # Domain models (SKU, Item, Channel, Elevator, etc.)
│   ├── Core/                # Warehouse structure and configuration
│   ├── Simulation/          # Event-driven simulation engine
│   ├── IO/                  # Data readers and writers
│   ├── API/                 # Python-compatible API interface
│   └── Program.cs           # Main entry point
├── python/
│   ├── warehouse_api.py     # Python wrapper using pythonnet
│   ├── example_usage.py     # Usage examples
│   ├── data_generator.py    # Sample data generator
│   └── requirements.txt     # Python dependencies
├── data/
│   ├── config/              # Configuration files
│   └── samples/             # Sample data files
└── WarehouseSimulator.csproj

## Installation

### Prerequisites
- .NET 8.0 SDK or later (for C# compilation)
- Python 3.8+ (for Python API)

### C# Build

```bash
cd WarehouseSimulator
dotnet build
```

### Python Setup

```bash
cd python
pip install -r requirements.txt
```

## Usage

### 1. Generate Sample Data

```bash
cd python
python data_generator.py
```

This creates:
- `data/samples/inventory.tsv` - SKU catalog (~2000 SKUs)
- `data/samples/initial_placement.tsv` - Initial warehouse state (~2000 items)
- `data/samples/infeed.tsv` - Incoming items (~2000 items)
- `data/samples/orders.tsv` - Customer orders (~500 orders)

### 2. Run Simulation (Python API)

```python
from warehouse_api import WarehouseSimulator
from datetime import datetime

# Initialize simulator
sim = WarehouseSimulator()
sim.initialize_default()

# Load data
sim.load_inventory('data/samples/inventory.tsv')
sim.load_initial_placement('data/samples/initial_placement.tsv')

# Run simulation
start = datetime(2024, 1, 3, 12, 0, 0)
end = datetime(2024, 1, 4, 12, 0, 0)
sim.run_simulation('data/samples/infeed.tsv', 'data/samples/orders.tsv', start, end)

# Get results
report = sim.get_simulation_report()
print(f"Items stored: {report['Stats']['ItemsStored']}")
print(f"Items delivered: {report['Stats']['ItemsDelivered']}")

# Save report
sim.save_report('output/report.txt')
```

### 3. Query Warehouse State (for Planning Algorithms)

```python
# Get current inventory
inventory = sim.get_inventory()
for sku, count in inventory.items():
    print(f"{sku}: {count} items")

# Find SKU locations
locations = sim.find_sku('140920020')
for loc in locations:
    print(f"{loc['Location']}: {loc['Count']} items")

# Get infeed queue
infeed = sim.get_infeed_queue()
print(f"Items waiting: {len(infeed)}")

# Get full warehouse state
state = sim.get_warehouse_state()
channels = state['ChannelStates']
elevator = state['ElevatorState']
```

## Data File Formats

### Inventory File (TSV)
```
id	sku	diameter	width	weight
523413467	140920020	1372	1211	1362
523410171	1531208918	1294	2022	1993
```

### Infeed File (TSV)
```
id	sku	diameter	width	weight	create_time
2059559119	1318826900	1437	2500	3091	3.1.2024 14:33
2067947727	1318826900	1437	2500	3068	3.1.2024 14:35
```

### Orders File (TSV)
```
order_id	order_line	sku	amount	start_time
894084408	1	188957908	2	3.1.2024 12:41
894085712	4	1480872998	8	3.1.2024 13:10
```

### Initial Placement File (TSV)
```
location	sku	count
L,0,0	140920020	5
R,1,2	1531208918	3
```

## Configuration

Warehouse configuration is stored in `data/config/warehouse_config.json`:

```json
{
  "LeftShelfMaxX": 20,
  "LeftShelfMaxY": 10,
  "ChannelDepth": 10,
  "InfeedSpeed": 0.5,
  "ElevatorConfig": {
    "MaxSpeedX": 2.0,
    "MaxSpeedY": 1.0,
    "MaxCarryCapacity": 4,
    "AccelerationX": 1.0,
    "AccelerationY": 0.8
  }
}
```

### Key Parameters

| Parameter | Description | Default |
|-----------|-------------|---------|
| `LeftShelfMaxX` | Number of columns in left shelf | 20 |
| `LeftShelfMaxY` | Number of rows in left shelf | 10 |
| `ChannelDepth` | Items per channel (FILO depth) | 10 |
| `InfeedSpeed` | Conveyor speed (m/s) | 0.5 |
| `MaxSpeedX` | Elevator horizontal speed (m/s) | 2.0 |
| `MaxSpeedY` | Elevator vertical speed (m/s) | 1.0 |
| `MaxCarryCapacity` | Items elevator can carry | 4 |
| `AccelerationX` | Horizontal acceleration (m/s²) | 1.0 |
| `AccelerationY` | Vertical acceleration (m/s²) | 0.8 |

## Architecture

### Coordinate System
- **Handedness**: Left (L) or Right (R)
- **X-coordinate**: Horizontal position (0 = closest to conveyor)
- **Y-coordinate**: Vertical position (0 = ground level)
- **Example**: `(L,0,0)` = Left shelf, ground level, closest to conveyor

### Elevator Movement Model

The elevator uses a **trapezoidal velocity profile**:
1. **Acceleration phase**: Speed increases at constant acceleration
2. **Cruise phase**: Constant maximum speed (if distance permits)
3. **Deceleration phase**: Speed decreases at constant deceleration

Movement time is calculated using:
- Distance = coordinate difference × cell size
- Separate calculations for X and Y axes
- Total time = max(timeX, timeY) (simultaneous movement)

### Simulation Engine

Event-driven discrete event simulation:
1. Events are queued by timestamp (infeed arrivals, order starts)
2. Tasks are created for elevator operations
3. Time advances to next event or task completion
4. Statistics are tracked throughout

## Python API Reference

### SimulatorAPI Methods

| Method | Description |
|--------|-------------|
| `initialize_default()` | Initialize with default config |
| `initialize(config)` | Initialize with custom config |
| `load_inventory(path)` | Load SKU catalog |
| `load_initial_placement(path)` | Load starting warehouse state |
| `run_simulation(infeed, orders, start, end)` | Run simulation |
| `get_warehouse_state()` | Get current warehouse state |
| `get_inventory()` | Get inventory summary |
| `get_infeed_queue()` | Get items on conveyor |
| `find_sku(sku_code)` | Find SKU locations |
| `get_simulation_report()` | Get detailed statistics |
| `save_report(path)` | Save text report |
| `save_warehouse_state(path)` | Save state to TSV |

## Use Cases

### 1. Warehouse Design
- Test different shelf configurations
- Optimize channel depth
- Evaluate elevator capacity requirements

### 2. Planning Algorithms
- Query warehouse state for decision-making
- Look-ahead at upcoming orders and infeed
- Optimize storage location selection
- Minimize travel time and distance

### 3. Performance Analysis
- Measure throughput (items/hour)
- Calculate average task completion time
- Identify bottlenecks
- Test "what-if" scenarios

### 4. Research
- Test novel storage strategies
- Benchmark routing algorithms
- Validate theoretical models

## Examples

See `python/example_usage.py` for complete examples:
- Basic simulation
- Warehouse state queries
- Planning algorithm integration
- Custom configuration

## Performance

The simulator is designed for speed:
- **C# backend**: Compiled language for fast execution
- **Event-driven**: Only processes relevant time points
- **Efficient data structures**: Dictionary-based channel lookup
- **Typical performance**: 1000+ events per second

## License

[Specify your license]

## Contributing

[Contribution guidelines]

## Contact

[Your contact information]
