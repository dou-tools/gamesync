using System.Windows.Media;
using GameSync.Games;

namespace GameSync.UI;

static class LauncherStyle
{
    static readonly Dictionary<Launcher, SolidColorBrush> Brushes = new()
    {
        [Launcher.Steam] = Frozen(0x66, 0xA3, 0xFF),
        [Launcher.Epic] = Frozen(0xD0, 0xD4, 0xDA),
        [Launcher.Riot] = Frozen(0xFF, 0x5A, 0x5F),
        [Launcher.Xbox] = Frozen(0x4C, 0xC2, 0x6A),
        [Launcher.Roblox] = Frozen(0xF5, 0xC5, 0x42),
    };

    public static readonly SolidColorBrush AllBrush = Frozen(0x6E, 0x8B, 0xFF);

    public static SolidColorBrush BrushFor(Launcher launcher) => Brushes[launcher];

    public static Brush ArtBackgroundFor(Launcher launcher)
    {
        var tint = Brushes[launcher].Color;
        var brush = new LinearGradientBrush(Color.FromArgb(0x38, tint.R, tint.G, tint.B), Color.FromRgb(0x1A, 0x1E, 0x25), 60);
        brush.Freeze();
        return brush;
    }

    public static SolidColorBrush Frozen(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
