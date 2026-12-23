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
    private const ushort GenericDesktopUsagePage = 0x01;
    private const ushort KeyboardUsage = 0x06;
    private const uint ReceiveInBackground = 0x00000100;

    /// <summary>WM_INPUT: Windows sends it for every key that goes down or up.</summary>
    public const int KeyEventMessage = 0x00FF;

    /// <summary>
    /// Asks Windows to announce key events, also while other applications are active. Unlike a keyboard hook,
    /// this cannot delay typing. The announcement itself does not say which key was used.
    /// </summary>
    public static void ListenForKeyEvents(nint window)
    {
        RawInputDevice[] keyboard =
        [
            new() { UsagePage = GenericDesktopUsagePage, Usage = KeyboardUsage, Flags = ReceiveInBackground, Target = window },
        ];
        if (!RegisterRawInputDevices(keyboard, 1, (uint)Marshal.SizeOf<RawInputDevice>()))
        {
            throw new Win32Exception();
        }
    }

    public static TimeSpan GetTimeSinceInput()
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info))
        {
            throw new Win32Exception("The time of the last input is not available.");
        }

        // Unsigned subtraction stays correct when the millisecond counter wraps around after 49 days.
        return TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time));
    }

    /// <summary>True while a full-screen application, game or presentation is running. False if Windows cannot tell.</summary>
    public static bool IsFullScreenAppActive()
    {
        const int fullScreenApp = 2;
        const int fullScreenGame = 3;
        const int presentation = 4;

        return SHQueryUserNotificationState(out var state) == 0
            && state is fullScreenApp or fullScreenGame or presentation;
    }

    /// <summary>The cursor in physical pixels, or null while it is unavailable, such as on the lock screen.</summary>
    public static Position? GetCursorPosition() =>
        GetCursorPos(out var point) ? new Position(point.X, point.Y) : null;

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

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out CursorPoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public nint Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPoint
    {
        public int X;
        public int Y;
    }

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
