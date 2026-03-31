using Microsoft.Win32;

namespace MiniGuard.Services;

public sealed class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "MiniGuard";

    public void SetStartupEnabled(bool enabled)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

        if (key is null)
        {
            return;
        }

        if (enabled)
        {
            string? processPath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(processPath))
            {
                return;
            }

            string command = $"\"{processPath}\" --tray";
            string? current = key.GetValue(AppName) as string;

            if (!string.Equals(current, command, StringComparison.OrdinalIgnoreCase))
            {
                key.SetValue(AppName, command);
            }
        }
        else if (key.GetValue(AppName) is not null)
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
        }
    }
}
