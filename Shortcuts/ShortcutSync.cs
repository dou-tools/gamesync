using System.Runtime.InteropServices;
using System.Text;
using GameSync.Core;
using GameSync.Games;

namespace GameSync.Shortcuts;

sealed record ShortcutSyncResult(
    IReadOnlyList<string> Added,
    IReadOnlyList<string> Updated,
    IReadOnlyList<string> Removed,
    IReadOnlyList<string> Skipped,
    IReadOnlyList<string> Errors,
    int UnchangedCount);

static class ShortcutSync
{
    const string MarkerSection = "GameSync";
    const string LinkMarker = " · GameSync";
    const string LinkSeparator = " · ";

    public static ShortcutSyncResult Run(IEnumerable<Game> games, string folder, IReadOnlySet<Launcher> protectedLaunchers)
    {
        folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(folder);

        var owned = FindOwnedShortcuts(folder);
        var written = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string> added = [], updated = [], removed = [], skipped = [], errors = [];
        var unchanged = 0;

        foreach (var game in games.OrderBy(g => g.Launcher).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var baseName = FileNames.ToSafeFileName(game.Name);
            if (!usedNames.Add(baseName))
            {
                baseName = FileNames.ToSafeFileName($"{game.Name} ({game.Launcher.DisplayName()})");
                usedNames.Add(baseName);
            }

            var path = Path.Combine(folder, baseName + (game.Launch is UriLaunch ? ".url" : ".lnk"));
            var exists = File.Exists(path);
            if (exists && !owned.ContainsKey(path) && !LaunchesSame(path, game))
            {
                skipped.Add(Lang.T($"{game.Name}: ya existe \"{Path.GetFileName(path)}\"", $"{game.Name}: \"{Path.GetFileName(path)}\" already exists"));
                continue;
            }

            written.Add(path);
            try
            {
                if (exists && IsUpToDate(path, game))
                {
                    unchanged++;
                    continue;
                }
                Write(path, game);
                (exists ? updated : added).Add(game.Name);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
            {
                errors.Add($"{game.Name}: {ex.Message}");
            }
        }

        foreach (var (stale, launcher) in owned.Where(p => !written.Contains(p.Key)))
        {
            if (protectedLaunchers.Count > 0 && (launcher == null || protectedLaunchers.Contains(launcher.Value))) continue;
            try
            {
                File.Delete(stale);
                removed.Add(Path.GetFileNameWithoutExtension(stale));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(Lang.T($"No se pudo borrar {Path.GetFileName(stale)}: {ex.Message}", $"Couldn't delete {Path.GetFileName(stale)}: {ex.Message}"));
            }
        }

        return new ShortcutSyncResult(added, updated, removed, skipped, errors, unchanged);
    }

    static Dictionary<string, Launcher?> FindOwnedShortcuts(string folder)
    {
        var owned = new Dictionary<string, Launcher?>(StringComparer.OrdinalIgnoreCase);

        foreach (var file in Directory.EnumerateFiles(folder, "*.url"))
        {
            try
            {
                var ini = UrlShortcutFile.Parse(File.ReadAllText(file));
                if (ini.ContainsKey(MarkerSection)) owned[Path.GetFullPath(file)] = LauncherFromId(UrlShortcutFile.Get(ini, MarkerSection, "Id"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        foreach (var file in Directory.EnumerateFiles(folder, "*.lnk"))
        {
            try
            {
                var description = ShellLink.Load(file).Description;
                if (description.EndsWith(LinkMarker, StringComparison.Ordinal)) owned[Path.GetFullPath(file)] = LauncherFromDescription(description);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
            {
            }
        }
        return owned;
    }

    static bool LaunchesSame(string path, Game game)
    {
        try
        {
            return game.Launch switch
            {
                UriLaunch uri => UrlShortcutFile.Get(UrlShortcutFile.Parse(File.ReadAllText(path)), "InternetShortcut", "URL") == uri.Uri,
                ExecutableLaunch exe => ShellLink.Load(path) is var link && SamePath(link.TargetPath, exe.FileName) && link.Arguments == exe.Arguments,
                _ => false,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
        {
            return false;
        }
    }

    static bool IsUpToDate(string path, Game game)
    {
        switch (game.Launch)
        {
            case UriLaunch uri:
                var ini = UrlShortcutFile.Parse(File.ReadAllText(path));
                return UrlShortcutFile.Get(ini, "InternetShortcut", "URL") == uri.Uri
                    && SamePath(UrlShortcutFile.Get(ini, "InternetShortcut", "IconFile"), game.IconPath)
                    && UrlShortcutFile.Get(ini, MarkerSection, "Id") == game.Id;

            case ExecutableLaunch exe:
                var current = ShellLink.Load(path);
                var expected = ToLinkData(game, exe);
                return SamePath(current.TargetPath, expected.TargetPath)
                    && current.Arguments == expected.Arguments
                    && SamePath(current.WorkingDirectory, expected.WorkingDirectory)
                    && SamePath(current.IconPath, expected.IconPath)
                    && current.Description == expected.Description;

            default:
                return false;
        }
    }

    static void Write(string path, Game game)
    {
        switch (game.Launch)
        {
            case UriLaunch uri:
                File.WriteAllText(path, UrlShortcutFile.Build(uri.Uri, game.IconPath, MarkerSection, game.Id), new UTF8Encoding(false));
                break;
            case ExecutableLaunch exe:
                ShellLink.Save(path, ToLinkData(game, exe));
                break;
        }
    }

    static ShellLinkData ToLinkData(Game game, ExecutableLaunch exe) => new(
        exe.FileName,
        exe.Arguments,
        exe.WorkingDirectory ?? Path.GetDirectoryName(exe.FileName) ?? "",
        game.IconPath ?? "",
        0,
        $"{game.Name}{LinkSeparator}{game.Launcher.DisplayName()}{LinkMarker}");

    static Launcher? LauncherFromId(string? id) =>
        Enum.TryParse(id?.Split(':', 2)[0], true, out Launcher launcher) ? launcher : null;

    static Launcher? LauncherFromDescription(string description)
    {
        var body = description[..^LinkMarker.Length];
        var separator = body.LastIndexOf(LinkSeparator, StringComparison.Ordinal);
        var name = separator >= 0 ? body[(separator + LinkSeparator.Length)..] : "";
        return Enum.GetValues<Launcher>().Where(l => l.DisplayName() == name).Cast<Launcher?>().FirstOrDefault();
    }

    static bool SamePath(string? a, string? b) =>
        string.Equals(string.IsNullOrEmpty(a) ? null : a, string.IsNullOrEmpty(b) ? null : b, StringComparison.OrdinalIgnoreCase);
}
