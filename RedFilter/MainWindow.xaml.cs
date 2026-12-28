using System.Windows;
using RedFilter.Core;
using RedFilter.Models;
using RedFilter.Services;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace RedFilter;

public partial class MainWindow : Window
{
    readonly StateController controller;
    readonly SettingsService settingsService;
    readonly ScheduleCoordinator scheduler;
    AppSettings settings;
    Forms.NotifyIcon tray;
    Drawing.Icon trayIcon;
    bool ready, exiting;

    public MainWindow(StateController controller, SettingsService settingsService, AppSettings settings)
    {
        InitializeComponent();
        this.controller = controller;
        this.settingsService = settingsService;
        this.settings = settings;

        PresetBox.Items.Add("Custom");
        foreach (var p in Profiles.BuiltIns.Keys) PresetBox.Items.Add(p);
        PresetBox.SelectedItem = settings.EffectiveProfile;
        LaunchAtLogin.IsChecked = StartupService.IsEnabled();
        ShowAtLogin.IsChecked = settings.ShowAtLogin;
        ScheduleEnabled.IsChecked = settings.EffectiveSchedule.Enabled;
        ScheduleStart.Text = (settings.EffectiveSchedule.Start ?? new TimeSpan(21,0,0)).ToString(@"hh\:mm");
        ScheduleEnd.Text = (settings.EffectiveSchedule.End ?? new TimeSpan(7,0,0)).ToString(@"hh\:mm");

        scheduler = new(controller, settings.EffectiveSchedule);
        scheduler.BoundaryApplied += () => Dispatcher.Invoke(() => { LoadState(controller.Desired); UpdateStatus(); });
        LoadState(controller.Desired);

        controller.Changed += () => Dispatcher.Invoke(UpdateStatus);
        Closing += OnClosing;

        var iconResource = Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/Lumos.ico"))
            ?? throw new InvalidOperationException("Lumos icon resource is missing.");
        using (var iconStream = iconResource.Stream)
        {
            trayIcon = (Drawing.Icon)new Drawing.Icon(iconStream).Clone();
        }
        tray = new() { Icon = trayIcon, Text = "Lumos", Visible = true };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Master On / Off", null, (_,_) => Dispatcher.Invoke(ToggleMaster));
        menu.Items.Add("Settings", null, (_,_) => Dispatcher.Invoke(ShowSettings));
        menu.Items.Add("Emergency reset", null, (_,_) => Dispatcher.Invoke(EmergencyReset));
        menu.Items.Add("Exit", null, (_,_) => Dispatcher.Invoke(() => { exiting = true; Close(); }));
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_,_) => Dispatcher.Invoke(ShowSettings);
        UpdateStatus();
    }

    void LoadState(FilterState s)
    {
        ready = false;
        GrayscaleCheck.IsChecked = s.GrayscaleEnabled;
        ColorNone.IsChecked = s.ColorMode == ColorMode.None;
        ColorRed.IsChecked = s.ColorMode == ColorMode.Red;
        ColorWarm.IsChecked = s.ColorMode == ColorMode.Warmth;
        RedIntensity.Value = s.RedIntensity;
        RedBrightness.Value = s.RedBrightness;
        Warmth.Value = s.Warmth;
        WhitePointCheck.IsChecked = s.WhitePointEnabled;
        WhitePoint.Value = s.WhitePointStrength;
        ready = true;
    }

    FilterState ReadState() => controller.Desired with {
        GrayscaleEnabled = GrayscaleCheck.IsChecked == true,
        ColorMode = ColorRed.IsChecked == true ? ColorMode.Red : ColorWarm.IsChecked == true ? ColorMode.Warmth : ColorMode.None,
        RedIntensity = RedIntensity.Value,
        RedBrightness = RedBrightness.Value,
        Warmth = Warmth.Value,
        WhitePointEnabled = WhitePointCheck.IsChecked == true,
        WhitePointStrength = WhitePoint.Value
    };

    void Commit()
    {
        if (!ready) return;
        try
        {
            controller.Replace(ReadState());
            settings = settings with { SelectedProfile = "Custom", Custom = controller.Desired with { MasterEnabled = false } };
            settingsService.Save(settings);
            if (PresetBox.SelectedItem as string != "Custom") { ready = false; PresetBox.SelectedItem = "Custom"; ready = true; }
            UpdateStatus();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lumos", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void Filter_Changed(object s, RoutedEventArgs e) { if (!ready) return; scheduler.NoteManualOverride(); Commit(); }
    void ColorMode_Changed(object s, RoutedEventArgs e) { if (!ready) return; scheduler.NoteManualOverride(); Commit(); }
    void Slider_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (!ready) return; scheduler.NoteManualOverride(); Commit(); }
    void Master_Click(object s, RoutedEventArgs e) => ToggleMaster();
    public void ToggleMasterFromExternal() => ToggleMaster();

    /// <summary>
    /// External control (see ExternalControlService): moves the same sliders the user drags,
    /// so the change goes through Slider_Changed -> Commit exactly like a manual adjustment.
    /// Only acts while the master is on and the matching filter is selected.
    /// </summary>
    public FilterState HandleExternalCommand(int command, double value)
    {
        var s = controller.Desired;
        if (command == ExternalControlService.CommandSetRedIntensity && s.MasterEnabled && s.ColorMode == ColorMode.Red)
            RedIntensity.Value = Math.Clamp(value, RedIntensity.Minimum, RedIntensity.Maximum);
        else if (command == ExternalControlService.CommandSetWhitePoint && s.MasterEnabled && s.WhitePointEnabled)
            WhitePoint.Value = Math.Clamp(value, WhitePoint.Minimum, WhitePoint.Maximum);
        return controller.Desired;
    }

    void ToggleMaster()
    {
        scheduler.NoteManualOverride();
        try { controller.Set(x => x with { MasterEnabled = !x.MasterEnabled }); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lumos"); }
        UpdateStatus();
    }

    void EmergencyReset()
    {
        try { controller.EmergencyReset(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lumos", MessageBoxButton.OK, MessageBoxImage.Warning); }
        UpdateStatus();
    }
    void Emergency_Click(object s, RoutedEventArgs e) => EmergencyReset();

    void Preset_Changed(object s, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!ready || PresetBox.SelectedItem is not string name) return;
        scheduler.NoteManualOverride();
        try
        {
            var master = controller.Desired.MasterEnabled;
            if (name == "Custom") controller.Replace(settings.EffectiveCustom with { MasterEnabled = master });
            else if (Profiles.BuiltIns.TryGetValue(name, out var profile)) controller.Replace(profile with { MasterEnabled = master });
            else return;

            settings = settings with { SelectedProfile = name };
            settingsService.Save(settings);
            LoadState(controller.Desired);
            UpdateStatus();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Lumos", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    void Schedule_Changed(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        if (!TimeSpan.TryParse(ScheduleStart.Text, out var start) || !TimeSpan.TryParse(ScheduleEnd.Text, out var end)) { MessageBox.Show("Schedule times must use HH:mm.", "Lumos"); return; }
        var sc = new ScheduleSettings(ScheduleEnabled.IsChecked == true, start, end, "Comfortable Reading");
        settings = settings with { Schedule = sc };
        settingsService.Save(settings);
        scheduler.Update(sc);
    }

    void Startup_Changed(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        try
        {
            StartupService.Set(LaunchAtLogin.IsChecked == true);
            settings = settings with { LaunchAtLogin = LaunchAtLogin.IsChecked == true };
            settingsService.Save(settings);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Startup setting"); }
    }

    void Option_Changed(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        settings = settings with { ShowAtLogin = ShowAtLogin.IsChecked == true };
        settingsService.Save(settings);
    }

    void UpdateStatus()
    {
        MasterButton.Content = controller.Desired.MasterEnabled ? "Disable all filters" : "Enable selected filters";
        StatusText.Text = controller.Desired.MasterEnabled ? controller.Status : "Off";
    }

    void ShowSettings() { Show(); WindowState = WindowState.Normal; Activate(); }

    void OnClosing(object? s, System.ComponentModel.CancelEventArgs e)
    {
        if (!exiting) { e.Cancel = true; Hide(); return; }
        scheduler.Dispose();
        tray.Visible = false;
        tray.Dispose();
        trayIcon.Dispose();
        Application.Current.Shutdown();
    }
}
