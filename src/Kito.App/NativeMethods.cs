using System.ComponentModel;
using System.Runtime.InteropServices;
using Kito.Core;

namespace Kito.App;

/// <summary>All Win32 calls.</summary>
internal static class NativeMethods
{
    private const int ExtendedStyleIndex = -20;
    private const nint ToolWindowStyle = 0x00000080;
    private const nint NoActivateStyle = 0x08000000;
    private const uint NearestMonitor = 2;
    private const int SettingChangeMessage = 0x001A;
    private const int DisplayChangeMessage = 0x007E;
    private const int DpiChangedMessage = 0x02E0;
    private const nint WorkAreaSetting = 0x002F;

    /// <summary>Keeps the window out of Alt+Tab and stops clicks from giving it the keyboard focus.</summary>
    public static void MakeToolWindowWithoutFocus(nint window)
    {
        var style = GetWindowLongPtr(window, ExtendedStyleIndex);
        SetWindowLongPtr(window, ExtendedStyleIndex, style | ToolWindowStyle | NoActivateStyle);
    }

    /// <summary>The work area, in physical pixels, of the monitor nearest to the window.</summary>
    public static ScreenArea GetWorkArea(nint window)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromWindow(window, NearestMonitor), ref info))
        {
            throw new Win32Exception();
        }

        return new ScreenArea(info.WorkArea.Left, info.WorkArea.Top, info.WorkArea.Right, info.WorkArea.Bottom);
    }

    public static bool IsScreenLayoutChange(int message, nint wParam) =>
        message is DisplayChangeMessage or DpiChangedMessage
        || (message == SettingChangeMessage && wParam == WorkAreaSetting);

    [DllImport("user32.dll")]
    public static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern nint GetWindowLongPtr(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect WorkArea;
        public uint Flags;
    }
}
