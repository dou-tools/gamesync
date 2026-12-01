using GameSync.UI;

namespace GameSync;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\GameSync.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance) return;

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
