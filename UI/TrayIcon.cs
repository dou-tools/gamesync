using System.Drawing;
using System.Windows.Forms;
using GameSync.Core;
using GameSync.Games;
using static GameSync.Core.Lang;

namespace GameSync.UI;

sealed class TrayIcon : IDisposable
{
    const int MaxRecent = 6;
    const int MaxTooltip = 127;

    readonly NotifyIcon icon;
    readonly ContextMenuStrip menu = new();
    readonly Font boldFont;
    readonly Dictionary<string, Image?> images = [];
    readonly Func<IReadOnlyList<Game>> recentGames;
    readonly Func<Game, bool> isRunning;
    readonly Action<Game> launch;
    readonly Action open;
    readonly Action exit;

    public TrayIcon(Func<IReadOnlyList<Game>> recentGames, Func<Game, bool> isRunning, Action<Game> launch, Action open, Action exit)
    {
        WindowsFormsSynchronizationContext.AutoInstall = false;
        this.recentGames = recentGames;
        this.isRunning = isRunning;
        this.launch = launch;
        this.open = open;
        this.exit = exit;
        boldFont = new Font(menu.Font, FontStyle.Bold);
        menu.Opening += (_, _) => Rebuild();
        Rebuild();

        icon = new NotifyIcon { Icon = LoadAppIcon(), Text = "GameSync", ContextMenuStrip = menu, Visible = true };
        icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) open();
        };
    }

    public void ShowHint(string text) => icon.ShowBalloonTip(5000, "GameSync", text, ToolTipIcon.Info);

    public void SetPlaying(IReadOnlyList<string> games)
    {
        var text = games.Count == 0 ? "GameSync" : $"GameSync · {string.Join(", ", games)}";
        icon.Text = text.Length > MaxTooltip ? text[..(MaxTooltip - 1)] + "…" : text;
    }

    void Rebuild()
    {
        menu.Items.Clear();
        menu.Items.Add(new ToolStripMenuItem(T("Jugados recientemente", "Recently played")) { Enabled = false });

        var recent = recentGames();
        if (recent.Count == 0)
            menu.Items.Add(new ToolStripMenuItem(T("Todavía no abriste juegos desde GameSync", "You haven't launched any games from GameSync yet")) { Enabled = false });
        foreach (var game in recent.Take(MaxRecent))
        {
            var text = isRunning(game) ? $"{game.Name}  ·  {T("abierto", "open")}" : game.Name;
            menu.Items.Add(new ToolStripMenuItem(text.Replace("&", "&&"), ImageFor(game), (_, _) => launch(game)));
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(T("Abrir GameSync", "Open GameSync"), null, (_, _) => open()) { Font = boldFont });
        menu.Items.Add(new ToolStripMenuItem(T("Iniciar con Windows", "Start with Windows"), null, (_, _) => WindowsStartup.Apply(!WindowsStartup.IsEnabled()))
        {
            Checked = WindowsStartup.IsEnabled(),
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(T("Salir", "Exit"), null, (_, _) => exit()));
    }

    Image? ImageFor(Game game)
    {
        if (images.TryGetValue(game.Id, out var cached)) return cached;
        Image? image = null;
        try
        {
            if (game.IconPath is { } path && File.Exists(path)) image = LoadImage(path);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or System.ComponentModel.Win32Exception)
        {
            Log.Write($"No se pudo cargar el ícono de {game.Name}: {ex.Message}");
        }
        images[game.Id] = image;
        return image;
    }

    static Image? LoadImage(string path)
    {
        var extension = Path.GetExtension(path);
        if (extension.Equals(".ico", StringComparison.OrdinalIgnoreCase))
        {
            using var ico = new Icon(path, 16, 16);
            return ico.ToBitmap();
        }
        if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            using var exeIcon = Icon.ExtractAssociatedIcon(path);
            return exeIcon?.ToBitmap();
        }
        return null;
    }

    static Icon LoadAppIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/GameSync.ico"));
        using var stream = resource.Stream;
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        menu.Dispose();
        boldFont.Dispose();
        foreach (var image in images.Values) image?.Dispose();
    }
}
