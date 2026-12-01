using System.Globalization;
using GameSync.Core;
using GameSync.Games;
using Microsoft.Win32;

namespace GameSync.Launchers;

sealed class SteamProvider : IGameProvider
{
    const int StateFullyInstalled = 4;

    static readonly HashSet<string> GameTypes = new(StringComparer.OrdinalIgnoreCase) { "game", "demo", "mod" };

    static readonly HashSet<uint> KnownNonGames = [228980, 250820, 243730, 243750, 1070560, 1391110, 1628350];

    static readonly string[] CoverFiles = ["library_600x900.jpg", "library_capsule.jpg", "library_header.jpg", "header.jpg"];

    readonly string? steamPath;
    readonly IReadOnlyList<string> extraLibraries;

    public SteamProvider(IEnumerable<string>? extraLibraries = null)
    {
        steamPath = FindSteamPath();
        this.extraLibraries = extraLibraries?.ToList() ?? [];
    }

    public Launcher Launcher => Launcher.Steam;

    static string? FindSteamPath()
    {
        var user = FileNames.NormalizeDirectory(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string);
        var machine = FileNames.NormalizeDirectory(
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath", null) as string
            ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam", "InstallPath", null) as string);

        var path = FileNames.PathsEqual(user, machine) ? machine : user ?? machine;
        return path != null && Directory.Exists(path) ? path : null;
    }

    public IReadOnlyList<string> GetLibraryFolders()
    {
        var candidates = new List<string>();
        if (steamPath != null)
        {
            candidates.Add(Path.Combine(steamPath, "steamapps"));
            var libraryFile = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(libraryFile))
            {
                try
                {
                    foreach (var folder in VdfTextParser.ParseFile(libraryFile)["libraryfolders"]?.Children ?? [])
                    {
                        if (folder.GetString("path") is { } libraryPath) candidates.Add(Path.Combine(libraryPath, "steamapps"));
                    }
                }
                catch (IOException ex)
                {
                    Log.Write($"Steam: no se pudo leer libraryfolders.vdf: {ex.Message}");
                }
            }
        }

        foreach (var extra in extraLibraries)
        {
            if (FileNames.NormalizeDirectory(extra) is not { } normalized) continue;
            var isSteamApps = string.Equals(Path.GetFileName(normalized), "steamapps", StringComparison.OrdinalIgnoreCase);
            candidates.Add(isSteamApps ? normalized : Path.Combine(normalized, "steamapps"));
        }

        return candidates
            .Select(FileNames.NormalizeDirectory)
            .OfType<string>()
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<Game> GetInstalledGames()
    {
        var manifests = new Dictionary<uint, AppManifest>();
        foreach (var library in GetLibraryFolders())
        {
            foreach (var manifest in ReadManifests(library)) manifests.TryAdd(manifest.AppId, manifest);
        }

        var appInfo = LoadAppInfo([.. manifests.Keys]);
        var games = new List<Game>();
        foreach (var manifest in manifests.Values)
        {
            var info = appInfo?.GetValueOrDefault(manifest.AppId);
            var type = info?.Path("common", "type")?.Value;
            if (type != null && !GameTypes.Contains(type))
            {
                Log.Write($"Steam: se descarta {manifest.Name} ({manifest.AppId}), tipo '{type}'");
                continue;
            }
            if (type == null && KnownNonGames.Contains(manifest.AppId))
            {
                Log.Write($"Steam: se descarta {manifest.Name} ({manifest.AppId}), no es un juego");
                continue;
            }

            var installPath = Path.Combine(manifest.LibraryPath, "common", manifest.InstallDir);
            games.Add(new Game
            {
                Id = $"steam:{manifest.AppId}",
                Name = manifest.Name,
                Launcher = Launcher,
                Launch = new UriLaunch($"steam://rungameid/{manifest.AppId}"),
                InstallPath = installPath,
                IconPath = ResolveIcon(manifest, info, installPath),
                CoverImagePath = FindCover(manifest.AppId),
            });
        }
        return games;
    }

    static IEnumerable<AppManifest> ReadManifests(string library)
    {
        List<string> files;
        try
        {
            files = Directory.EnumerateFiles(library, "appmanifest_*.acf").ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"Steam: no se pudo listar {library}: {ex.Message}");
            yield break;
        }

        foreach (var file in files)
        {
            KeyValue? state;
            try
            {
                state = VdfTextParser.ParseFile(file)["AppState"];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Write($"Steam: no se pudo leer {file}: {ex.Message}");
                continue;
            }

            if (state == null
                || !uint.TryParse(state.GetString("appid"), CultureInfo.InvariantCulture, out var appId)
                || state.GetString("name") is not { Length: > 0 } name
                || state.GetString("installdir") is not { Length: > 0 } installDir)
                continue;

            _ = uint.TryParse(state.GetString("StateFlags"), CultureInfo.InvariantCulture, out var stateFlags);
            if ((stateFlags & StateFullyInstalled) == 0)
            {
                Log.Write($"Steam: se descarta {name} ({appId}), no está instalado del todo");
                continue;
            }
            if (state.GetString("LastOwner") == "0")
            {
                Log.Write($"Steam: se descarta {name} ({appId}), está instalado como dependencia");
                continue;
            }

            yield return new AppManifest(appId, name, installDir, library);
        }
    }

    Dictionary<uint, KeyValue>? LoadAppInfo(HashSet<uint> appIds)
    {
        if (steamPath == null || appIds.Count == 0) return null;
        var path = Path.Combine(steamPath, "appcache", "appinfo.vdf");
        if (!File.Exists(path)) return null;
        try
        {
            return SteamAppInfo.ReadFile(path, appIds);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or IndexOutOfRangeException or OverflowException)
        {
            Log.Write($"Steam: no se pudo leer appinfo.vdf: {ex.Message}");
            return null;
        }
    }

    string? ResolveIcon(AppManifest manifest, KeyValue? info, string installPath)
    {
        if (steamPath != null && info?.Path("common", "clienticon")?.Value is { Length: > 0 } clientIcon)
        {
            var ico = Path.Combine(steamPath, "steam", "games", clientIcon + ".ico");
            if (File.Exists(ico)) return ico;
        }
        return FindLaunchExecutable(info, installPath)
            ?? ExeHeuristics.FindBestExe(installPath, [manifest.Name, manifest.InstallDir]);
    }

    static string? FindLaunchExecutable(KeyValue? info, string installPath)
    {
        var entries = info?.Path("config", "launch")?.Children
            .Where(e => e.Path("config", "oslist")?.Value is not { Length: > 0 } os || os.Contains("windows", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => string.Equals(e.GetString("type"), "default", StringComparison.OrdinalIgnoreCase) ? 0 : 1);

        foreach (var entry in entries ?? Enumerable.Empty<KeyValue>())
        {
            var executable = entry.GetString("executable");
            if (string.IsNullOrWhiteSpace(executable) || !executable.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
            var candidate = Path.Combine(installPath, executable.Replace('/', '\\').TrimStart('\\'));
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    string? FindCover(uint appId)
    {
        if (steamPath == null) return null;
        var cacheDir = Path.Combine(steamPath, "appcache", "librarycache", appId.ToString(CultureInfo.InvariantCulture));
        if (!Directory.Exists(cacheDir)) return null;

        try
        {
            foreach (var file in CoverFiles)
            {
                var direct = Path.Combine(cacheDir, file);
                if (File.Exists(direct)) return direct;
                var nested = Directory.EnumerateFiles(cacheDir, file, SearchOption.AllDirectories).FirstOrDefault();
                if (nested != null) return nested;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return null;
    }

    sealed record AppManifest(uint AppId, string Name, string InstallDir, string LibraryPath);
}
