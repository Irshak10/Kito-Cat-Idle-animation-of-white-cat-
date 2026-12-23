using System.Windows;

namespace Kito.App;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private KitoMenu? _menu;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var scenario = ReadScenario(e.Args);

        // Performance tests run several scenarios side by side, also while the user's own Kito is running.
        if (scenario is null && !IsFirstInstance())
        {
            Shutdown();
            return;
        }

        var window = new KitoWindow();
        _menu = new KitoMenu(window);
        window.MouseRightButtonUp += (_, _) => _menu.Open();
        window.Show();

        if (scenario is { } name)
        {
            await window.HoldAsync(name);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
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
}
