using System.ComponentModel;
using System.Windows;
using GameSync.Core;
using GameSync.Games;

namespace GameSync.UI;

partial class App : Application
{
    readonly GameRunner runner = new();
    readonly EventWaitHandle showSignal;
    readonly bool startHidden;
    MainViewModel? viewModel;
    TrayIcon? tray;
    RegisteredWaitHandle? showRegistration;
    bool exiting;

    public App(EventWaitHandle showSignal, bool startHidden)
    {
        this.showSignal = showSignal;
        this.startHidden = startHidden;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        SessionEnding += (_, _) => exiting = true;

        var settings = AppSettings.Load();
        Lang.Use(settings.Language);
        viewModel = new MainViewModel(settings, runner, RecentGames.Load());
        var window = new MainWindow { DataContext = viewModel };
        window.Closing += OnWindowClosing;
        MainWindow = window;

        tray = new TrayIcon(viewModel.RecentGames, runner.IsRunning, viewModel.Launch, ShowMainWindow, ExitApp);
        runner.StateChanged += (_, _) => tray.SetPlaying(viewModel.Games.Where(g => g.IsRunning).Select(g => g.Name).ToList());
        showRegistration = ThreadPool.RegisterWaitForSingleObject(showSignal, (_, _) => Dispatcher.BeginInvoke(ShowMainWindow), null, Timeout.Infinite, false);

        if (!startHidden) window.Show();
        await viewModel.InitializeAsync();
        if (startHidden) await viewModel.SyncIfConfiguredAsync();
    }

    void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (exiting) return;
        e.Cancel = true;
        MainWindow?.Hide();
        if (viewModel?.ConsumeTrayHint() == true)
            tray?.ShowHint(Lang.T(
                "GameSync sigue en la bandeja. Hacé clic derecho en el ícono para ver tus juegos recientes o salir.",
                "GameSync is still in the tray. Right-click the icon to see your recent games or exit."));
    }

    void ShowMainWindow()
    {
        if (exiting || MainWindow is not { } window) return;
        window.Show();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
    }

    void ExitApp()
    {
        exiting = true;
        MainWindow?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        exiting = true;
        showRegistration?.Unregister(null);
        runner.StopAll();
        tray?.Dispose();
        base.OnExit(e);
    }
}
