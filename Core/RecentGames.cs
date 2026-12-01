using System.Text.Json;
using GameSync.Games;

namespace GameSync.Core;

sealed record RecentGame(string Id, string Name, DateTime LastPlayed);

sealed class RecentGames
{
    const int Max = 10;

    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    readonly List<RecentGame> items;

    RecentGames(List<RecentGame> items) => this.items = items;

    public IReadOnlyList<RecentGame> Items => items;

    public static RecentGames Load()
    {
        try
        {
            if (File.Exists(AppPaths.RecentFile))
                return new RecentGames(JsonSerializer.Deserialize<List<RecentGame>>(File.ReadAllText(AppPaths.RecentFile), Json) ?? []);
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo leer recent.json: {ex.Message}");
        }
        return new RecentGames([]);
    }

    public void Add(Game game)
    {
        items.RemoveAll(r => r.Id == game.Id);
        items.Insert(0, new RecentGame(game.Id, game.Name, DateTime.Now));
        if (items.Count > Max) items.RemoveRange(Max, items.Count - Max);
        try
        {
            Directory.CreateDirectory(AppPaths.Data);
            File.WriteAllText(AppPaths.RecentFile, JsonSerializer.Serialize(items, Json));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"No se pudo guardar recent.json: {ex.Message}");
        }
    }
}
