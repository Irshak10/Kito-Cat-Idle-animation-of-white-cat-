using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Kito.Performance;

/// <summary>One running copy of the real app, held in a scenario. Disposing it closes the app.</summary>
internal sealed class KitoProcess : IDisposable
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(20);

    private static readonly string ExePath = Assembly.GetExecutingAssembly()
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "KitoExe").Value!;

    private readonly Process _process;

    private KitoProcess(Process process, TimeSpan startToVisible)
    {
        _process = process;
        StartToVisible = startToVisible;
    }

    public TimeSpan StartToVisible { get; }

    public TimeSpan CpuTime
    {
        get
        {
            _process.Refresh();
            return _process.TotalProcessorTime;
        }
    }

    /// <summary>The private working set: the memory figure Task Manager shows.</summary>
    public double MemoryMegabytes
    {
        get
        {
            var counters = new MemoryCounters { Size = (uint)Marshal.SizeOf<MemoryCounters>() };
            if (!GetProcessMemoryInfo(_process.Handle, ref counters, counters.Size))
            {
                throw new Win32Exception();
            }

            return counters.PrivateWorkingSetSize / 1024.0 / 1024.0;
        }
    }

    public static async Task<KitoProcess> StartAsync(string scenario)
    {
        var clock = Stopwatch.StartNew();
        var process = Process.Start(ExePath, ["--scenario", scenario]);
        try
        {
            while (!HasVisibleWindow(process))
            {
                if (process.HasExited || clock.Elapsed > StartTimeout)
                {
                    throw new InvalidOperationException($"Kito did not appear in scenario '{scenario}'.");
                }

                await Task.Delay(10);
            }
        }
        catch
        {
            Stop(process);
            throw;
        }

        return new KitoProcess(process, clock.Elapsed);
    }

    /// <summary>Lets Kito run for a while. Fails at once if she closes, instead of at the end.</summary>
    public async Task KeepRunningAsync(TimeSpan duration)
    {
        var exit = _process.WaitForExitAsync();
        if (await Task.WhenAny(exit, Task.Delay(duration)) == exit)
        {
            throw new InvalidOperationException($"Kito was closed during the test (exit code {_process.ExitCode}).");
        }
    }

    public void Dispose() => Stop(_process);

    private static void Stop(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill();
            process.WaitForExit();
        }

        process.Dispose();
    }

    private static bool HasVisibleWindow(Process process)
    {
        var found = false;
        EnumWindows(
            (window, _) =>
            {
                GetWindowThreadProcessId(window, out var owner);
                found = owner == process.Id && IsWindowVisible(window);
                return !found;
            },
            0);
        return found;
    }

    private delegate bool WindowCallback(nint window, nint parameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(WindowCallback callback, nint parameter);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessMemoryInfo(nint process, ref MemoryCounters counters, uint size);

    // PROCESS_MEMORY_COUNTERS_EX2
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryCounters
    {
        public uint Size;
        public uint PageFaultCount;
        public nuint PeakWorkingSetSize;
        public nuint WorkingSetSize;
        public nuint QuotaPeakPagedPoolUsage;
        public nuint QuotaPagedPoolUsage;
        public nuint QuotaPeakNonPagedPoolUsage;
        public nuint QuotaNonPagedPoolUsage;
        public nuint PagefileUsage;
        public nuint PeakPagefileUsage;
        public nuint PrivateUsage;
        public nuint PrivateWorkingSetSize;
        public ulong SharedCommitUsage;
    }
}
