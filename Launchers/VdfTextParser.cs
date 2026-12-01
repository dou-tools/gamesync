using System.Text;

namespace GameSync.Launchers;

static class VdfTextParser
{
    public static KeyValue ParseFile(string path) => Parse(File.ReadAllText(path, Encoding.UTF8));

    public static KeyValue Parse(string text)
    {
        var root = new KeyValue("");
        var stack = new Stack<KeyValue>();
        stack.Push(root);
        string? pendingKey = null;
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }
            if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n') i++;
                continue;
            }
            if (c == '{')
            {
                var node = new KeyValue(pendingKey ?? "");
                stack.Peek().Children.Add(node);
                stack.Push(node);
                pendingKey = null;
                i++;
                continue;
            }
            if (c == '}')
            {
                if (stack.Count > 1) stack.Pop();
                pendingKey = null;
                i++;
                continue;
            }

            var quoted = c == '"';
            var token = quoted ? ReadQuoted(text, ref i) : ReadUnquoted(text, ref i);
            if (!quoted && token.StartsWith('[') && token.EndsWith(']')) continue;

            if (pendingKey == null)
            {
                pendingKey = token;
            }
            else
            {
                stack.Peek().Children.Add(new KeyValue(pendingKey, token));
                pendingKey = null;
            }
        }
        return root;
    }

    static string ReadQuoted(string text, ref int i)
    {
        var sb = new StringBuilder();
        i++;
        while (i < text.Length)
        {
            var c = text[i++];
            if (c == '"') break;
            if (c == '\\' && i < text.Length)
            {
                var next = text[i++];
                sb.Append(next switch { 'n' => '\n', 't' => '\t', _ => next });
                continue;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    static string ReadUnquoted(string text, ref int i)
    {
        var start = i;
        while (i < text.Length && !char.IsWhiteSpace(text[i]) && text[i] is not ('{' or '}' or '"')) i++;
        return text[start..i];
    }
}
