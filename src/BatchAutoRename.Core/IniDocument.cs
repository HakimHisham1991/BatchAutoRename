namespace BatchAutoRename;

public static class IniDocument
{
    public static Dictionary<string, Dictionary<string, string>> Read(string path)
    {
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
        {
            return sections;
        }

        var current = "General";
        sections[current] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in File.ReadLines(path))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                current = line[1..^1].Trim();
                if (!sections.ContainsKey(current))
                {
                    sections[current] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }

                continue;
            }

            var split = line.IndexOf('=');
            if (split <= 0)
            {
                continue;
            }

            var key = line[..split].Trim();
            var value = Unquote(line[(split + 1)..].Trim());
            sections[current][key] = value;
        }

        return sections;
    }

    public static void Write(string path, IEnumerable<(string Section, IReadOnlyList<(string Key, string Value)> Keys)> sections)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new StringBuilder();
        foreach (var (section, keys) in sections)
        {
            builder.Append('[').Append(section).AppendLine("]");
            foreach (var (key, value) in keys)
            {
                builder.Append(key).Append('=').AppendLine(Quote(value));
            }

            builder.AppendLine();
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public static string Get(Dictionary<string, Dictionary<string, string>> sections, string section, string key, string fallback)
    {
        if (sections.TryGetValue(section, out var keys) && keys.TryGetValue(key, out var value))
        {
            return value;
        }

        return fallback;
    }

    public static string Unquote(string value)
    {
        if (value.Length >= 2 && value.StartsWith('"') && value.EndsWith('"'))
        {
            return value[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
        }

        return value;
    }

    public static string Quote(string value)
    {
        if (value.Length == 0 || value.Any(ch => char.IsWhiteSpace(ch) || ch is '"' or ';' or '#' or '='))
        {
            return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        return value;
    }
}
