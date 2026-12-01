namespace GameSync.Games;

enum GameState { Starting, Running, NotDetected, Closed, Untracked }

sealed class GameRunner
{
    static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(5);
    static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    const int MissesBeforeClosed = 3;

    readonly Dictionary<string, CancellationTokenSource> watches = [];
    readonly HashSet<string> running = [];

    public event Action<Game, GameState>? StateChanged;

    public bool IsRunning(Game game) => running.Contains(game.Id);

    public void Launch(Game game)
    {
        GameLauncher.Start(game);
        if (running.Contains(game.Id)) return;
        Raise(game, GameState.Starting);
        _ = WatchAsync(game);
    }

    public void StopAll()
    {
        foreach (var watch in watches.Values) watch.Cancel();
        watches.Clear();
    }

    async Task WatchAsync(Game game)
    {
        if (game.InstallPath is not { } installPath || !Directory.Exists(installPath))
        {
            Raise(game, GameState.Untracked);
            return;
        }

        if (watches.Remove(game.Id, out var previous)) previous.Cancel();
        var cts = new CancellationTokenSource();
        watches[game.Id] = cts;
        var token = cts.Token;

        try
        {
            var (roots, names) = await Task.Run(() => (GameProcesses.RootsOf(installPath), GameProcesses.ExecutableNames(installPath)), token);
            var deadline = DateTime.UtcNow + StartTimeout;
            while (!await Task.Run(() => GameProcesses.IsRunning(roots, names), token))
            {
                if (DateTime.UtcNow > deadline)
                {
                    Raise(game, GameState.NotDetected);
                    return;
                }
                await Task.Delay(PollInterval, token);
            }

            Raise(game, GameState.Running);
            var misses = 0;
            while (misses < MissesBeforeClosed)
            {
                await Task.Delay(PollInterval, token);
                misses = await Task.Run(() => GameProcesses.IsRunning(roots, names), token) ? 0 : misses + 1;
            }
            Raise(game, GameState.Closed);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (watches.TryGetValue(game.Id, out var current) && current == cts) watches.Remove(game.Id);
            cts.Dispose();
        }
    }

    void Raise(Game game, GameState state)
    {
        if (state == GameState.Running) running.Add(game.Id);
        else running.Remove(game.Id);
        StateChanged?.Invoke(game, state);
    }
}
