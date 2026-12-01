using System.Windows.Media;
using GameSync.Games;

namespace GameSync.UI;

sealed class LauncherFilterViewModel(Launcher? launcher, int count, bool hasError)
{
    public Launcher? Launcher { get; } = launcher;
    public int Count { get; } = count;
    public bool HasError { get; } = hasError;

    public string Title => Launcher?.DisplayName() ?? "Todos";
    public string Header => Launcher == null ? "Todos los juegos" : Launcher.Value.DisplayName();
    public string CountText => HasError ? "!" : Count.ToString();
    public Brush Brush => Launcher is { } l ? LauncherStyle.BrushFor(l) : LauncherStyle.AllBrush;
    public double Opacity => Count == 0 && !HasError ? 0.5 : 1;

    public override string ToString() => $"{Title} ({CountText})";
}
