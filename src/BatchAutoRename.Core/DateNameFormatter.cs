namespace BatchAutoRename;

public static class DateNameFormatter
{
    public static bool TryFormat(FileEntry entry, RenameCriteria criteria, out string text, out string? warning)
    {
        text = "";
        warning = null;
        if (criteria.DateMode == DatePlacement.None)
        {
            return false;
        }

        if (!TryResolve(entry, criteria.DateKind, out var moment, out warning))
        {
            return false;
        }

        if (criteria.DateOffsetHours != 0)
        {
            moment = moment.AddHours(criteria.DateOffsetHours);
        }

        text = criteria.DateFormat == DateFormatKind.Custom
            ? Custom(moment, criteria.DateCustom)
            : Preset(moment, criteria);
        return true;
    }

    public static string Place(string stem, string dateText, DatePlacement placement, string separator)
    {
        if (string.IsNullOrEmpty(dateText) || placement == DatePlacement.None)
        {
            return stem;
        }

        return placement == DatePlacement.Prefix
            ? dateText + separator + stem
            : stem + separator + dateText;
    }

    private static bool TryResolve(FileEntry entry, DateKind kind, out DateTime moment, out string? warning)
    {
        warning = null;
        moment = default;
        switch (kind)
        {
            case DateKind.CreationCurrent:
                moment = entry.Created;
                return true;
            case DateKind.ModifiedCurrent:
                moment = entry.Modified;
                return true;
            case DateKind.AccessedCurrent:
                moment = entry.Accessed;
                return true;
            case DateKind.Current:
                moment = DateTime.Now;
                return true;
            case DateKind.CreationNew:
                if (entry.PendingCreated is null)
                {
                    warning = "Creation (New) is selected, but no new created timestamp has been assigned.";
                    return false;
                }

                moment = entry.PendingCreated.Value;
                return true;
            case DateKind.ModifiedNew:
                if (entry.PendingModified is null)
                {
                    warning = "Modified (New) is selected, but no new modified timestamp has been assigned.";
                    return false;
                }

                moment = entry.PendingModified.Value;
                return true;
            case DateKind.AccessedNew:
                if (entry.PendingAccessed is null)
                {
                    warning = "Accessed (New) is selected, but no new accessed timestamp has been assigned.";
                    return false;
                }

                moment = entry.PendingAccessed.Value;
                return true;
            case DateKind.TakenOriginal:
                return Taken(entry.TakenOriginal, "Date Taken (Original) needs Exif extraction and a photo date.", out moment, out warning);
            case DateKind.TakenDigitized:
                return Taken(entry.TakenDigitized, "Date Taken (Digitized) needs Exif extraction and a photo date.", out moment, out warning);
            case DateKind.TakenModified:
                return Taken(entry.TakenModified, "Date Taken (Modified) needs Exif extraction and a photo date.", out moment, out warning);
            case DateKind.TakenRecent:
                var newest = new DateTime?[] { entry.TakenOriginal, entry.TakenDigitized, entry.TakenModified }
                    .Where(value => value.HasValue)
                    .Select(value => value!.Value)
                    .OrderByDescending(value => value)
                    .Cast<DateTime?>()
                    .FirstOrDefault();
                return Taken(newest, "Taken (Recent) needs Exif extraction and a photo date.", out moment, out warning);
            default:
                warning = "The date type is not recognized.";
                return false;
        }
    }

    private static bool Taken(DateTime? value, string message, out DateTime moment, out string? warning)
    {
        if (value is null)
        {
            moment = default;
            warning = message;
            return false;
        }

        moment = value.Value;
        warning = null;
        return true;
    }

    private static string Preset(DateTime moment, RenameCriteria criteria)
    {
        var year = criteria.DateCentury ? moment.ToString("yyyy", CultureInfo.InvariantCulture) : moment.ToString("yy", CultureInfo.InvariantCulture);
        var month = moment.ToString("MM", CultureInfo.InvariantCulture);
        var day = moment.ToString("dd", CultureInfo.InvariantCulture);
        var hour = moment.ToString("HH", CultureInfo.InvariantCulture);
        var minute = moment.ToString("mm", CultureInfo.InvariantCulture);
        var second = moment.ToString("ss", CultureInfo.InvariantCulture);
        var seg = criteria.DateSegment;
        var date = criteria.DateFormat switch
        {
            DateFormatKind.Mdy or DateFormatKind.MdyHm or DateFormatKind.MdyHms => Join(seg, month, day, year),
            DateFormatKind.Ymd or DateFormatKind.YmdHm or DateFormatKind.YmdHms => Join(seg, year, month, day),
            _ => Join(seg, day, month, year),
        };
        var withTime = criteria.DateFormat is DateFormatKind.DmyHm or DateFormatKind.MdyHm or DateFormatKind.YmdHm
            or DateFormatKind.DmyHms or DateFormatKind.MdyHms or DateFormatKind.YmdHms;
        if (!withTime)
        {
            return date;
        }

        var time = criteria.DateFormat is DateFormatKind.DmyHms or DateFormatKind.MdyHms or DateFormatKind.YmdHms
            ? Join(seg, hour, minute, second)
            : Join(seg, hour, minute);
        return Join(seg, date, time);
    }

    public static string Custom(DateTime moment, string pattern)
    {
        var result = new StringBuilder();
        for (var i = 0; i < pattern.Length;)
        {
            if (Match(pattern, i, "YYYY"))
            {
                result.Append(moment.ToString("yyyy", CultureInfo.InvariantCulture));
                i += 4;
            }
            else if (Match(pattern, i, "YY"))
            {
                result.Append(moment.ToString("yy", CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (Match(pattern, i, "MMMM"))
            {
                result.Append(moment.ToString("MMMM", CultureInfo.InvariantCulture));
                i += 4;
            }
            else if (Match(pattern, i, "MMM"))
            {
                result.Append(moment.ToString("MMM", CultureInfo.InvariantCulture));
                i += 3;
            }
            else if (Match(pattern, i, "MM"))
            {
                result.Append(moment.ToString("MM", CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (Match(pattern, i, "DD"))
            {
                result.Append(moment.ToString("dd", CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (Match(pattern, i, "HH"))
            {
                result.Append(moment.ToString("HH", CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (Match(pattern, i, "NN"))
            {
                result.Append(moment.ToString("mm", CultureInfo.InvariantCulture));
                i += 2;
            }
            else if (Match(pattern, i, "SS"))
            {
                result.Append(moment.ToString("ss", CultureInfo.InvariantCulture));
                i += 2;
            }
            else
            {
                result.Append(pattern[i]);
                i++;
            }
        }

        return result.ToString();
    }

    private static bool Match(string pattern, int index, string token)
    {
        return index + token.Length <= pattern.Length
            && string.CompareOrdinal(pattern, index, token, 0, token.Length) == 0;
    }

    private static string Join(string separator, params string[] parts)
    {
        return string.Join(separator, parts);
    }
}
