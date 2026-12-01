namespace GameSync.Games;

abstract record LaunchCommand;

sealed record UriLaunch(string Uri) : LaunchCommand;

sealed record ExecutableLaunch(string FileName, string Arguments = "", string? WorkingDirectory = null) : LaunchCommand;

sealed record Game
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required Launcher Launcher { get; init; }
    public required LaunchCommand Launch { get; init; }
    public string? InstallPath { get; init; }
    public string? IconPath { get; init; }
    public string? CoverImagePath { get; init; }
}
