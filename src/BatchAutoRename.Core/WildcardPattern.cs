namespace BatchAutoRename;

public static class WildcardPattern
{
    public static bool Matches(string fileName, string filter, bool matchCase)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return true;
        }

        var comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var parts = filter.Split([';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return true;
        }

        foreach (var part in parts)
        {
            if (IsMatch(fileName, part, comparison))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMatch(string fileName, string pattern, StringComparison comparison)
    {
        if (pattern.Contains('*') || pattern.Contains('?'))
        {
            var regex = "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            var options = comparison == StringComparison.Ordinal ? RegexOptions.None : RegexOptions.IgnoreCase;
            return Regex.IsMatch(fileName, regex, options | RegexOptions.CultureInvariant);
        }

        return fileName.Contains(pattern, comparison);
    }
}
