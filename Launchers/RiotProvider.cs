using System.Text.Json;
using System.Text.RegularExpressions;
using GameSync.Core;
using GameSync.Games;
using Microsoft.Win32;

namespace GameSync.Launchers;

sealed partial class RiotProvider : IGameProvider
{
    static readonly string RiotData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Riot Games");

    static readonly Dictionary<string, string> KnownNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["valorant"] = "VALORANT",
        ["league_of_legends"] = "League of Legends",
        ["teamfighttactics"] = "Teamfight Tactics",
        ["bacon"] = "Legends of Runeterra",
        ["lion"] = "2XKO",
    };

    public Launcher Launcher => Launcher.Riot;

    public IReadOnlyList<Game> GetInstalledGames()
    {
        var games = new List<Game>();
        var metadata = Path.Combine(RiotData, "Metadata");
        if (!Directory.Exists(metadata)) return games;

        var installsJson = TryReadText(Path.Combine(RiotData, "RiotClientInstalls.json"));
        foreach (var productDir in Directory.EnumerateDirectories(metadata))
        {
            var productId = Path.GetFileName(productDir);
            var settingsFile = Path.Combine(productDir, productId + ".product_settings.yaml");
            if (!File.Exists(settingsFile)) continue;

            var dot = productId.LastIndexOf('.');
            if (dot <= 0 || dot == productId.Length - 1) continue;
            var product = productId[..dot];
            var patchline = productId[(dot + 1)..];

            var installPath = FileNames.NormalizeDirectory(ParseInstallPath(TryReadText(settingsFile) ?? ""));
            if (installPath == null || !Directory.Exists(installPath) || !Directory.EnumerateFileSystemEntries(installPath).Any())
            {
                Log.Write($"Riot: se descarta {productId}, no está instalado en {installPath ?? "?"}");
                continue;
            }

            var client = installsJson == null ? null : ResolveClient(installsJson, installPath);
            if (client == null || !File.Exists(client))
            {
                Log.Write($"Riot: se descarta {productId}, no se encontró RiotClientServices.exe");
                continue;
            }

            var name = ReadUninstallDisplayName(productId) ?? KnownNames.GetValueOrDefault(product) ?? product;
            if (!string.Equals(patchline, "live", StringComparison.OrdinalIgnoreCase)) name += $" ({patchline.ToUpperInvariant()})";

            var ico = Path.Combine(productDir, productId + ".ico");
            games.Add(new Game
            {
                Id = $"riot:{productId}",
                Name = name,
                Launcher = Launcher,
                Launch = new ExecutableLaunch(client, $"--launch-product={product} --launch-patchline={patchline}", Path.GetDirectoryName(client)),
                InstallPath = installPath,
                IconPath = File.Exists(ico) ? ico : ExeHeuristics.FindBestExe(installPath, [product, name]),
            });
        }
        return games;
    }

    static string? ParseInstallPath(string yaml)
    {
        var match = InstallPathRegex().Match(yaml);
        return match.Success ? match.Groups["path"].Value.Trim() : null;
    }

    static string? ResolveClient(string installsJson, string installPath)
    {
        try
        {
            using var doc = JsonDocument.Parse(installsJson);
            var root = doc.RootElement;
            if (root.TryGetProperty("associated_client", out var associated) && associated.ValueKind == JsonValueKind.Object)
            {
                foreach (var entry in associated.EnumerateObject())
                {
                    if (entry.Value.ValueKind == JsonValueKind.String && FileNames.PathsEqual(entry.Name, installPath))
                        return FullPath(entry.Value.GetString());
                }
            }
            foreach (var key in new[] { "rc_live", "rc_default" })
            {
                if (root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String) return FullPath(value.GetString());
            }
        }
        catch (JsonException ex)
        {
            Log.Write($"Riot: RiotClientInstalls.json inválido: {ex.Message}");
        }
        return null;
    }

    static string? FullPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            return Path.GetFullPath(path);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    static string? ReadUninstallDisplayName(string productId)
    {
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Riot Game " + productId);
            if (key?.GetValue("DisplayName") is string { Length: > 0 } name) return name.Trim();
        }
        return null;
    }

    static string? TryReadText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [GeneratedRegex("""^product_install_full_path:\s*"?(?<path>[^"\r\n]+)"?\s*$""", RegexOptions.Multiline)]
    private static partial Regex InstallPathRegex();
}
