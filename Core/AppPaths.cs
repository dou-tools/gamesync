namespace GameSync.Core;

static class AppPaths
{
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    public static readonly string Data = Path.Combine(Roaming, "GameSync");
    public static readonly string SettingsFile = Path.Combine(Data, "config.json");
    public static readonly string RecentFile = Path.Combine(Data, "recent.json");
    public static readonly string Logs = Path.Combine(Local, "GameSync", "logs");
}
