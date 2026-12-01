using System.Text;

namespace GameSync.Core;

static class FileNames
{
    static readonly HashSet<char> Invalid = [.. Path.GetInvalidFileNameChars()];

    public static string ToSafeFileName(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (var c in name)
        {
            if (!Invalid.Contains(c)) sb.Append(c);
        }
        var result = string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.', ' ');
        return result.Length == 0 ? Lang.T("Juego", "Game") : result;
    }

    public static string? NormalizeDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Trim().Trim('"')));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    public static bool PathsEqual(string? a, string? b)
    {
        var na = NormalizeDirectory(a);
        return na != null && string.Equals(na, NormalizeDirectory(b), StringComparison.OrdinalIgnoreCase);
    }
}
