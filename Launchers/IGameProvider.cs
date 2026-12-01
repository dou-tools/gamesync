using GameSync.Games;

namespace GameSync.Launchers;

interface IGameProvider
{
    Launcher Launcher { get; }

    IReadOnlyList<Game> GetInstalledGames();
}
