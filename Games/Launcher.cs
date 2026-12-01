namespace GameSync.Games;

enum Launcher { Steam, Epic, Riot, Xbox, Roblox }

static class LauncherNames
{
    public static string DisplayName(this Launcher launcher) => launcher switch
    {
        Launcher.Steam => "Steam",
        Launcher.Epic => "Epic Games",
        Launcher.Riot => "Riot Games",
        Launcher.Xbox => "Xbox",
        Launcher.Roblox => "Roblox",
        _ => launcher.ToString(),
    };
}
