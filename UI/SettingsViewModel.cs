using System.Collections.ObjectModel;
using System.Windows.Input;
using GameSync.Core;
using GameSync.Games;
using GameSync.Launchers;
using Microsoft.Win32;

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
        return updated;
    }

    void BrowseShortcuts()
    {
        var dialog = new OpenFolderDialog { Title = "Carpeta donde se guardarán los accesos directos" };
        if (Directory.Exists(ShortcutsPath)) dialog.InitialDirectory = ShortcutsPath;
        if (dialog.ShowDialog() != true) return;
        ShortcutsPath = dialog.FolderName;
        Message = null;
    }

    void AddSteamLibrary()
    {
        var dialog = new OpenFolderDialog { Title = "Biblioteca de Steam (la carpeta steamapps o la que la contiene)" };
        if (dialog.ShowDialog() == true && !ExtraSteamLibraries.Contains(dialog.FolderName, StringComparer.OrdinalIgnoreCase))
            ExtraSteamLibraries.Add(dialog.FolderName);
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
