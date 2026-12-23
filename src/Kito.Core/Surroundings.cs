namespace Kito.Core;

public readonly record struct Position(double X, double Y)
{
    public double DistanceTo(Position other) => Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2));
}

/// <summary>Everything Kito notices during one tick. Distances are in device-independent pixels.</summary>
public readonly record struct Surroundings
{
    public required DateTimeOffset Now { get; init; }

    /// <summary>Time since the user last used the mouse or keyboard.</summary>
    public TimeSpan SinceInput { get; init; }

    /// <summary>The middle of Kito's picture.</summary>
    public Position Kito { get; init; }

    /// <summary>Null when the cursor is not being watched.</summary>
    public Position? Cursor { get; init; }

    /// <summary>How many times a key went down or up. Which key is never known.</summary>
    public int KeyEvents { get; init; }

    public bool IsHeld { get; init; }

    public bool IsFalling { get; init; }

    public bool WasPetted { get; init; }

    public bool AtLeftEdge { get; init; }

    public bool AtRightEdge { get; init; }
}
