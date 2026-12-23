using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Kito.Core;

namespace Kito.App;

public partial class App : Application
{
    private static readonly TimeSpan SaveInterval = TimeSpan.FromMinutes(5);

    private Mutex? _singleInstance;
    private KitoWindow? _window;
    private KitoMenu? _menu;
    private SettingsWindow? _settingsWindow;

    /// <summary>Where Kito's memory is kept, or null when nothing is saved, as in performance tests.</summary>
    internal string? DataPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kito", "settings.json");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var scenario = ReadScenario(e.Args);

        // Performance tests run several scenarios side by side, also while the user's own Kito is running.
        if (scenario is not null)
        {
            DataPath = null;
        }
        else if (!IsFirstInstance())
        {
            Shutdown();
            return;
        }

        _window = new KitoWindow(DataPath is null ? new SavedData() : SavedData.Load(DataPath), scenario);
        _menu = new KitoMenu(_window, ChangeSettings, OpenSettings, Save);
        _window.MouseRightButtonUp += (_, _) => _menu.Open();
        _window.Show();

        var saveTimer = new DispatcherTimer { Interval = SaveInterval };
        saveTimer.Tick += (_, _) => Save();
        saveTimer.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Save();
        _menu?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    private static Scenario? ReadScenario(string[] args) => args switch
    {
        [] => null,
        ["--scenario", var name] => Enum.Parse<Scenario>(name, ignoreCase: true),
        _ => throw new ArgumentException($"Unknown arguments: {string.Join(' ', args)}"),
    };

    private bool IsFirstInstance()
    {
        _singleInstance = new Mutex(initiallyOwned: false, @"Local\Kito.SingleInstance", out var isFirst);
        return isFirst;
    }

    private void ChangeSettings(KitoSettings settings)
    {
        _window!.Settings = settings;
        _settingsWindow?.ShowAlwaysOnTop(settings.AlwaysOnTop);
        Save();
    }

    private void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_window!.Settings, ChangeSettings);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }

        _settingsWindow.Activate();
    }

    private void Save()
    {
        if (_window is null || DataPath is null)
        {
            return;
        }

        try
        {
            _window.GetSavedData().Save(DataPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Not worth disturbing the user: Kito works without it, and the next save tries again.
            Trace.TraceWarning($"Kito could not save her data: {exception.Message}");
        }
    }
}
