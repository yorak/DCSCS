#!/bin/bash
# Setup script for Warehouse Simulator

set -e

echo "=== Warehouse Simulator Setup ==="
echo ""

# Create necessary directories
echo "Creating directory structure..."
mkdir -p data/samples
mkdir -p data/config
mkdir -p output
mkdir -p bin

echo "✓ Directories created"
echo ""

# Check Python
if command -v python3 &> /dev/null; then
    PYTHON=python3
elif command -v python &> /dev/null; then
    PYTHON=python
else
    echo "Warning: Python not found. Python API will not work."
    PYTHON=""
fi

# Install Python dependencies
if [ -n "$PYTHON" ]; then
    echo "Installing Python dependencies..."
    $PYTHON -m pip install -r python/requirements.txt --quiet
    echo "✓ Python dependencies installed"
    echo ""
fi

# Generate sample data
if [ -n "$PYTHON" ]; then
    echo "Generating sample data..."
    cd python
    $PYTHON data_generator.py
    cd ..
    echo "✓ Sample data generated"
    echo ""
fi

# Build C# project (if .NET is available)
if command -v dotnet &> /dev/null; then
    echo "Building C# project..."
    dotnet build -c Release
    echo "✓ C# project built"
    echo ""
else
    echo "Warning: .NET SDK not found. Skipping C# build."
    echo "Install .NET 8.0+ from https://dotnet.microsoft.com/download"
    echo ""
fi

echo "=== Setup Complete ==="
echo ""
echo "Try running:"
echo "  python python/example_usage.py"
echo ""
echo "Or see README.md for more information."
