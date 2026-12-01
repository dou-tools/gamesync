using System.Runtime.InteropServices;
using GameSync.Core;
using GameSync.UI;

namespace GameSync;

static class Program
{
    const string ShowSignalName = @"Local\GameSync.Show";

    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, @"Local\GameSync.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            if (EventWaitHandle.TryOpenExisting(ShowSignalName, out var existing))
            {
                AllowSetForegroundWindow(-1);
                using (existing) existing.Set();
            }
            return;
        }

        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
        var startHidden = args.Contains(WindowsStartup.TrayArgument, StringComparer.OrdinalIgnoreCase);
        var app = new App(showSignal, startHidden);
        app.InitializeComponent();
        app.Run();
    }

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);
}
