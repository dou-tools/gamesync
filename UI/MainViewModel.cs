using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using GameSync.Core;
using GameSync.Games;
using GameSync.Shortcuts;
using Microsoft.Win32;

namespace GameSync.UI;

enum StatusKind { Info, Success, Warning, Error }

sealed class MainViewModel : ObservableObject
{
    static readonly Brush InfoBrush = LauncherStyle.Frozen(0x8D, 0x94, 0xA0);
    static readonly Brush SuccessBrush = LauncherStyle.Frozen(0x4C, 0xC2, 0x6A);
    static readonly Brush WarningBrush = LauncherStyle.Frozen(0xF5, 0xC5, 0x42);
    static readonly Brush ErrorBrush = LauncherStyle.Frozen(0xFF, 0x6B, 0x6B);

    readonly GameRunner runner;
    readonly RecentGames recent;
    AppSettings settings;
    LauncherFilterViewModel? selectedFilter;
    string searchText = "";
    bool isBusy;
    string statusText = "Listo.";
    StatusKind statusKind;
    IReadOnlySet<Launcher> failedLaunchers = new HashSet<Launcher>();
    SettingsViewModel? settingsPanel;

    public MainViewModel(AppSettings settings, GameRunner runner, RecentGames recent)
    {
        this.settings = settings;
        this.runner = runner;
        this.recent = recent;
        runner.StateChanged += OnGameStateChanged;
        GamesView = CollectionViewSource.GetDefaultView(Games);
        GamesView.Filter = Matches;
        GamesView.SortDescriptions.Add(new SortDescription(nameof(GameItemViewModel.Name), ListSortDirection.Ascending));
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        SyncCommand = new AsyncRelayCommand(SyncAsync, () => !IsBusy);
        OpenSettingsCommand = new RelayCommand(() => SettingsPanel = new SettingsViewModel(this.settings));
        CloseSettingsCommand = new RelayCommand(() => SettingsPanel = null);
        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
    }

    public ObservableCollection<GameItemViewModel> Games { get; } = [];
    public ICollectionView GamesView { get; }
    public ObservableCollection<LauncherFilterViewModel> Filters { get; } = [];
    public ICommand RefreshCommand { get; }
    public ICommand SyncCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand CloseSettingsCommand { get; }
    public ICommand SaveSettingsCommand { get; }

    public SettingsViewModel? SettingsPanel
    {
        get => settingsPanel;
        private set
        {
            if (SetProperty(ref settingsPanel, value)) OnPropertyChanged(nameof(IsSettingsOpen));
        }
    }

    public bool IsSettingsOpen => SettingsPanel != null;

    public string ShortcutsPathText => string.IsNullOrWhiteSpace(settings.ShortcutsPath)
        ? "Elegí dónde guardar los accesos directos"
        : settings.ShortcutsPath;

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
        failedLaunchers = scan.FailedLaunchers;

        Games.Clear();
        foreach (var game in scan.Games)
        {
            var item = new GameItemViewModel(game, i => Launch(i.Game)) { IsRunning = runner.IsRunning(game) };
            Games.Add(item);
            _ = item.LoadArtAsync();
        }

        Filters.Clear();
        Filters.Add(new LauncherFilterViewModel(null, Games.Count, false));
        foreach (var result in scan.Results.OrderBy(r => r.Launcher))
            Filters.Add(new LauncherFilterViewModel(result.Launcher, result.Games.Count, result.Error != null));

        SelectedFilter = Filters.FirstOrDefault(f => f.Launcher == previousFilter) ?? Filters[0];
    }

    public IReadOnlyList<Game> RecentGames() =>
        recent.Items.Select(r => Games.FirstOrDefault(g => g.Game.Id == r.Id)?.Game).OfType<Game>().ToList();

    public bool ConsumeTrayHint()
    {
        if (settings.TrayHintShown) return false;
        settings.TrayHintShown = true;
        try
        {
            settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Write($"No se pudo guardar la configuración: {ex.Message}");
        }
        return true;
    }

    public async Task SyncIfConfiguredAsync()
    {
        if (!string.IsNullOrWhiteSpace(settings.ShortcutsPath)) await SyncShortcutsAsync();
    }

    async Task SyncAsync()
    {
        if (string.IsNullOrWhiteSpace(settings.ShortcutsPath) && !PickShortcutsFolder()) return;
        await RefreshAsync();
        await SyncShortcutsAsync();
    }

    async Task SyncShortcutsAsync()
    {
        IsBusy = true;
        SetStatus("Sincronizando accesos directos…", StatusKind.Info);
        try
        {
            var games = Games.Select(g => g.Game).ToList();
            var folder = settings.ShortcutsPath;
            var failed = failedLaunchers;
            var result = await Task.Run(() => ShortcutSync.Run(games, folder, failed));
            ReportSync(result);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Log.Write($"No se pudo sincronizar en {settings.ShortcutsPath}: {ex.Message}");
            SetStatus($"No se pudo escribir en la carpeta de accesos: {ex.Message}", StatusKind.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    bool PickShortcutsFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Carpeta donde se guardarán los accesos directos" };
        if (dialog.ShowDialog() != true) return false;
        try
        {
            settings.ShortcutsPath = dialog.FolderName;
            settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"No se pudo guardar la carpeta elegida: {ex.Message}", StatusKind.Error);
            return false;
        }
        OnPropertyChanged(nameof(ShortcutsPathText));
        return true;
    }

    async Task SaveSettingsAsync()
    {
        if (SettingsPanel == null) return;

        var updated = SettingsPanel.ToSettings();
        var rescan = !updated.Launchers.OrderBy(k => k.Key).SequenceEqual(settings.Launchers.OrderBy(k => k.Key))
            || !updated.ExtraSteamLibraries.SequenceEqual(settings.ExtraSteamLibraries, StringComparer.OrdinalIgnoreCase);
        try
        {
            updated.Save();
            if (SettingsPanel.StartWithWindows != WindowsStartup.IsEnabled()) WindowsStartup.Apply(SettingsPanel.StartWithWindows);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SettingsPanel.Message = $"No se pudo guardar la configuración: {ex.Message}";
            return;
        }

        settings = updated;
        SettingsPanel = null;
        OnPropertyChanged(nameof(ShortcutsPathText));
        SetStatus("Ajustes guardados.", StatusKind.Success);
        if (rescan) await RefreshAsync();
    }

    void ReportSync(ShortcutSyncResult result)
    {
        var parts = new List<string>();
        if (result.Added.Count > 0) parts.Add($"{result.Added.Count} nuevos");
        if (result.Updated.Count > 0) parts.Add($"{result.Updated.Count} actualizados");
        if (result.Removed.Count > 0) parts.Add($"{result.Removed.Count} eliminados");
        var summary = parts.Count == 0 ? "Los accesos ya estaban al día." : $"Accesos sincronizados: {string.Join(", ", parts)}.";

        Log.Write($"Sincronización en {settings.ShortcutsPath}: {summary} Sin cambios: {result.UnchangedCount}");
        foreach (var line in result.Skipped.Concat(result.Errors)) Log.Write($"  {line}");

        if (result.Errors.Count > 0) SetStatus($"{summary}\n{result.Errors.Count} con error: {result.Errors[0]}", StatusKind.Error);
        else if (result.Skipped.Count > 0) SetStatus($"{summary}\nOmitido: {result.Skipped[0]}", StatusKind.Warning);
        else SetStatus(summary, StatusKind.Success);
    }

    public void Launch(Game game)
    {
        try
        {
            var alreadyRunning = runner.IsRunning(game);
            runner.Launch(game);
            recent.Add(game);
            if (alreadyRunning) SetStatus($"{game.Name} ya está abierto.", StatusKind.Success);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Log.Write($"No se pudo abrir {game.Name}: {ex.Message}");
            SetStatus($"No se pudo abrir {game.Name}: {ex.Message}", StatusKind.Error);
        }
    }

    void OnGameStateChanged(Game game, GameState state)
    {
        if (Games.FirstOrDefault(g => g.Game.Id == game.Id) is { } item) item.IsRunning = state == GameState.Running;

        var launcher = game.Launcher.DisplayName();
        switch (state)
        {
            case GameState.Starting:
                SetStatus($"Abriendo {game.Name} con {launcher}…", StatusKind.Info);
                break;
            case GameState.Running:
                SetStatus($"{game.Name} abierto.", StatusKind.Success);
                break;
            case GameState.NotDetected:
                SetStatus($"No se detectó {game.Name} en ejecución.", StatusKind.Warning);
                break;
            case GameState.Closed:
                SetStatus($"{game.Name} se cerró.", StatusKind.Info);
                break;
            case GameState.Untracked:
                SetStatus($"{game.Name} enviado a {launcher}.", StatusKind.Info);
                break;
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
