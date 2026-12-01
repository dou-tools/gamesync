using System.Windows.Input;
using System.Windows.Media;
using GameSync.Games;

namespace GameSync.UI;

sealed class GameItemViewModel : ObservableObject
{
    GameArt art = GameArt.Empty;
    bool isRunning;

    public GameItemViewModel(Game game, Action<GameItemViewModel> onLaunch)
    {
        Game = game;
        HasInstallFolder = game.InstallPath is { } path && Directory.Exists(path);
        LaunchCommand = new RelayCommand(() => onLaunch(this));
        OpenFolderCommand = new RelayCommand(() => GameLauncher.OpenInstallFolder(Game), () => HasInstallFolder);
    }

    public Game Game { get; }
    public string Name => Game.Name;
    public string LauncherName => Game.Launcher.DisplayName();
    public Brush LauncherBrush => LauncherStyle.BrushFor(Game.Launcher);
    public Brush ArtBackground => LauncherStyle.ArtBackgroundFor(Game.Launcher);
    public bool HasInstallFolder { get; }

    public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Where(w => char.IsLetterOrDigit(w[0]))
        .Take(2)
        .Select(w => char.ToUpperInvariant(w[0])));

    public string Tooltip => Game.InstallPath == null ? $"{Name} · {LauncherName}" : $"{Name} · {LauncherName}\n{Game.InstallPath}";

    public ImageSource? Image => art.Image;
    public bool IsCover => art.Kind == ArtKind.Cover;
    public bool IsLogo => art.Kind == ArtKind.Logo;
    public bool HasNoArt => art.Kind == ArtKind.None;

    public bool IsRunning
    {
        get => isRunning;
        set => SetProperty(ref isRunning, value);
    }

    public ICommand LaunchCommand { get; }
    public ICommand OpenFolderCommand { get; }

    public async Task LoadArtAsync()
    {
        art = await Task.Run(() => GameImageLoader.Load(Game.CoverImagePath, Game.IconPath));
        OnPropertyChanged(nameof(Image));
        OnPropertyChanged(nameof(IsCover));
        OnPropertyChanged(nameof(IsLogo));
        OnPropertyChanged(nameof(HasNoArt));
    }
}
