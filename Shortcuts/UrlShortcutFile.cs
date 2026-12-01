using System.Text;

namespace GameSync.Shortcuts;

static class UrlShortcutFile
{
    public static string Build(string url, string? iconFile, string section, string gameId)
    {
        var sb = new StringBuilder();
        sb.Append("[InternetShortcut]\r\n");
        sb.Append("URL=").Append(url).Append("\r\n");
        if (!string.IsNullOrEmpty(iconFile))
        {
            sb.Append("IconIndex=0\r\n");
            sb.Append("IconFile=").Append(iconFile).Append("\r\n");
        }
        sb.Append('[').Append(section).Append("]\r\n");
        sb.Append("Id=").Append(gameId).Append("\r\n");
        return sb.ToString();
    }

    public static Dictionary<string, Dictionary<string, string>> Parse(string text)
    {
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string>? current = null;

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] is ';' or '#') continue;

            if (line[0] == '[' && line[^1] == ']')
            {
                var name = line[1..^1].Trim();
                if (!sections.TryGetValue(name, out current))
                {
                    current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sections[name] = current;
                }
                continue;
            }

            var eq = line.IndexOf('=');
            if (current != null && eq > 0) current[line[..eq].Trim()] = line[(eq + 1)..].Trim();
        }
        return sections;
    }

    public static string? Get(Dictionary<string, Dictionary<string, string>> ini, string section, string key) =>
        ini.TryGetValue(section, out var values) && values.TryGetValue(key, out var value) ? value : null;
}
