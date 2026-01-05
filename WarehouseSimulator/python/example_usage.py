"""
Example usage of the Warehouse Simulator Python API

This script demonstrates how to use the warehouse simulator for planning
and decision-making algorithms.
"""

from warehouse_api import WarehouseSimulator
from datetime import datetime, timedelta
import json


def example_basic_simulation():
    """Basic simulation example"""
    print("=== Basic Simulation Example ===\n")

    # Initialize simulator
    sim = WarehouseSimulator()
    sim.initialize_default()

    # Load data (adjust paths as needed)
    sim.load_inventory('../data/samples/inventory.tsv')
    sim.load_initial_placement('../data/samples/initial_placement.tsv')

    # Run simulation
    start = datetime(2024, 1, 3, 12, 0, 0)
    end = datetime(2024, 1, 4, 12, 0, 0)
    sim.run_simulation(
        '../data/samples/infeed.tsv',
        '../data/samples/orders.tsv',
        start,
        end
    )

    # Get results
    report = sim.get_simulation_report()
    print(f"Items stored: {report['Stats']['ItemsStored']}")
    print(f"Items delivered: {report['Stats']['ItemsDelivered']}")
    print(f"Tasks completed: {report['Stats']['TasksCompleted']}")

    # Save report
    sim.save_report('../output/simulation_report.txt')
    print("\nReport saved to output/simulation_report.txt")


def example_query_warehouse_state():
    """Example of querying warehouse state for planning algorithms"""
    print("\n=== Warehouse State Query Example ===\n")

    sim = WarehouseSimulator()
    sim.initialize_default()
    sim.load_inventory('../data/samples/inventory.tsv')
    sim.load_initial_placement('../data/samples/initial_placement.tsv')

    # Get warehouse state
    state = sim.get_warehouse_state()

    # Query inventory
    inventory = sim.get_inventory()
    print("Current Inventory:")
    for sku, count in sorted(inventory.items(), key=lambda x: x[1], reverse=True)[:10]:
        print(f"  {sku}: {count} items")

    # Find specific SKU
    sku_to_find = list(inventory.keys())[0] if inventory else "140920020"
    locations = sim.find_sku(sku_to_find)
    print(f"\nLocations of SKU {sku_to_find}:")
    for loc in locations:
        print(f"  {loc['Location']}: {loc['Count']} items")

    # Check infeed queue
    infeed = sim.get_infeed_queue()
    print(f"\nItems in infeed queue: {len(infeed)}")


def example_planning_algorithm():
    """Example of using the API for a planning algorithm"""
    print("\n=== Planning Algorithm Example ===\n")

    sim = WarehouseSimulator()
    sim.initialize_default()
    sim.load_inventory('../data/samples/inventory.tsv')
    sim.load_initial_placement('../data/samples/initial_placement.tsv')

    # Planning horizon: look ahead at upcoming orders
    state = sim.get_warehouse_state()
    inventory = sim.get_inventory()

    # Example decision: determine which SKUs are running low
    low_stock_threshold = 5
    low_stock_skus = {sku: count for sku, count in inventory.items()
                      if count < low_stock_threshold}

    print(f"SKUs with low stock (< {low_stock_threshold}):")
    for sku, count in low_stock_skus.items():
        print(f"  {sku}: {count} items remaining")

    # Example decision: find optimal storage locations
    # (In a real algorithm, you would calculate distances, access frequency, etc.)
    print("\nChannel utilization:")
    channels = state['ChannelStates']
    total_channels = len(channels)
    occupied_channels = len([c for c in channels if c['Occupancy'] > 0])
    avg_utilization = sum(c['Occupancy'] for c in channels) / (total_channels * 10) * 100

    print(f"  Occupied channels: {occupied_channels}/{total_channels}")
    print(f"  Average utilization: {avg_utilization:.1f}%")


def example_custom_configuration():
    """Example of using custom warehouse configuration"""
    print("\n=== Custom Configuration Example ===\n")

    # Define custom configuration
    config = {
        "LeftShelfMaxX": 30,
        "LeftShelfMaxY": 15,
        "RightShelfMaxX": 30,
        "RightShelfMaxY": 15,
        "ChannelDepth": 12,
        "InfeedLength": 15.0,
        "InfeedSpeed": 0.7,
        "ElevatorConfig": {
            "MaxSpeedX": 2.5,
            "MaxSpeedY": 1.2,
            "MaxSpeedZ": 0.6,
            "AccelerationX": 1.2,
            "AccelerationY": 1.0,
            "AccelerationZ": 0.6,
            "MaxCarryCapacity": 6,
            "PickupTimePerItem": 1.5,
            "DropoffTimePerItem": 1.5,
            "WeightSpeedFactor": 0.00008,
            "CellSize": 1.5
        }
    }

    sim = WarehouseSimulator()
    sim.initialize(config)
    print("Warehouse initialized with custom configuration:")
    print(f"  Shelves: {config['LeftShelfMaxX']}x{config['LeftShelfMaxY']} per side")
    print(f"  Channel depth: {config['ChannelDepth']}")
    print(f"  Elevator capacity: {config['ElevatorConfig']['MaxCarryCapacity']} items")


if __name__ == "__main__":
    # Run examples
    # Note: Adjust file paths based on your setup

    print("Warehouse Simulator - Python API Examples")
    print("=" * 50)

    # Example 1: Basic simulation
    # example_basic_simulation()

    # Example 2: Query warehouse state
    # example_query_warehouse_state()

    # Example 3: Planning algorithm
    # example_planning_algorithm()

    # Example 4: Custom configuration
    example_custom_configuration()

    print("\n" + "=" * 50)
    print("Examples completed")
    print("\nTo run actual simulations, uncomment the example functions")
    print("and ensure data files are available in ../data/samples/")
