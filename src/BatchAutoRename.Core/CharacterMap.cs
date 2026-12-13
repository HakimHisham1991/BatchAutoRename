namespace BatchAutoRename;

public sealed class CharacterMap
{
    private readonly List<(string From, string To)> _rules = [];

    public static CharacterMap Parse(string? text)
    {
        var map = new CharacterMap();
        if (string.IsNullOrWhiteSpace(text))
        {
            return map;
        }

        var lines = text.Replace("\r\n", "\n").Split('\n');
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            var split = line.IndexOf("=>", StringComparison.Ordinal);
            var width = 2;
            if (split < 0)
            {
                split = line.IndexOf('=');
                width = 1;
            }

            if (split < 0)
            {
                split = line.IndexOf('>');
                width = 1;
            }

            if (split <= 0)
            {
                continue;
            }

            map._rules.Add((line[..split], line[(split + width)..]));
        }

        return map;
    }

    public bool HasRules => _rules.Count > 0;

    public string Apply(string value)
    {
        foreach (var (from, to) in _rules)
        {
            if (from.Length == 0)
            {
                continue;
            }

            value = value.Replace(from, to, StringComparison.Ordinal);
        }

        return value;
    }
}
