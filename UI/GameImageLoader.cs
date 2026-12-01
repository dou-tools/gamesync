using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GameSync.UI;

enum ArtKind { None, Cover, Logo }

sealed record GameArt(ImageSource? Image, ArtKind Kind)
{
    public static readonly GameArt Empty = new(null, ArtKind.None);
}

static class GameImageLoader
{
    const int IconSize = 256;

    public static GameArt Load(string? coverPath, string? iconPath)
    {
        if (TryLoadBitmap(coverPath, 320) is { } cover)
            return new GameArt(cover, cover.PixelHeight >= cover.PixelWidth * 1.2 ? ArtKind.Cover : ArtKind.Logo);

        if (string.IsNullOrEmpty(iconPath) || !File.Exists(iconPath)) return GameArt.Empty;

        ImageSource? icon = Path.GetExtension(iconPath).ToLowerInvariant() switch
        {
            ".ico" => TryLoadIco(iconPath),
            ".exe" or ".dll" => TryExtractIcon(iconPath),
            _ => TryLoadBitmap(iconPath, IconSize),
        };
        return icon == null ? GameArt.Empty : new GameArt(icon, ArtKind.Logo);
    }

    static BitmapSource? TryLoadBitmap(string? path, int decodeWidth)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(path);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            image.DecodePixelWidth = decodeWidth;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException or InvalidOperationException)
        {
            return null;
        }
    }

    static BitmapSource? TryLoadIco(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var largest = decoder.Frames.MaxBy(f => f.PixelWidth);
            largest?.Freeze();
            return largest;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    static BitmapSource? TryExtractIcon(string path)
    {
        var handles = new IntPtr[1];
        var ids = new uint[1];
        var count = PrivateExtractIcons(path, 0, IconSize, IconSize, handles, ids, 1, 0);
        if (count == 0 || count == uint.MaxValue || handles[0] == IntPtr.Zero) return null;

        try
        {
            var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(handles[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            DestroyIcon(handles[0]);
        }
    }

    [DllImport("user32.dll", EntryPoint = "PrivateExtractIconsW", CharSet = CharSet.Unicode)]
    static extern uint PrivateExtractIcons(string fileName, int iconIndex, int cx, int cy, IntPtr[] icons, uint[] iconIds, uint count, uint flags);

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);
}
