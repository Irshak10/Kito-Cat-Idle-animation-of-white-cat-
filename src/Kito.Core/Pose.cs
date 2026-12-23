namespace Kito.Core;

/// <summary>Head frames, in the order they appear in Head.txt.</summary>
public enum HeadFrame
{
    Open,
    HalfClosed,
    Closed,
    EarTwitch,
    LookLeft,
    LookRight,
}

/// <summary>
/// What Kito looks like at one moment. While <see cref="Roll"/> has a value, that full-body frame replaces
/// the separate tail, body and head.
/// </summary>
/// <param name="HeadDrop">How far the head is lowered, in sprite pixels.</param>
public readonly record struct Pose(int Tail, int Body, HeadFrame Head, int HeadDrop, int? Roll = null);
