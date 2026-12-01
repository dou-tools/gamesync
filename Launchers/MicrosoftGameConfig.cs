using System.Xml;
using System.Xml.Linq;

namespace GameSync.Launchers;

sealed record MicrosoftGameConfig(string? DisplayName, IReadOnlyList<string> Executables, string? Logo)
{
    const string FileName = "MicrosoftGame.config";

    public static MicrosoftGameConfig? TryLoad(string packageDirectory)
    {
        var path = Path.Combine(packageDirectory, FileName);
        try
        {
            return File.Exists(path) ? Parse(File.ReadAllText(path)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
        {
            return null;
        }
    }

    static MicrosoftGameConfig Parse(string xml)
    {
        var doc = XDocument.Parse(xml);
        var shell = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ShellVisuals");

        var displayName = shell?.Attribute("DefaultDisplayName")?.Value;
        if (displayName != null && displayName.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase)) displayName = null;

        var executables = doc.Descendants()
            .Where(e => e.Name.LocalName == "Executable")
            .Where(e => !string.Equals(e.Attribute("IsDevOnly")?.Value, "true", StringComparison.OrdinalIgnoreCase))
            .Select(e => e.Attribute("Name")?.Value)
            .OfType<string>()
            .Where(n => n.Length > 0)
            .ToList();

        var logo = shell?.Attribute("Square150x150Logo")?.Value ?? shell?.Attribute("StoreLogo")?.Value;
        return new MicrosoftGameConfig(string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(), executables, logo);
    }
}
