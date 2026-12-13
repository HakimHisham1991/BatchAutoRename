namespace BatchAutoRename;

public static class NumberFormatter
{
    public static string Format(int value, RenameCriteria criteria)
    {
        if (criteria.NumberRoman != RomanStyle.None)
        {
            if (value < 1)
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            var roman = ToRoman(value);
            return criteria.NumberRoman == RomanStyle.Lower ? roman.ToLowerInvariant() : roman;
        }

        if (criteria.NumberAlpha != AlphaSequence.None)
        {
            if (value < 1)
            {
                return value.ToString(CultureInfo.InvariantCulture);
            }

            var letters = ToAlpha(value);
            return criteria.NumberAlpha == AlphaSequence.Lower ? letters.ToLowerInvariant() : letters;
        }

        var radix = criteria.NumberBase;
        if (radix < 2 || radix > 36)
        {
            radix = 10;
        }

        var text = ToBase(value, radix);
        if (criteria.NumberPad > text.Length)
        {
            var sign = "";
            if (text.StartsWith('-'))
            {
                sign = "-";
                text = text[1..];
            }

            text = sign + text.PadLeft(criteria.NumberPad, '0');
        }

        return text;
    }

    public static string ToRoman(int value)
    {
        var map = new (int Number, string Symbol)[]
        {
            (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
            (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
            (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
        };
        var result = new StringBuilder();
        foreach (var (number, symbol) in map)
        {
            while (value >= number)
            {
                result.Append(symbol);
                value -= number;
            }
        }

        return result.ToString();
    }

    public static string ToAlpha(int value)
    {
        var result = new StringBuilder();
        while (value > 0)
        {
            value--;
            result.Insert(0, (char)('A' + (value % 26)));
            value /= 26;
        }

        return result.ToString();
    }

    public static string ToBase(int value, int radix)
    {
        if (value == 0)
        {
            return "0";
        }

        var negative = value < 0;
        var remaining = negative ? -(long)value : value;
        var digits = new StringBuilder();
        while (remaining > 0)
        {
            var digit = (int)(remaining % radix);
            digits.Insert(0, digit < 10 ? (char)('0' + digit) : (char)('A' + digit - 10));
            remaining /= radix;
        }

        if (negative)
        {
            digits.Insert(0, '-');
        }

        return digits.ToString();
    }
}
