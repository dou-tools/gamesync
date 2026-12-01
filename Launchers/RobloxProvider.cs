using GameSync.Games;
using Microsoft.Win32;

namespace GameSync.Launchers;

sealed class RobloxProvider : IGameProvider
{
    const string PlayerKey = @"Software\ROBLOX Corporation\Environments\roblox-player";
    const string PlayerExe = "RobloxPlayerBeta.exe";

    public Launcher Launcher => Launcher.Roblox;

    public IReadOnlyList<Game> GetInstalledGames()
    {
        var exe = FromRegistry() ?? NewestInstalledVersion();
        if (exe == null) return [];

        var dir = Path.GetDirectoryName(exe);
        return
        [
            new Game
            {
                Id = "roblox:player",
                Name = "Roblox",
                Launcher = Launcher,
                Launch = new ExecutableLaunch(exe, "", dir),
                InstallPath = dir,
                IconPath = exe,
            },
        ];
    }

    static string? FromRegistry()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PlayerKey);
        return key?.GetValue("clientExe") is string path && File.Exists(path) ? path : null;
    }

    static string? NewestInstalledVersion()
    {
        var versions = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roblox", "Versions");
        if (!Directory.Exists(versions)) return null;

        return Directory.EnumerateDirectories(versions, "version-*")
            .Select(d => Path.Combine(d, PlayerExe))
            .Where(File.Exists)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }
}
