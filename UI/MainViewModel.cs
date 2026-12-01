using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using GameSync.Core;
using GameSync.Games;

namespace GameSync.UI;

enum StatusKind { Info, Success, Warning, Error }

sealed class MainViewModel : ObservableObject
{
    static readonly Brush InfoBrush = LauncherStyle.Frozen(0x8D, 0x94, 0xA0);
    static readonly Brush SuccessBrush = LauncherStyle.Frozen(0x4C, 0xC2, 0x6A);
    static readonly Brush WarningBrush = LauncherStyle.Frozen(0xF5, 0xC5, 0x42);
    static readonly Brush ErrorBrush = LauncherStyle.Frozen(0xFF, 0x6B, 0x6B);

    AppSettings settings;
    LauncherFilterViewModel? selectedFilter;
    string searchText = "";
    bool isBusy;
    string statusText = "Listo.";
    StatusKind statusKind;

    public MainViewModel(AppSettings settings)
    {
        this.settings = settings;
        GamesView = CollectionViewSource.GetDefaultView(Games);
        GamesView.Filter = Matches;
        GamesView.SortDescriptions.Add(new SortDescription(nameof(GameItemViewModel.Name), ListSortDirection.Ascending));
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
    }

    public ObservableCollection<GameItemViewModel> Games { get; } = [];
    public ICollectionView GamesView { get; }
    public ObservableCollection<LauncherFilterViewModel> Filters { get; } = [];
    public ICommand RefreshCommand { get; }

    public LauncherFilterViewModel? SelectedFilter
    {
        get => selectedFilter;
        set
        {
            if (!SetProperty(ref selectedFilter, value)) return;
            OnPropertyChanged(nameof(Header));
            RefreshView();
        }
    }

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value)) RefreshView();
        }
    }

    public string Header => SelectedFilter?.Header ?? "Todos los juegos";

    public string Summary
    {
        get
        {
            if (Games.Count == 0) return "Sin juegos detectados";
            var launchers = Games.Select(g => g.Game.Launcher).Distinct().Count();
            return $"{Games.Count} juegos · {launchers} {(launchers == 1 ? "launcher" : "launchers")}";
        }
    }

    public int VisibleCount => GamesView.Cast<object>().Count();
    public string VisibleCountText => VisibleCount == 1 ? "1 juego" : $"{VisibleCount} juegos";
    public bool IsEmpty => !IsBusy && VisibleCount == 0;
    public string EmptyText => Games.Count == 0 ? "No se encontraron juegos en los launchers habilitados." : "Ningún juego coincide con la búsqueda.";

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (!SetProperty(ref isBusy, value)) return;
            OnPropertyChanged(nameof(IsEmpty));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string StatusText
    {
        get => statusText;
        private set => SetProperty(ref statusText, value);
    }

    public Brush StatusBrush => statusKind switch
    {
        StatusKind.Success => SuccessBrush,
        StatusKind.Warning => WarningBrush,
        StatusKind.Error => ErrorBrush,
        _ => InfoBrush,
    };

    public Task InitializeAsync() => RefreshAsync();

    async Task RefreshAsync()
    {
        IsBusy = true;
        SetStatus("Buscando juegos…", StatusKind.Info);
        try
        {
            var scan = await GameLibrary.ScanAsync(settings);
            ApplyScan(scan);
            var failures = scan.Results.Where(r => r.Error != null).Select(r => r.Launcher.DisplayName()).ToList();
            if (failures.Count > 0) SetStatus($"No se pudo leer {string.Join(", ", failures)}.", StatusKind.Warning);
            else SetIdleStatus();
        }
        catch (Exception ex)
        {
            Log.Write($"Error al buscar juegos: {ex}");
            SetStatus($"Error al buscar juegos: {ex.Message}", StatusKind.Error);
        }
        finally
        {
            IsBusy = false;
            NotifyListChanged();
        }
    }

    void ApplyScan(LibraryScan scan)
    {
        var previousFilter = SelectedFilter?.Launcher;

        Games.Clear();
        foreach (var game in scan.Games)
        {
            var item = new GameItemViewModel(game, Launch);
            Games.Add(item);
            _ = item.LoadArtAsync();
        }

        Filters.Clear();
        Filters.Add(new LauncherFilterViewModel(null, Games.Count, false));
        foreach (var result in scan.Results.OrderBy(r => r.Launcher))
            Filters.Add(new LauncherFilterViewModel(result.Launcher, result.Games.Count, result.Error != null));

        SelectedFilter = Filters.FirstOrDefault(f => f.Launcher == previousFilter) ?? Filters[0];
    }

    void Launch(GameItemViewModel item)
    {
        try
        {
            GameLauncher.Start(item.Game);
            SetStatus($"Abriendo {item.Name}…", StatusKind.Info);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Log.Write($"No se pudo abrir {item.Name}: {ex.Message}");
            SetStatus($"No se pudo abrir {item.Name}: {ex.Message}", StatusKind.Error);
        }
    }

    bool Matches(object item)
    {
        if (item is not GameItemViewModel game) return false;
        if (SelectedFilter?.Launcher is { } launcher && game.Game.Launcher != launcher) return false;
        return string.IsNullOrWhiteSpace(SearchText)
            || CultureInfo.CurrentCulture.CompareInfo.IndexOf(game.Name, SearchText.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    void RefreshView()
    {
        GamesView.Refresh();
        NotifyListChanged();
    }

    void NotifyListChanged()
    {
        OnPropertyChanged(nameof(VisibleCountText));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(Summary));
    }

    void SetIdleStatus() => SetStatus($"{Games.Count} juegos encontrados.", StatusKind.Info);

    void SetStatus(string text, StatusKind kind)
    {
        statusKind = kind;
        StatusText = text;
        OnPropertyChanged(nameof(StatusBrush));
    }
}
