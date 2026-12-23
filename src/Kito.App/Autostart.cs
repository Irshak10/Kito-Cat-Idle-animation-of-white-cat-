using Microsoft.Win32;

namespace Kito.App;

/// <summary>Whether Kito starts with Windows, for the current user only. Windows itself stores the choice.</summary>
internal static class Autostart
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Kito";

    public static bool IsOn
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) is not null;
        }
    }

    public static void Set(bool isOn)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        if (isOn)
        {
            key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
