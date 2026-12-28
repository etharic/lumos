using Microsoft.Win32;

namespace RedFilter.Services;

public static class StartupService
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Lumos";
    const string LegacyName = "RedFilter";

    public static bool IsEnabled()
    {
        try { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(Name) != null; }
        catch { return false; }
    }

    public static void Set(bool enabled)
    {
        using var k = Registry.CurrentUser.OpenSubKey(RunKey, true) ?? throw new InvalidOperationException("Unable to open Windows startup registry key.");
        k.DeleteValue(LegacyName, false);
        if (enabled) k.SetValue(Name, $"\"{Environment.ProcessPath}\" --startup");
        else k.DeleteValue(Name, false);
    }
}
