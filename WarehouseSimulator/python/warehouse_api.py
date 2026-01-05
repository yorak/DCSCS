"""
Python API wrapper for the C# Warehouse Simulator

This module provides a Python interface to the C# warehouse simulator.
It uses pythonnet (Python.NET) to interact with the compiled C# assembly.

Installation:
    pip install pythonnet

Usage:
    from warehouse_api import WarehouseSimulator

    sim = WarehouseSimulator()
    sim.initialize_default()
    sim.load_inventory('data/inventory.tsv')
    sim.run_simulation('data/infeed.tsv', 'data/orders.tsv')
    state = sim.get_warehouse_state()
"""

import json
from datetime import datetime
from typing import Dict, List, Optional, Any

try:
    import clr
    import sys
    import os

    # Add reference to the compiled DLL
    # Adjust path as needed
    dll_path = os.path.join(os.path.dirname(__file__), '..', 'bin', 'Debug', 'net8.0')
    sys.path.append(dll_path)
    clr.AddReference('WarehouseSimulator')

    from WarehouseSimulator.API import SimulatorAPI
    PYTHONNET_AVAILABLE = True
except (ImportError, Exception) as e:
    print(f"Warning: Python.NET not available or DLL not compiled: {e}")
    print("Using mock API for development")
    PYTHONNET_AVAILABLE = False


class WarehouseSimulator:
    """
    Python wrapper for the C# Warehouse Simulator
    """

    def __init__(self):
        if PYTHONNET_AVAILABLE:
            self._api = SimulatorAPI()
        else:
            self._api = MockSimulatorAPI()

    def initialize_default(self):
        """Initialize warehouse with default configuration"""
        self._api.InitializeDefault()

    def initialize(self, config: Dict[str, Any]):
        """
        Initialize warehouse with custom configuration

        Args:
            config: Dictionary containing warehouse configuration
                   Keys: LeftShelfMaxX, LeftShelfMaxY, RightShelfMaxX,
                         RightShelfMaxY, ChannelDepth, etc.
        """
        config_json = json.dumps(config)
        self._api.Initialize(config_json)

    def load_inventory(self, file_path: str):
        """Load SKU inventory from TSV file"""
        self._api.LoadInventory(file_path)

    def load_initial_placement(self, file_path: str):
        """Load initial warehouse item placement from file"""
        self._api.LoadInitialPlacement(file_path)

    def run_simulation(self, infeed_path: str, orders_path: str,
                      start_time: Optional[datetime] = None,
                      end_time: Optional[datetime] = None):
        """
        Run the warehouse simulation

        Args:
            infeed_path: Path to infeed items TSV file
            orders_path: Path to orders TSV file
            start_time: Simulation start time (default: now)
            end_time: Simulation end time (default: start + 7 days)
        """
        if start_time is None:
            start_time = datetime.now()
        if end_time is None:
            end_time = datetime.now().replace(day=datetime.now().day + 7)

        if PYTHONNET_AVAILABLE:
            from System import DateTime
            start_dt = DateTime(start_time.year, start_time.month, start_time.day,
                               start_time.hour, start_time.minute, start_time.second)
            end_dt = DateTime(end_time.year, end_time.month, end_time.day,
                             end_time.hour, end_time.minute, end_time.second)
            self._api.StartSimulation(infeed_path, orders_path, start_dt, end_dt)
        else:
            self._api.StartSimulation(infeed_path, orders_path, start_time, end_time)

    def get_warehouse_state(self) -> Dict[str, Any]:
        """
        Get current warehouse state

        Returns:
            Dictionary containing:
                - Inventory: Dict of SKU -> count
                - ChannelStates: List of channel occupancy info
                - ElevatorState: Current elevator status
        """
        json_str = self._api.GetWarehouseState()
        return json.loads(json_str)

    def get_inventory(self) -> Dict[str, int]:
        """
        Get inventory summary

        Returns:
            Dictionary mapping SKU code to item count
        """
        json_str = self._api.GetInventory()
        return json.loads(json_str)

    def get_infeed_queue(self) -> List[Dict[str, Any]]:
        """
        Get items currently on infeed conveyor

        Returns:
            List of items with ItemId, SkuCode, and ArrivalTime
        """
        json_str = self._api.GetInfeedQueue()
        return json.loads(json_str)

    def find_sku(self, sku_code: str) -> List[Dict[str, Any]]:
        """
        Find all locations of a specific SKU

        Args:
            sku_code: SKU code to search for

        Returns:
            List of locations with Location and Count
        """
        json_str = self._api.FindSKU(sku_code)
        return json.loads(json_str)

    def get_simulation_report(self) -> Dict[str, Any]:
        """
        Get detailed simulation report

        Returns:
            Dictionary with statistics and completed tasks
        """
        json_str = self._api.GetSimulationReport()
        return json.loads(json_str)

    def save_report(self, file_path: str):
        """Save simulation report to file"""
        self._api.SaveReport(file_path)

    def save_warehouse_state(self, file_path: str):
        """Save warehouse state to file"""
        self._api.SaveWarehouseState(file_path)

    def step(self) -> bool:
        """
        Step simulation forward by one event

        Returns:
            True if event was processed, False if simulation complete
        """
        return self._api.Step()


class MockSimulatorAPI:
    """Mock API for development when Python.NET is not available"""

    def __init__(self):
        self._initialized = False
        self._warehouse_state = {
            "Inventory": {},
            "ChannelStates": [],
            "ElevatorState": {
                "Position": "(L,0,0)",
                "State": "Idle",
                "CarriedItems": 0,
                "Capacity": 4
            }
        }

    def InitializeDefault(self):
        self._initialized = True
        print("Mock: Warehouse initialized with default config")

    def Initialize(self, config_json: str):
        self._initialized = True
        print(f"Mock: Warehouse initialized with config: {config_json[:100]}...")

    def LoadInventory(self, file_path: str):
        print(f"Mock: Loading inventory from {file_path}")

    def LoadInitialPlacement(self, file_path: str):
        print(f"Mock: Loading initial placement from {file_path}")

    def StartSimulation(self, infeed_path: str, orders_path: str, start_time, end_time):
        print(f"Mock: Running simulation from {start_time} to {end_time}")
        print(f"  Infeed: {infeed_path}")
        print(f"  Orders: {orders_path}")

    def GetWarehouseState(self) -> str:
        return json.dumps(self._warehouse_state)

    def GetInventory(self) -> str:
        return json.dumps(self._warehouse_state["Inventory"])

    def GetInfeedQueue(self) -> str:
        return json.dumps([])

    def FindSKU(self, sku_code: str) -> str:
        return json.dumps([])

    def GetSimulationReport(self) -> str:
        return json.dumps({
            "Stats": {
                "InfeedItemsReceived": 0,
                "ItemsStored": 0,
                "ItemsDelivered": 0,
                "OrdersReceived": 0,
                "TasksCompleted": 0
            }
        })

    def SaveReport(self, file_path: str):
        print(f"Mock: Saving report to {file_path}")

    def SaveWarehouseState(self, file_path: str):
        print(f"Mock: Saving warehouse state to {file_path}")

    def Step(self) -> bool:
        return False


# Example usage
if __name__ == "__main__":
    sim = WarehouseSimulator()
    sim.initialize_default()

    print("Warehouse simulator initialized")
    print("Load your data files and run simulation:")
    print("  sim.load_inventory('data/inventory.tsv')")
    print("  sim.run_simulation('data/infeed.tsv', 'data/orders.tsv')")
    print("  state = sim.get_warehouse_state()")
