namespace Kito.Core;

/// <summary>Notices when the cursor moves near Kito, and how fast.</summary>
internal sealed class CursorWatcher
{
    private const double NearDistance = 260;
    private const double FastDistancePerTick = 110;
    private const int InterestTicks = 3 * Behaviour.TicksPerSecond;

    private Position? _last;
    private int _interest;

    /// <summary>The cursor moved near Kito within the last few seconds and is still near.</summary>
    public bool IsInteresting => _interest > 0;

    public bool PassedFast { get; private set; }

    public void Advance(Position? cursor, Position kito)
    {
        var moved = cursor is { } now && _last is { } before ? now.DistanceTo(before) : 0;
        var isNear = cursor?.DistanceTo(kito) <= NearDistance;
        var wasNear = _last?.DistanceTo(kito) <= NearDistance;
        _last = cursor;

        PassedFast = moved >= FastDistancePerTick && (isNear || wasNear);
        if (!isNear)
        {
            _interest = 0;
        }
        else if (moved > 0)
        {
            _interest = InterestTicks;
        }
        else if (_interest > 0)
        {
            _interest--;
        }
    }
}
