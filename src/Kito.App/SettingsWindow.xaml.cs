using System.Security;
using System.Windows;
using System.Windows.Controls;
using Kito.Core;

namespace Kito.App;

/// <summary>Lets the user change the settings. Every change takes effect immediately.</summary>
public partial class SettingsWindow : Window
{
    private const int NightStepMinutes = 30;

    private static readonly int[] ReminderMinutes = [15, 30, 45, 60, 90, 120, 180];

    private readonly Action<KitoSettings> _apply;

    public SettingsWindow(KitoSettings settings, Action<KitoSettings> apply)
    {
        InitializeComponent();
        _apply = apply;

        Fill(SizeBox, Enum.GetValues<KitoSize>(), settings.Size, size => size.ToString());
        OnTopBox.IsChecked = settings.AlwaysOnTop;
        FullScreenBox.IsChecked = settings.HideDuringFullScreen;
        AutostartBox.IsChecked = Autostart.IsOn;

        var times = Enumerable.Range(0, 24 * 60 / NightStepMinutes).Select(step => TimeOnly.MinValue.AddMinutes(step * NightStepMinutes)).ToArray();
        Fill(NightStartBox, times, settings.NightStart, time => time.ToString("HH:mm"));
        Fill(NightEndBox, times, settings.NightEnd, time => time.ToString("HH:mm"));

        BreakBox.IsChecked = settings.BreakReminder.IsOn;
        WaterBox.IsChecked = settings.WaterReminder.IsOn;
        Fill(BreakMinutesBox, ReminderMinutes, settings.BreakReminder.Minutes, FormatMinutes);
        Fill(WaterMinutesBox, ReminderMinutes, settings.WaterReminder.Minutes, FormatMinutes);

        // Connected last, so that filling in the current values does not count as a change.
        foreach (var box in new[] { OnTopBox, FullScreenBox, BreakBox, WaterBox })
        {
            box.Click += (_, _) => Apply();
        }

        foreach (var box in new[] { SizeBox, NightStartBox, NightEndBox, BreakMinutesBox, WaterMinutesBox })
        {
            box.SelectionChanged += (_, _) => Apply();
        }

        AutostartBox.Click += (_, _) => ApplyAutostart();
    }

    /// <summary>Follows a change made in the menu while this window is open.</summary>
    public void ShowAlwaysOnTop(bool isOn) => OnTopBox.IsChecked = isOn;

    private static string FormatMinutes(int minutes) => $"{minutes} minutes";

    /// <summary>Fills a list. A value from the settings file that is not a usual choice is offered as well.</summary>
    private static void Fill<T>(ComboBox box, IEnumerable<T> choices, T selected, Func<T, string> format)
    {
        foreach (var choice in choices.Append(selected).Distinct().Order())
        {
            box.Items.Add(new ComboBoxItem { Content = format(choice), Tag = choice, IsSelected = Equals(choice, selected) });
        }
    }

    private static T Selected<T>(ComboBox box) => (T)((ComboBoxItem)box.SelectedItem).Tag;

    private void Apply() => _apply(new KitoSettings
    {
        Size = Selected<KitoSize>(SizeBox),
        AlwaysOnTop = OnTopBox.IsChecked == true,
        HideDuringFullScreen = FullScreenBox.IsChecked == true,
        NightStart = Selected<TimeOnly>(NightStartBox),
        NightEnd = Selected<TimeOnly>(NightEndBox),
        BreakReminder = new ReminderSettings(BreakBox.IsChecked == true, Selected<int>(BreakMinutesBox)),
        WaterReminder = new ReminderSettings(WaterBox.IsChecked == true, Selected<int>(WaterMinutesBox)),
    });

    private void ApplyAutostart()
    {
        try
        {
            Autostart.Set(AutostartBox.IsChecked == true);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show(this, "Windows did not allow this change.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            AutostartBox.IsChecked = Autostart.IsOn;
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
