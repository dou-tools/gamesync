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
using static GameSync.Core.Lang;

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
    string statusText = "";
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
        ? T("Elegí dónde guardar los accesos directos", "Choose where to save the shortcuts")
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

    public string Header => SelectedFilter?.Header ?? T("Todos los juegos", "All games");

    public string Summary
    {
        get
        {
            if (Games.Count == 0) return T("Sin juegos detectados", "No games found");
            var launchers = Games.Select(g => g.Game.Launcher).Distinct().Count();
            return $"{GamesText(Games.Count)} · {launchers} {(launchers == 1 ? "launcher" : "launchers")}";
        }
    }

    public int VisibleCount => GamesView.Cast<object>().Count();
    public string VisibleCountText => GamesText(VisibleCount);
    public bool IsEmpty => !IsBusy && VisibleCount == 0;

    public string EmptyText => Games.Count == 0
        ? T("No se encontraron juegos en los launchers habilitados.", "No games were found in the enabled launchers.")
        : T("Ningún juego coincide con la búsqueda.", "No games match your search.");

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
        SetStatus(T("Buscando juegos…", "Looking for games…"), StatusKind.Info);
        try
        {
            var scan = await GameLibrary.ScanAsync(settings);
            ApplyScan(scan);
            var failures = string.Join(", ", scan.Results.Where(r => r.Error != null).Select(r => r.Launcher.DisplayName()));
            if (failures.Length > 0) SetStatus(T($"No se pudo leer {failures}.", $"Couldn't read {failures}."), StatusKind.Warning);
            else SetIdleStatus();
        }
        catch (Exception ex)
        {
            Log.Write($"Error al buscar juegos: {ex}");
            SetStatus(T($"Error al buscar juegos: {ex.Message}", $"Error looking for games: {ex.Message}"), StatusKind.Error);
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
        SetStatus(T("Sincronizando accesos directos…", "Syncing shortcuts…"), StatusKind.Info);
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
            SetStatus(T($"No se pudo escribir en la carpeta de accesos: {ex.Message}", $"Couldn't write to the shortcuts folder: {ex.Message}"), StatusKind.Error);
        }
        finally
        {
            IsBusy = false;
        }
    }

    bool PickShortcutsFolder()
    {
        var dialog = new OpenFolderDialog { Title = T("Carpeta donde se guardarán los accesos directos", "Folder where the shortcuts will be saved") };
        if (dialog.ShowDialog() != true) return false;
        try
        {
            settings.ShortcutsPath = dialog.FolderName;
            settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus(T($"No se pudo guardar la carpeta elegida: {ex.Message}", $"Couldn't save the chosen folder: {ex.Message}"), StatusKind.Error);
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
        var languageChanged = updated.Language != settings.Language;
        try
        {
            updated.Save();
            if (SettingsPanel.StartWithWindows != WindowsStartup.IsEnabled()) WindowsStartup.Apply(SettingsPanel.StartWithWindows);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SettingsPanel.Message = T($"No se pudo guardar la configuración: {ex.Message}", $"Couldn't save the settings: {ex.Message}");
            return;
        }

        settings = updated;
        SettingsPanel = null;
        if (languageChanged)
        {
            Use(settings.Language);
            RefreshTexts();
        }
        OnPropertyChanged(nameof(ShortcutsPathText));
        SetStatus(T("Ajustes guardados.", "Settings saved."), StatusKind.Success);
        if (rescan) await RefreshAsync();
    }

    void RefreshTexts()
    {
        Strings.Instance.Refresh();
        foreach (var filter in Filters) filter.Refresh();
        OnPropertyChanged(string.Empty);
    }

    void ReportSync(ShortcutSyncResult result)
    {
        var parts = new List<string>();
        if (result.Added.Count > 0) parts.Add(T($"{result.Added.Count} nuevos", $"{result.Added.Count} new"));
        if (result.Updated.Count > 0) parts.Add(T($"{result.Updated.Count} actualizados", $"{result.Updated.Count} updated"));
        if (result.Removed.Count > 0) parts.Add(T($"{result.Removed.Count} eliminados", $"{result.Removed.Count} removed"));
        var summary = parts.Count == 0
            ? T("Los accesos ya estaban al día.", "Shortcuts were already up to date.")
            : T($"Accesos sincronizados: {string.Join(", ", parts)}.", $"Shortcuts synced: {string.Join(", ", parts)}.");

        Log.Write($"Sincronización en {settings.ShortcutsPath}: {summary} Sin cambios: {result.UnchangedCount}");
        foreach (var line in result.Skipped.Concat(result.Errors)) Log.Write($"  {line}");

        if (result.Errors.Count > 0)
            SetStatus($"{summary}\n{T($"{result.Errors.Count} con error", $"{result.Errors.Count} failed")}: {result.Errors[0]}", StatusKind.Error);
        else if (result.Skipped.Count > 0)
            SetStatus($"{summary}\n{T("Omitido", "Skipped")}: {result.Skipped[0]}", StatusKind.Warning);
        else
            SetStatus(summary, StatusKind.Success);
    }

    public void Launch(Game game)
    {
        try
        {
            var alreadyRunning = runner.IsRunning(game);
            runner.Launch(game);
            recent.Add(game);
            if (alreadyRunning) SetStatus(T($"{game.Name} ya está abierto.", $"{game.Name} is already open."), StatusKind.Success);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Log.Write($"No se pudo abrir {game.Name}: {ex.Message}");
            SetStatus(T($"No se pudo abrir {game.Name}: {ex.Message}", $"Couldn't open {game.Name}: {ex.Message}"), StatusKind.Error);
        }
    }

    void OnGameStateChanged(Game game, GameState state)
    {
        if (Games.FirstOrDefault(g => g.Game.Id == game.Id) is { } item) item.IsRunning = state == GameState.Running;

        var name = game.Name;
        var launcher = game.Launcher.DisplayName();
        switch (state)
        {
            case GameState.Starting:
                SetStatus(T($"Abriendo {name} con {launcher}…", $"Opening {name} with {launcher}…"), StatusKind.Info);
                break;
            case GameState.Running:
                SetStatus(T($"{name} abierto.", $"{name} is open."), StatusKind.Success);
                break;
            case GameState.NotDetected:
                SetStatus(T($"No se detectó {name} en ejecución.", $"Couldn't detect {name} running."), StatusKind.Warning);
                break;
            case GameState.Closed:
                SetStatus(T($"{name} se cerró.", $"{name} closed."), StatusKind.Info);
                break;
            case GameState.Untracked:
                SetStatus(T($"{name} enviado a {launcher}.", $"{name} sent to {launcher}."), StatusKind.Info);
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

    void SetIdleStatus() => SetStatus(Games.Count == 1
        ? T("1 juego encontrado.", "1 game found.")
        : T($"{Games.Count} juegos encontrados.", $"{Games.Count} games found."), StatusKind.Info);

    static string GamesText(int count) => count == 1 ? T("1 juego", "1 game") : T($"{count} juegos", $"{count} games");

    void SetStatus(string text, StatusKind kind)
    {
        statusKind = kind;
        StatusText = text;
        OnPropertyChanged(nameof(StatusBrush));
    }
}
