using System.Windows.Media;
using GameSync.Games;
using static GameSync.Core.Lang;

namespace GameSync.UI;

sealed class LauncherFilterViewModel(Launcher? launcher, int count, bool hasError) : ObservableObject
{
    public Launcher? Launcher { get; } = launcher;
    public int Count { get; } = count;
    public bool HasError { get; } = hasError;

    public string Title => Launcher?.DisplayName() ?? T("Todos", "All");
    public string Header => Launcher == null ? T("Todos los juegos", "All games") : Launcher.Value.DisplayName();
    public string CountText => HasError ? "!" : Count.ToString();
    public Brush Brush => Launcher is { } l ? LauncherStyle.BrushFor(l) : LauncherStyle.AllBrush;
    public double Opacity => Count == 0 && !HasError ? 0.5 : 1;

    public void Refresh() => OnPropertyChanged(string.Empty);

    public override string ToString() => $"{Title} ({CountText})";
}
