namespace WarehouseSimulator.Models;

/// <summary>
/// Represents handedness (left/right side of warehouse)
/// </summary>
public enum Handedness
{
    Left,
    Right
}

/// <summary>
/// Represents a 3D coordinate in the warehouse (handedness, x, y)
/// </summary>
public struct Coordinate : IEquatable<Coordinate>
{
    public Handedness Handedness { get; set; }
    public int X { get; set; }
    public int Y { get; set; }

    public Coordinate(Handedness handedness, int x, int y)
    {
        Handedness = handedness;
        X = x;
        Y = y;
    }

    public static Coordinate Parse(string str)
    {
        // Format: "L,1,2" or "R,3,4"
        var parts = str.Split(',');
        var h = parts[0].Trim().ToUpper() == "L" ? Handedness.Left : Handedness.Right;
        return new Coordinate(h, int.Parse(parts[1]), int.Parse(parts[2]));
    }

    /// <summary>
    /// Calculate Euclidean distance between two coordinates
    /// </summary>
    public double DistanceTo(Coordinate other)
    {
        // If different handedness, add penalty for crossing
        double handPenalty = Handedness != other.Handedness ? 2.0 : 0.0;
        double dx = X - other.X;
        double dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy) + handPenalty;
    }

    public bool Equals(Coordinate other)
    {
        return Handedness == other.Handedness && X == other.X && Y == other.Y;
    }

    public override bool Equals(object? obj)
    {
        return obj is Coordinate other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Handedness, X, Y);
    }

    public static bool operator ==(Coordinate left, Coordinate right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Coordinate left, Coordinate right)
    {
        return !left.Equals(right);
    }

    public override string ToString() => $"({(Handedness == Handedness.Left ? "L" : "R")},{X},{Y})";
}
