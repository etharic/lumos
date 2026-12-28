using RedFilter.Core;

namespace RedFilter.Models;

public enum ColorMode { None, Red, Warmth }

public sealed record FilterState(
    bool MasterEnabled = false,
    bool GrayscaleEnabled = false,
    ColorMode ColorMode = ColorMode.None,
    double RedIntensity = 100,
    double RedBrightness = 75,
    double Warmth = 50,
    bool WhitePointEnabled = false,
    double WhitePointStrength = 50,
    int AlgorithmVersion = 1)
{
    public FilterState Validated() => this with {
        RedIntensity=Math.Clamp(RedIntensity,0,100), RedBrightness=Math.Clamp(RedBrightness,0,100),
        Warmth=Math.Clamp(Warmth,0,100), WhitePointStrength=Math.Clamp(WhitePointStrength,0,100),
        AlgorithmVersion=Math.Max(1,AlgorithmVersion)
    };
}

public sealed record ScheduleSettings(bool Enabled=false, TimeSpan? Start=null, TimeSpan? End=null, string Profile="Comfortable Reading");

public sealed record AppSettings(
    int SchemaVersion = 4,
    FilterState? Custom = null,
    string SelectedProfile = "Custom",
    bool LaunchAtLogin = true,
    bool ShowAtLogin = false,
    ScheduleSettings? Schedule = null)
{
    public FilterState EffectiveCustom => (Custom ?? new FilterState()).Validated() with { MasterEnabled = false };
    public ScheduleSettings EffectiveSchedule => Schedule ?? new ScheduleSettings();
    public string EffectiveProfile => SelectedProfile == "Custom" || Profiles.BuiltIns.ContainsKey(SelectedProfile) ? SelectedProfile : "Custom";
    public FilterState RememberedConfiguration => EffectiveProfile != "Custom" && Profiles.BuiltIns.TryGetValue(EffectiveProfile, out var profile)
        ? profile.Validated() with { MasterEnabled = false }
        : EffectiveCustom;
}
