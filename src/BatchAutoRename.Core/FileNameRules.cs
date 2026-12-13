namespace BatchAutoRename;

public static class FileNameRules
{
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    public static void Split(string fileName, out string stem, out string extension)
    {
        var dot = fileName.LastIndexOf('.');
        if (dot <= 0)
        {
            stem = fileName;
            extension = "";
            return;
        }

        stem = fileName[..dot];
        extension = fileName[(dot + 1)..];
    }

    public static string Join(string stem, string extension)
    {
        if (string.IsNullOrEmpty(extension))
        {
            return stem;
        }

        return stem + "." + extension.TrimStart('.');
    }

    public static bool IsValidFileName(string fileName, out string reason)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            reason = "The new name is empty.";
            return false;
        }

        if (fileName.Length > 255)
        {
            reason = "The new name is longer than 255 characters.";
            return false;
        }

        if (fileName.EndsWith(' ') || fileName.EndsWith('.'))
        {
            reason = "Windows names cannot end with a space or a period.";
            return false;
        }

        foreach (var ch in fileName)
        {
            if (ch is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*' || char.IsControl(ch))
            {
                reason = "The name contains a character Windows rejects: \\ / : * ? \" < > |";
                return false;
            }
        }

        var stem = fileName;
        var dot = fileName.IndexOf('.');
        if (dot >= 0)
        {
            stem = fileName[..dot];
        }

        if (Reserved.Contains(stem))
        {
            reason = "The name is a reserved Windows device name.";
            return false;
        }

        reason = "";
        return true;
    }

    public static string FormatSize(long bytes, SizeDisplay display)
    {
        if (display == SizeDisplay.Bytes)
        {
            return bytes.ToString(CultureInfo.InvariantCulture);
        }

        double value = bytes;
        string unit = "B";
        if (display == SizeDisplay.Mixed)
        {
            if (bytes >= 1_073_741_824)
            {
                value = bytes / 1_073_741_824d;
                unit = "GB";
            }
            else if (bytes >= 1_048_576)
            {
                value = bytes / 1_048_576d;
                unit = "MB";
            }
            else if (bytes >= 1024)
            {
                value = bytes / 1024d;
                unit = "KB";
            }

            return unit == "B"
                ? bytes.ToString(CultureInfo.InvariantCulture)
                : value.ToString("0.##", CultureInfo.InvariantCulture) + " " + unit;
        }

        var divisor = display switch
        {
            SizeDisplay.Kilobytes => 1024d,
            SizeDisplay.Megabytes => 1_048_576d,
            SizeDisplay.Gigabytes => 1_073_741_824d,
            _ => 1d,
        };
        unit = display switch
        {
            SizeDisplay.Kilobytes => "KB",
            SizeDisplay.Megabytes => "MB",
            SizeDisplay.Gigabytes => "GB",
            _ => "B",
        };
        return (bytes / divisor).ToString("0.##", CultureInfo.InvariantCulture) + " " + unit;
    }
}
