using System.Windows;
using GameSync.Core;
using GameSync.Games;

namespace GameSync.UI;

partial class App : Application
{
    readonly GameRunner runner = new();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var viewModel = new MainViewModel(AppSettings.Load(), runner);
        MainWindow = new MainWindow { DataContext = viewModel };
        MainWindow.Show();
        await viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        runner.StopAll();
        base.OnExit(e);
    }
}
