using GameSync.Core;
using GameSync.Games;
using Windows.ApplicationModel;
using Windows.Management.Deployment;

namespace GameSync.Launchers;

sealed class XboxProvider : IGameProvider
{
    public Launcher Launcher => Launcher.Xbox;

    public IReadOnlyList<Game> GetInstalledGames()
    {
        var games = new List<Game>();
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

        foreach (var package in new PackageManager().FindPackagesForUser(""))
        {
            try
            {
                if (package.IsFramework || package.IsResourcePackage || package.IsBundle) continue;

                var installPath = package.InstalledPath;
                if (string.IsNullOrEmpty(installPath)) continue;

                var config = MicrosoftGameConfig.TryLoad(installPath);
                if (config == null) continue;

                var entry = package.GetAppListEntries().FirstOrDefault();
                if (entry == null)
                {
                    Log.Write($"Xbox: se descarta {package.Id.FamilyName}, no tiene una app que abrir");
                    continue;
                }

                var name = config.DisplayName ?? NonEmpty(entry.DisplayInfo.DisplayName) ?? package.DisplayName;
                games.Add(new Game
                {
                    Id = $"xbox:{package.Id.FamilyName}",
                    Name = name,
                    Launcher = Launcher,
                    Launch = new ExecutableLaunch(explorer, $@"shell:AppsFolder\{entry.AppUserModelId}"),
                    InstallPath = installPath,
                    IconPath = config.Executables.Select(e => Path.Combine(installPath, e)).FirstOrDefault(File.Exists),
                    CoverImagePath = FindLogo(installPath, config.Logo),
                });
            }
            catch (Exception ex)
            {
                Log.Write($"Xbox: no se pudo inspeccionar {FamilyName(package)}: {ex.Message}");
            }
        }
        return games;
    }

    static string? FindLogo(string installPath, string? logo)
    {
        if (string.IsNullOrEmpty(logo)) return null;
        var path = Path.Combine(installPath, logo);
        if (File.Exists(path)) return path;

        var dir = Path.GetDirectoryName(path);
        if (dir == null || !Directory.Exists(dir)) return null;

        var pattern = $"{Path.GetFileNameWithoutExtension(logo)}.*{Path.GetExtension(logo)}";
        return Directory.EnumerateFiles(dir, pattern).OrderByDescending(f => f, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
    }

    static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    static string FamilyName(Package package)
    {
        try
        {
            return package.Id.FamilyName;
        }
        catch (Exception)
        {
            return "un paquete";
        }
    }
}
