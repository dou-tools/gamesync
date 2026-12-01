using System.Text.RegularExpressions;

namespace GameSync.Launchers;

static partial class ExeHeuristics
{
    static readonly string[] IgnoredFileFragments =
    [
        "crash", "unins", "setup", "redist", "dxsetup", "launcher", "server", "origin", "ealink",
        "easyanticheat", "battleye", "install", "update", "gamelaunchhelper", "bootstrap", "cleanup",
        "reporter", "awesomium", "cef", "vc_redist", "vcredist", "dotnet", "subprocess", "prereq", "eossdk",
    ];

    static readonly string[] IgnoredDirectoryFragments = ["_commonredist", "redist", "installer", "dotnet", "directx", "prereq"];

    static readonly HashSet<string> SourceEngineExes = ["hl2", "cs2", "csgo", "dota2", "bms"];

    public static string? FindBestExe(string rootDirectory, IEnumerable<string?> nameHints, int maxDepth = 5)
    {
        if (!Directory.Exists(rootDirectory)) return null;

        var hints = nameHints
            .Where(h => !string.IsNullOrWhiteSpace(h))
            .Select(h => Clean(h!))
            .Where(h => h.Length > 0)
            .ToArray();

        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = maxDepth,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };

        string? best = null;
        var bestScore = double.MinValue;
        try
        {
            foreach (var exe in Directory.EnumerateFiles(rootDirectory, "*.exe", options))
            {
                var relativeDir = (Path.GetDirectoryName(Path.GetRelativePath(rootDirectory, exe)) ?? "").ToLowerInvariant();
                if (IgnoredDirectoryFragments.Any(relativeDir.Contains)) continue;

                var fileName = Path.GetFileNameWithoutExtension(exe).ToLowerInvariant();
                if (IgnoredFileFragments.Any(fileName.Contains)) continue;

                var score = Score(exe, fileName, relativeDir, hints);
                if (score <= bestScore) continue;
                bestScore = score;
                best = exe;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return best;
    }

    static double Score(string exePath, string fileName, string relativeDir, string[] hints)
    {
        double score = 0;
        var clean = Clean(fileName);

        if (SourceEngineExes.Contains(clean)) score += 100;

        if (hints.Contains(clean)) score += 200;
        else if (clean.Length > 2 && hints.Any(h => h.Contains(clean, StringComparison.Ordinal))) score += 50;

        if (relativeDir.Length == 0) score += 10;

        try
        {
            score += Math.Min(new FileInfo(exePath).Length / (1024.0 * 1024.0), 20);
        }
        catch (IOException)
        {
        }
        return score;
    }

    static string Clean(string value) => NonAlphanumeric().Replace(value.ToLowerInvariant(), "");

    [GeneratedRegex("[^a-z0-9]")]
    private static partial Regex NonAlphanumeric();
}
