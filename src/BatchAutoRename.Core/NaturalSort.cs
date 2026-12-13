namespace BatchAutoRename;

public static class NaturalSort
{
    public static int Compare(string? left, string? right, bool logical)
    {
        left ??= "";
        right ??= "";
        if (!logical)
        {
            return string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
        }

        var i = 0;
        var j = 0;
        while (i < left.Length && j < right.Length)
        {
            var leftDigit = char.IsDigit(left[i]);
            var rightDigit = char.IsDigit(right[j]);
            if (leftDigit && rightDigit)
            {
                var iStart = i;
                var jStart = j;
                while (i < left.Length && char.IsDigit(left[i]))
                {
                    i++;
                }

                while (j < right.Length && char.IsDigit(right[j]))
                {
                    j++;
                }

                var leftNumber = left.AsSpan(iStart, i - iStart).TrimStart('0');
                var rightNumber = right.AsSpan(jStart, j - jStart).TrimStart('0');
                if (leftNumber.Length == 0)
                {
                    leftNumber = "0";
                }

                if (rightNumber.Length == 0)
                {
                    rightNumber = "0";
                }

                var byLength = leftNumber.Length.CompareTo(rightNumber.Length);
                if (byLength != 0)
                {
                    return byLength;
                }

                var byDigits = leftNumber.CompareTo(rightNumber, StringComparison.Ordinal);
                if (byDigits != 0)
                {
                    return byDigits;
                }

                continue;
            }

            var compare = char.ToUpperInvariant(left[i]).CompareTo(char.ToUpperInvariant(right[j]));
            if (compare != 0)
            {
                return compare;
            }

            i++;
            j++;
        }

        return left.Length.CompareTo(right.Length);
    }
}
