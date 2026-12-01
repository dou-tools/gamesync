using System.Collections.ObjectModel;
using System.Windows.Input;
using GameSync.Core;
using GameSync.Games;
using GameSync.Launchers;
using Microsoft.Win32;
using static GameSync.Core.Lang;

namespace GameSync.UI;

sealed class SettingsViewModel : ObservableObject
{
    readonly AppSettings original;
    string shortcutsPath;
    bool startWithWindows;
    string? message;

    public SettingsViewModel(AppSettings settings, string? message = null)
    {
        original = settings;
        shortcutsPath = settings.ShortcutsPath;
        startWithWindows = WindowsStartup.IsEnabled();
        this.message = message;
        Launchers = new(Enum.GetValues<Launcher>().Select(l => new LauncherToggle(l, settings.IsEnabled(l))));
        ExtraSteamLibraries = new(settings.ExtraSteamLibraries);
        DetectedSteamLibraries = new SteamProvider().GetLibraryFolders();
        Languages =
        [
            new LanguageOption(Language.Auto, T("Automático (el de Windows)", "Automatic (same as Windows)"), settings.Language == Language.Auto),
            new LanguageOption(Language.Spanish, "Español", settings.Language == Language.Spanish),
            new LanguageOption(Language.English, "English", settings.Language == Language.English),
        ];
        BrowseShortcutsCommand = new RelayCommand(BrowseShortcuts);
        AddSteamLibraryCommand = new RelayCommand(AddSteamLibrary);
        RemoveSteamLibraryCommand = new RelayCommand(p =>
        {
            if (p is string path) ExtraSteamLibraries.Remove(path);
        });
    }

    public ObservableCollection<LauncherToggle> Launchers { get; }
    public ObservableCollection<string> ExtraSteamLibraries { get; }
    public IReadOnlyList<string> DetectedSteamLibraries { get; }
    public IReadOnlyList<LanguageOption> Languages { get; }
    public ICommand BrowseShortcutsCommand { get; }
    public ICommand AddSteamLibraryCommand { get; }
    public ICommand RemoveSteamLibraryCommand { get; }

    public string ShortcutsPath
    {
        get => shortcutsPath;
        set => SetProperty(ref shortcutsPath, value);
    }

    public bool StartWithWindows
    {
        get => startWithWindows;
        set => SetProperty(ref startWithWindows, value);
    }

    public string? Message
    {
        get => message;
        set => SetProperty(ref message, value);
    }

    public AppSettings ToSettings()
    {
        var updated = original.Clone();
        updated.ShortcutsPath = FileNames.NormalizeDirectory(ShortcutsPath) ?? "";
        updated.ExtraSteamLibraries = [.. ExtraSteamLibraries];
        updated.Launchers = Launchers.ToDictionary(l => l.Launcher, l => l.IsEnabled);
        updated.Language = Languages.FirstOrDefault(l => l.IsSelected)?.Language ?? Language.Auto;
        return updated;
    }

    void BrowseShortcuts()
    {
        var dialog = new OpenFolderDialog { Title = T("Carpeta donde se guardarán los accesos directos", "Folder where the shortcuts will be saved") };
        if (Directory.Exists(ShortcutsPath)) dialog.InitialDirectory = ShortcutsPath;
        if (dialog.ShowDialog() != true) return;
        ShortcutsPath = dialog.FolderName;
        Message = null;
    }

    void AddSteamLibrary()
    {
        var dialog = new OpenFolderDialog { Title = T("Biblioteca de Steam (la carpeta steamapps o la que la contiene)", "Steam library (the steamapps folder or the one that contains it)") };
        if (dialog.ShowDialog() == true && !ExtraSteamLibraries.Contains(dialog.FolderName, StringComparer.OrdinalIgnoreCase))
            ExtraSteamLibraries.Add(dialog.FolderName);
    }
}

sealed class LanguageOption(Language language, string name, bool isSelected) : ObservableObject
{
    bool selected = isSelected;

    public Language Language { get; } = language;
    public string Name { get; } = name;

    public bool IsSelected
    {
        get => selected;
        set => SetProperty(ref selected, value);
    }
}

sealed class LauncherToggle(Launcher launcher, bool isEnabled) : ObservableObject
{
    bool enabled = isEnabled;

    public Launcher Launcher { get; } = launcher;
    public string Name => Launcher.DisplayName();

    public bool IsEnabled
    {
        get => enabled;
        set => SetProperty(ref enabled, value);
    }
}
