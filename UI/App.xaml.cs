using System.Windows;
using GameSync.Core;

namespace GameSync.UI;

partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var viewModel = new MainViewModel(AppSettings.Load());
        MainWindow = new MainWindow { DataContext = viewModel };
        MainWindow.Show();
        await viewModel.InitializeAsync();
    }
}
