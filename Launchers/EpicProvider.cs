using System.Text.Json;
using GameSync.Core;
using GameSync.Games;

namespace GameSync.Launchers;

sealed class EpicProvider : IGameProvider
{
    static readonly string ManifestsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");

    public Launcher Launcher => Launcher.Epic;

    public IReadOnlyList<Game> GetInstalledGames()
    {
        var games = new List<Game>();
        if (!Directory.Exists(ManifestsPath)) return games;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(ManifestsPath, "*.item"))
        {
            EpicManifest manifest;
            try
            {
                manifest = EpicManifest.Parse(File.ReadAllText(file));
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                Log.Write($"Epic: no se pudo leer {file}: {ex.Message}");
                continue;
            }

            var label = manifest.DisplayName ?? Path.GetFileName(file);
            if (manifest.RejectionReason is { } reason)
            {
                Log.Write($"Epic: se descarta {label}, {reason}");
                continue;
            }
            if (!Directory.Exists(manifest.InstallLocation))
            {
                Log.Write($"Epic: se descarta {label}, no existe {manifest.InstallLocation}");
                continue;
            }
            if (!seen.Add(manifest.AppName!)) continue;

            var exe = manifest.LaunchExecutable is { Length: > 0 } relative
                ? Path.Combine(manifest.InstallLocation!, relative.Replace('/', '\\'))
                : null;

            games.Add(new Game
            {
                Id = $"epic:{manifest.AppName}",
                Name = manifest.DisplayName!,
                Launcher = Launcher,
                Launch = new UriLaunch(manifest.LaunchUri),
                InstallPath = manifest.InstallLocation,
                IconPath = exe != null && File.Exists(exe) ? exe : null,
            });
        }
        return games;
    }
}

sealed record EpicManifest
{
    public string? DisplayName { get; init; }
    public string? AppName { get; init; }
    public string? MainGameAppName { get; init; }
    public string? InstallLocation { get; init; }
    public string? LaunchExecutable { get; init; }
    public string? CatalogNamespace { get; init; }
    public string? CatalogItemId { get; init; }
    public IReadOnlyList<string> AppCategories { get; init; } = [];
    public bool IsIncompleteInstall { get; init; }

    public string LaunchUri =>
        $"com.epicgames.launcher://apps/{Uri.EscapeDataString(CatalogNamespace!)}%3A{Uri.EscapeDataString(CatalogItemId!)}%3A{Uri.EscapeDataString(AppName!)}?action=launch&silent=true";

    public string? RejectionReason
    {
        get
        {
            if (string.IsNullOrEmpty(DisplayName) || string.IsNullOrEmpty(AppName) || string.IsNullOrEmpty(InstallLocation)
                || string.IsNullOrEmpty(CatalogNamespace) || string.IsNullOrEmpty(CatalogItemId))
                return "manifiesto incompleto";
            if (IsIncompleteInstall) return "instalación incompleta";
            if (!string.IsNullOrEmpty(MainGameAppName) && !string.Equals(MainGameAppName, AppName, StringComparison.OrdinalIgnoreCase))
                return $"es contenido adicional de {MainGameAppName}";
            if (AppCategories.Count > 0)
            {
                return AppCategories.Contains("games", StringComparer.OrdinalIgnoreCase)
                    ? null
                    : $"categorías {string.Join(", ", AppCategories)}";
            }
            return DisplayName.Contains("Unreal Engine", StringComparison.OrdinalIgnoreCase) ? "es Unreal Engine" : null;
        }
    }

    public static EpicManifest Parse(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true });
        var root = doc.RootElement;
        return new EpicManifest
        {
            DisplayName = GetString(root, "DisplayName"),
            AppName = GetString(root, "AppName"),
            MainGameAppName = GetString(root, "MainGameAppName"),
            InstallLocation = GetString(root, "InstallLocation"),
            LaunchExecutable = GetString(root, "LaunchExecutable"),
            CatalogNamespace = GetString(root, "CatalogNamespace"),
            CatalogItemId = GetString(root, "CatalogItemId"),
            AppCategories = root.TryGetProperty("AppCategories", out var cats) && cats.ValueKind == JsonValueKind.Array
                ? [.. cats.EnumerateArray().Where(c => c.ValueKind == JsonValueKind.String).Select(c => c.GetString()!)]
                : [],
            IsIncompleteInstall = root.TryGetProperty("bIsIncompleteInstall", out var incomplete) && incomplete.ValueKind == JsonValueKind.True,
        };
    }

    static string? GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
