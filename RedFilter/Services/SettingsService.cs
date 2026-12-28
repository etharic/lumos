using System.IO;
using System.Text.Json;
using RedFilter.Models;
using RedFilter.Core;

namespace RedFilter.Services;

public sealed class SettingsService
{
    readonly string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lumos");
    readonly string legacyDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RedFilter");
    string PathName => Path.Combine(dir, "settings.json");
    string LegacyPath => Path.Combine(legacyDir, "settings.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            MigrateLegacySettings();
            if (!File.Exists(PathName)) return new();
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PathName), Options);
            if (settings is null) return new();
            var selectedProfile = settings.EffectiveProfile;
            if (settings.SchemaVersion < 4 && selectedProfile == "Custom")
            {
                var custom = settings.EffectiveCustom;
                var match = Profiles.BuiltIns.FirstOrDefault(p =>
                    p.Value.Validated() with { MasterEnabled = false } == custom);
                if (!string.IsNullOrEmpty(match.Key)) selectedProfile = match.Key;
            }
            return settings with {
                SchemaVersion = 4,
                Custom = settings.EffectiveCustom,
                SelectedProfile = selectedProfile,
                Schedule = settings.EffectiveSchedule
            };
        }
        catch { return new(); }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(dir);
        var normalized = settings with {
            SchemaVersion = 4,
            Custom = settings.EffectiveCustom,
            SelectedProfile = settings.EffectiveProfile,
            Schedule = settings.EffectiveSchedule
        };
        var tmp = PathName + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(normalized, Options));
        File.Move(tmp, PathName, true);
    }

    void MigrateLegacySettings()
    {
        if (File.Exists(PathName) || !File.Exists(LegacyPath)) return;
        Directory.CreateDirectory(dir);
        File.Copy(LegacyPath, PathName, false);
    }
}
