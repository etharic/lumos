using System.Windows;
using RedFilter.Core;
using RedFilter.Platform;
using RedFilter.Services;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace RedFilter;

public partial class App : System.Windows.Application
{
    SingleInstance? single;
    MagnificationRenderer? renderer;
    StateController? controller;
    GlobalHotkeyService? hotkey;
    ExternalControlService? externalControl;
    MainWindow? window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        single = new();
        if (!single.IsOwner) { MessageBox.Show("Lumos is already running."); Shutdown(); return; }

        var settingsService = new SettingsService();
        var settings = settingsService.Load();
        if (settings.LaunchAtLogin && !StartupService.IsEnabled())
        {
            try { StartupService.Set(true); }
            catch { /* Startup registration failure must not prevent Lumos from running. */ }
        }
        var startup = e.Args.Contains("--startup", StringComparer.OrdinalIgnoreCase);
        var initial = settings.RememberedConfiguration with { MasterEnabled = false };

        renderer = new();
        controller = new StateController(renderer, initial);
        window = new MainWindow(controller, settingsService, settings);
        MainWindow = window;
        hotkey = new GlobalHotkeyService(window.ToggleMasterFromExternal);
        try { externalControl = new ExternalControlService(window.HandleExternalCommand); }
        catch { /* The optional control channel must never prevent Lumos from running. */ }

        if (!hotkey.IsRegistered)
            MessageBox.Show("Ctrl + Alt + R is already in use. Lumos remains available from the tray.", "Lumos");

        if (!startup || settings.ShowAtLogin) window.Show(); else window.Hide();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        hotkey?.Dispose();
        externalControl?.Dispose();
        renderer?.Dispose();
        single?.Dispose();
        base.OnExit(e);
    }
}
