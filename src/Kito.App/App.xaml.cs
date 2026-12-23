using System.Windows;

namespace Kito.App;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private KitoMenu? _menu;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(initiallyOwned: false, @"Local\Kito.SingleInstance", out var isFirst);
        if (!isFirst)
        {
            Shutdown();
            return;
        }

        var window = new KitoWindow();
        _menu = new KitoMenu(window);
        window.MouseRightButtonUp += (_, _) => _menu.Open();
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _menu?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
