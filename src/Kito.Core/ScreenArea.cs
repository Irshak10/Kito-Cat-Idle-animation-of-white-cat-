namespace Kito.Core;

/// <summary>The part of a monitor not covered by the taskbar.</summary>
public readonly record struct ScreenArea(double Left, double Top, double Right, double Bottom);
