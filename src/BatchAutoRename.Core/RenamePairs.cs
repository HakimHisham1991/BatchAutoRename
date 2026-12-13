namespace BatchAutoRename;

public sealed class RenamePair
{
    public required string From { get; init; }
    public required string To { get; init; }
}

public static class RenamePairs
{
    public static IReadOnlyList<RenamePair> Parse(string? text)
    {
        var pairs = new List<RenamePair>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return pairs;
        }

        var lines = text.Replace("\r\n", "\n").Split('\n');
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            if (!TrySplit(line, out var from, out var to))
            {
                continue;
            }

            if (from.Length == 0)
            {
                continue;
            }

            pairs.Add(new RenamePair { From = from, To = to });
        }

        return pairs;
    }

    public static bool TryMatch(IReadOnlyList<RenamePair> pairs, FileEntry entry, out string newFileName)
    {
        foreach (var pair in pairs)
        {
            if (string.Equals(pair.From, entry.FileName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(pair.From, entry.FullPath, StringComparison.OrdinalIgnoreCase))
            {
                newFileName = pair.To;
                return true;
            }
        }

        newFileName = "";
        return false;
    }

    private static bool TrySplit(string line, out string from, out string to)
    {
        var markers = new[] { "=>", "\t", "|", "," };
        foreach (var marker in markers)
        {
            var index = line.IndexOf(marker, StringComparison.Ordinal);
            if (index <= 0)
            {
                continue;
            }

            from = Unquote(line[..index].Trim());
            to = Unquote(line[(index + marker.Length)..].Trim());
            return true;
        }

        from = "";
        to = "";
        return false;
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 && value.StartsWith('"') && value.EndsWith('"'))
        {
            return value[1..^1];
        }

        return value;
    }
}
