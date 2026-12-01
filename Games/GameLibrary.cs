using GameSync.Core;
using GameSync.Launchers;

namespace GameSync.Games;

sealed record ProviderResult(Launcher Launcher, IReadOnlyList<Game> Games, string? Error);

sealed record LibraryScan(IReadOnlyList<ProviderResult> Results)
{
    public IEnumerable<Game> Games => Results.SelectMany(r => r.Games);

    public IReadOnlySet<Launcher> FailedLaunchers => Results.Where(r => r.Error != null).Select(r => r.Launcher).ToHashSet();
}

static class GameLibrary
{
    static IEnumerable<IGameProvider> Providers(AppSettings settings) =>
        new IGameProvider[]
        {
            new SteamProvider(settings.ExtraSteamLibraries),
            new EpicProvider(),
            new RiotProvider(),
            new XboxProvider(),
            new RobloxProvider(),
        }
        .Where(p => settings.IsEnabled(p.Launcher));

    public static async Task<LibraryScan> ScanAsync(AppSettings settings)
    {
        var results = await Task.WhenAll(Providers(settings).Select(provider => Task.Run(() =>
        {
            try
            {
                var games = provider.GetInstalledGames().OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                return new ProviderResult(provider.Launcher, games, null);
            }
            catch (Exception ex)
            {
                Log.Write($"{provider.Launcher.DisplayName()}: error al buscar juegos: {ex}");
                return new ProviderResult(provider.Launcher, [], ex.Message);
            }
        })));
        return new LibraryScan(results);
    }
}
