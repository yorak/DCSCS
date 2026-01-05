# Quick Start Guide

Get up and running with the Deep Channel Warehouse Simulator in 5 minutes!

## Prerequisites

You need either:
- **Option A**: .NET 8.0+ SDK (for full functionality)
- **Option B**: Python 3.8+ only (for mock/development mode)

## Installation

### 1. Run Setup Script

```bash
cd WarehouseSimulator
chmod +x setup.sh
./setup.sh
```

This will:
- Create necessary directories
- Install Python dependencies
- Generate sample data files
- Build the C# project (if .NET is installed)

### 2. Manual Setup (Alternative)

```bash
# Create directories
mkdir -p data/samples output

# Install Python packages
pip install -r python/requirements.txt

# Generate sample data
cd python
python data_generator.py
cd ..

# Build C# (requires .NET)
dotnet build -c Release
```

## Running Your First Simulation

### Quick Test

```bash
cd python
python example_usage.py
```

### Full Simulation Example

```python
from warehouse_api import WarehouseSimulator
from datetime import datetime

# 1. Initialize
sim = WarehouseSimulator()
sim.initialize_default()

# 2. Load data
sim.load_inventory('../data/samples/inventory.tsv')
sim.load_initial_placement('../data/samples/initial_placement.tsv')

# 3. Run simulation
start = datetime(2024, 1, 3, 12, 0, 0)
end = datetime(2024, 1, 4, 12, 0, 0)  # 24 hours
sim.run_simulation(
    '../data/samples/infeed.tsv',
    '../data/samples/orders.tsv',
    start,
    end
)

# 4. Get results
report = sim.get_simulation_report()
print(f"Items stored: {report['Stats']['ItemsStored']}")
print(f"Items delivered: {report['Stats']['ItemsDelivered']}")
print(f"Tasks completed: {report['Stats']['TasksCompleted']}")

# 5. Save report
sim.save_report('../output/report.txt')
```

## Querying Warehouse State

```python
# Get inventory
inventory = sim.get_inventory()
print(f"Total SKUs: {len(inventory)}")
print(f"Total items: {sum(inventory.values())}")

# Find a SKU
sku_code = list(inventory.keys())[0]
locations = sim.find_sku(sku_code)
print(f"SKU {sku_code} found at {len(locations)} locations")

# Get full state
state = sim.get_warehouse_state()
print(f"Channels: {len(state['ChannelStates'])}")
print(f"Elevator: {state['ElevatorState']}")
```

## Understanding the Output

### Simulation Report
Location: `output/report.txt`

Contains:
- Statistics (items stored/delivered, tasks completed)
- Final inventory summary
- Task execution log

### Warehouse State
Can be queried programmatically:
- Inventory by SKU
- Channel occupancy
- Elevator status
- Infeed queue

## Common Issues

### "DLL not found" error
- **Cause**: C# project not built
- **Solution**: Run `dotnet build -c Release`

### "Python.NET not available"
- **Cause**: pythonnet not installed or .NET not available
- **Solution**:
  - Install pythonnet: `pip install pythonnet`
  - Or run in mock mode (limited functionality)

### "File not found" errors
- **Cause**: Sample data not generated
- **Solution**: Run `python python/data_generator.py`

## Next Steps

1. **Customize Configuration**: Edit `data/config/warehouse_config.json`
2. **Generate Custom Data**: Modify `python/data_generator.py`
3. **Integrate Planning Algorithm**: Use the Python API in your optimizer
4. **Read Full Documentation**: See `README.md`

## File Locations

```
WarehouseSimulator/
├── data/
│   ├── samples/           # Generated sample data
│   │   ├── inventory.tsv
│   │   ├── initial_placement.tsv
│   │   ├── infeed.tsv
│   │   └── orders.tsv
│   └── config/
│       └── warehouse_config.json
├── output/                # Simulation results
├── python/
│   ├── warehouse_api.py   # Main API
│   ├── example_usage.py   # Examples
│   └── data_generator.py  # Data generator
└── bin/Release/net8.0/    # Compiled C# DLL
```

## Help

- **Documentation**: `README.md`
- **Examples**: `python/example_usage.py`
- **API Reference**: See docstrings in `python/warehouse_api.py`

Happy simulating!
