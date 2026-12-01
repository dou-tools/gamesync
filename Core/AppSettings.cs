using System.Text.Json;
using System.Text.Json.Serialization;
using GameSync.Games;

namespace GameSync.Core;

enum Language { Auto, Spanish, English }

sealed class AppSettings
{
    public string ShortcutsPath { get; set; } = "";
    public List<string> ExtraSteamLibraries { get; set; } = [];
    public Dictionary<Launcher, bool> Launchers { get; set; } = Enum.GetValues<Launcher>().ToDictionary(l => l, _ => true);
    public Language Language { get; set; } = Language.Auto;
    public bool TrayHintShown { get; set; }

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public bool IsEnabled(Launcher launcher) => !Launchers.TryGetValue(launcher, out var enabled) || enabled;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Json);
                if (loaded != null) return loaded.Normalized();
            }
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo leer config.json, se usan los valores por defecto: {ex.Message}");
        }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(AppPaths.Data);
        File.WriteAllText(AppPaths.SettingsFile, JsonSerializer.Serialize(this, Json));
    }

    public AppSettings Clone() =>
        JsonSerializer.Deserialize<AppSettings>(JsonSerializer.Serialize(this, Json), Json)!;

    AppSettings Normalized()
    {
        ShortcutsPath ??= "";
        ExtraSteamLibraries = ExtraSteamLibraries?.Select(p => p.Trim()).Where(p => p.Length > 0).ToList() ?? [];
        Launchers ??= [];
        return this;
    }
}
