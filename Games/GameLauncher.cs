using System.Diagnostics;

namespace GameSync.Games;

static class GameLauncher
{
    public static void Start(Game game)
    {
        var info = game.Launch switch
        {
            UriLaunch uri => new ProcessStartInfo(uri.Uri) { UseShellExecute = true },
            ExecutableLaunch exe => new ProcessStartInfo(exe.FileName, exe.Arguments)
            {
                UseShellExecute = true,
                WorkingDirectory = exe.WorkingDirectory ?? Path.GetDirectoryName(exe.FileName) ?? "",
            },
            _ => throw new NotSupportedException(game.Launch.GetType().Name),
        };
        Process.Start(info)?.Dispose();
    }

    public static void OpenInstallFolder(Game game)
    {
        if (game.InstallPath is not { } path || !Directory.Exists(path)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true })?.Dispose();
    }
}
