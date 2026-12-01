using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace GameSync.Games;

static class GameProcesses
{
    const uint QueryLimitedInformation = 0x1000;

    public static IReadOnlySet<string> ExecutableNames(string installPath)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            MaxRecursionDepth = 6,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
        };
        try
        {
            return Directory.EnumerateFiles(installPath, "*.exe", options)
                .Select(Path.GetFileNameWithoutExtension)
                .OfType<string>()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new HashSet<string>();
        }
    }

    public static bool IsRunning(IReadOnlyList<string> roots, IReadOnlySet<string> names)
    {
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                var path = ImagePath(process.Id);
                var matches = path != null
                    ? roots.Any(root => path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    : names.Contains(process.ProcessName);
                if (matches) return true;
            }
        }
        return false;
    }

    public static IReadOnlyList<string> RootsOf(string installPath)
    {
        var roots = new List<string> { WithSeparator(installPath) };
        try
        {
            if (new DirectoryInfo(installPath).ResolveLinkTarget(true) is { } target) roots.Add(WithSeparator(target.FullName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return roots;
    }

    static string WithSeparator(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)) + Path.DirectorySeparatorChar;

    static string? ImagePath(int processId)
    {
        var handle = OpenProcess(QueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero) return null;
        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;
            return QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString(0, size) : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
    static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);

    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr handle);
}
