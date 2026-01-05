#!/bin/bash
# Build script for Warehouse Simulator

set -e

echo "=== Building Warehouse Simulator ==="

# Check if .NET is installed
if ! command -v dotnet &> /dev/null; then
    echo "Error: .NET SDK not found. Please install .NET 8.0 or later."
    echo "Visit: https://dotnet.microsoft.com/download"
    exit 1
fi

# Display .NET version
echo "Using .NET version:"
dotnet --version

# Build the project
echo ""
echo "Building C# project..."
dotnet build -c Release

if [ $? -eq 0 ]; then
    echo ""
    echo "=== Build Successful ==="
    echo ""
    echo "Output: bin/Release/net8.0/WarehouseSimulator.dll"
    echo ""
    echo "Next steps:"
    echo "  1. Generate sample data: python python/data_generator.py"
    echo "  2. Run example: python python/example_usage.py"
    echo "  3. Or use the Python API (see README.md)"
else
    echo ""
    echo "=== Build Failed ==="
    exit 1
fi
