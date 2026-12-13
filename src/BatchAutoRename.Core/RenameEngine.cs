namespace BatchAutoRename;

public static class RenameEngine
{
    public static IReadOnlyList<RenamePreview> Build(
        IReadOnlyList<FileEntry> items,
        IReadOnlyList<bool>? selected,
        RenameCriteria criteria,
        string? scanRoot,
        IReadOnlyList<RenamePair>? pairs,
        out int nextNumber)
    {
        pairs ??= [];
        var numbers = AssignNumbers(items, selected, criteria, out nextNumber);
        var previews = new List<RenamePreview>(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var isSelected = selected is null || (i < selected.Count && selected[i]);
            previews.Add(isSelected
                ? BuildOne(items[i], true, numbers[i], criteria, scanRoot, pairs)
                : Unchanged(items[i]));
        }

        ResolveCollisions(previews, criteria);
        return previews;
    }

    private static int?[] AssignNumbers(
        IReadOnlyList<FileEntry> items,
        IReadOnlyList<bool>? selected,
        RenameCriteria criteria,
        out int nextNumber)
    {
        var numbers = new int?[items.Count];
        nextNumber = criteria.NumberStart;
        if (!criteria.NumberEnabled || criteria.NumberMode == NumberPlacement.None)
        {
            return numbers;
        }

        var order = new List<int>();
        for (var i = 0; i < items.Count; i++)
        {
            if (selected is null || (i < selected.Count && selected[i]))
            {
                order.Add(i);
            }
        }

        if (criteria.ReverseOrder)
        {
            order.Reverse();
        }

        var counter = criteria.NumberStart;
        string? lastDir = null;
        string? lastPrefix = null;
        var started = false;
        foreach (var index in order)
        {
            var entry = items[index];
            var prefix = criteria.NumberBreak > 0
                ? entry.FileName[..Math.Min(criteria.NumberBreak, entry.FileName.Length)]
                : null;
            var reset = false;
            if (started && criteria.NumberRestartEachFolder
                && !string.Equals(entry.DirectoryPath, lastDir, StringComparison.OrdinalIgnoreCase))
            {
                reset = true;
            }

            if (started && prefix is not null
                && !string.Equals(prefix, lastPrefix, StringComparison.OrdinalIgnoreCase))
            {
                reset = true;
            }

            if (reset)
            {
                counter = criteria.NumberStart;
            }

            numbers[index] = counter;
            counter += criteria.NumberIncrement;
            lastDir = entry.DirectoryPath;
            lastPrefix = prefix;
            started = true;
        }

        nextNumber = counter;
        return numbers;
    }

    private static RenamePreview Unchanged(FileEntry entry)
    {
        return new RenamePreview
        {
            Entry = entry,
            Selected = false,
            NewFileName = entry.FileName,
            DestinationDirectory = entry.DirectoryPath,
            Status = RenameStatus.Unchanged,
            Message = "",
            DebugText = "Not selected.",
        };
    }

    private static RenamePreview BuildOne(
        FileEntry entry,
        bool isSelected,
        int? number,
        RenameCriteria criteria,
        string? scanRoot,
        IReadOnlyList<RenamePair> pairs)
    {
        var trace = new List<string> { "Original name: " + entry.FileName };
        var warnings = new List<string>();
        string fileName;
        string? error = null;

        if (RenamePairs.TryMatch(pairs, entry, out var paired))
        {
            fileName = paired;
            trace.Add("Imported pair. Name=" + fileName);
        }
        else
        {
            var ignoreExtension = entry.IsDirectory
                ? criteria.IgnoreFolderExtensions
                : criteria.IgnoreFileExtensions;
            string stem;
            string extension;
            if (ignoreExtension)
            {
                stem = entry.FileName;
                extension = "";
            }
            else if (entry.IsDirectory)
            {
                FileNameRules.Split(entry.FileName, out stem, out extension);
            }
            else
            {
                stem = entry.Stem;
                extension = entry.Extension;
            }
            trace.Add("Components: Name=" + stem + ", Extension=" + extension);

            var map = CharacterMap.Parse(criteria.CharacterTranslations);
            if (map.HasRules)
            {
                stem = map.Apply(stem);
                trace.Add("Translations. Name=" + stem);
            }

            error = ApplyGroups(entry, criteria, number, ignoreExtension, ref stem, ref extension, trace, warnings);
            stem = ExpandTokens(stem, entry);
            fileName = ignoreExtension && (!criteria.ExtensionEnabled || criteria.ExtensionMode == ExtensionMode.Keep)
                ? stem
                : FileNameRules.Join(stem, extension);
        }

        fileName = fileName.Trim();
        trace.Add("Final Name: " + fileName);
        var directory = DestinationDirectory(entry, criteria, scanRoot);
        var status = RenameStatus.Ok;
        var message = "";
        if (error is not null)
        {
            status = RenameStatus.Invalid;
            message = error;
        }
        else if (!FileNameRules.IsValidFileName(fileName, out var reason))
        {
            status = RenameStatus.Invalid;
            message = reason;
        }
        else if (warnings.Count > 0)
        {
            status = RenameStatus.Warning;
            message = string.Join(" ", warnings);
        }

        var preview = new RenamePreview
        {
            Entry = entry,
            Selected = isSelected,
            NewFileName = fileName,
            DestinationDirectory = directory,
            Status = status,
            Message = message,
            DebugText = string.Join(Environment.NewLine, trace),
        };

        if (status != RenameStatus.Invalid && !preview.WillChange)
        {
            preview.Status = warnings.Count > 0 ? RenameStatus.Warning : RenameStatus.Unchanged;
        }

        return preview;
    }

    private static string? ApplyGroups(
        FileEntry entry,
        RenameCriteria criteria,
        int? number,
        bool ignoreExtension,
        ref string stem,
        ref string extension,
        List<string> trace,
        List<string> warnings)
    {
        if (criteria.RegexEnabled && criteria.RegexMatch.Length > 0)
        {
            try
            {
                var replacement = ConvertBackreferences(ExpandTokens(criteria.RegexReplace, entry));
                var options = RegexOptions.CultureInvariant;
                var timeout = TimeSpan.FromMilliseconds(250);
                if (criteria.RegexIncludeExtension)
                {
                    var whole = FileNameRules.Join(stem, extension);
                    whole = Regex.Replace(whole, criteria.RegexMatch, replacement, options, timeout);
                    FileNameRules.Split(whole, out stem, out extension);
                }
                else
                {
                    stem = Regex.Replace(stem, criteria.RegexMatch, replacement, options, timeout);
                }

                trace.Add("Finished Group 1. Name=" + stem);
            }
            catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
            {
                return "Regular expression is invalid.";
            }
        }

        if (criteria.NameEnabled && criteria.NameMode != NameMode.Keep)
        {
            stem = criteria.NameMode switch
            {
                NameMode.Remove => "",
                NameMode.Fixed => ExpandTokens(criteria.NameFixed, entry),
                NameMode.Reverse => new string(stem.Reverse().ToArray()),
                _ => stem,
            };
            trace.Add("Finished Group 2. Name=" + stem);
        }

        if (criteria.ReplaceEnabled && criteria.ReplaceText.Length > 0)
        {
            var comparison = criteria.ReplaceMatchCase
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;
            stem = stem.Replace(criteria.ReplaceText, ExpandTokens(criteria.ReplaceWith, entry), comparison);
            trace.Add("Finished Group 3. Name=" + stem);
        }

        if (criteria.CaseEnabled && criteria.CaseMode != CaseMode.Same)
        {
            stem = ApplyCase(stem, criteria.CaseMode, criteria.CaseExceptions);
            trace.Add("Finished Group 4. Name=" + stem);
        }

        if (criteria.RemoveEnabled)
        {
            stem = ApplyRemove(stem, criteria);
            trace.Add("Finished Group 5. Name=" + stem);
        }

        if (criteria.MoveEnabled)
        {
            stem = ApplyMove(stem, criteria);
            trace.Add("Finished Group 6. Name=" + stem);
        }

        if (criteria.AddEnabled)
        {
            stem = ApplyAdd(stem, criteria, entry);
            trace.Add("Finished Group 7. Name=" + stem);
        }

        if (criteria.DateEnabled && criteria.DateMode != DatePlacement.None)
        {
            if (DateNameFormatter.TryFormat(entry, criteria, out var dateText, out var warning))
            {
                stem = DateNameFormatter.Place(stem, dateText, criteria.DateMode, criteria.DateSeparator);
            }
            else if (warning is not null)
            {
                warnings.Add(warning);
            }

            trace.Add("Finished Group 8. Name=" + stem);
        }

        if (criteria.FolderEnabled && criteria.FolderMode != FolderPlacement.None)
        {
            stem = ApplyFolder(stem, entry, criteria);
            trace.Add("Finished Group 9. Name=" + stem);
        }

        if (criteria.NumberEnabled && criteria.NumberMode != NumberPlacement.None && number is not null)
        {
            stem = ApplyNumber(stem, number.Value, criteria);
            trace.Add("Finished Group 10. Name=" + stem);
        }

        if (ignoreExtension && criteria.ExtensionEnabled && criteria.ExtensionMode != ExtensionMode.Keep)
        {
            FileNameRules.Split(stem, out stem, out extension);
        }

        if (criteria.ExtensionEnabled && criteria.ExtensionMode != ExtensionMode.Keep)
        {
            extension = ApplyExtension(stem, extension, criteria, entry);
            trace.Add("Finished Group 11. Name=" + stem + ", Extension=" + extension);
        }

        return null;
    }

    private static string ApplyCase(string stem, CaseMode mode, string exceptions)
    {
        stem = mode switch
        {
            CaseMode.Lower => stem.ToLowerInvariant(),
            CaseMode.Upper => stem.ToUpperInvariant(),
            CaseMode.Title => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(stem.ToLowerInvariant()),
            CaseMode.Sentence => Sentence(stem),
            _ => stem,
        };
        var words = exceptions.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return stem;
        }

        return Regex.Replace(stem, @"\S+", match =>
        {
            foreach (var word in words)
            {
                if (string.Equals(match.Value, word, StringComparison.OrdinalIgnoreCase))
                {
                    return word;
                }
            }

            return match.Value;
        });
    }

    private static string Sentence(string stem)
    {
        if (stem.Length == 0)
        {
            return stem;
        }

        var lower = stem.ToLowerInvariant();
        return char.ToUpperInvariant(lower[0]) + lower[1..];
    }

    private static string ApplyRemove(string stem, RenameCriteria criteria)
    {
        if (criteria.RemoveAllText)
        {
            return "";
        }

        if (criteria.RemoveFirst > 0)
        {
            stem = criteria.RemoveFirst >= stem.Length ? "" : stem[criteria.RemoveFirst..];
        }

        if (criteria.RemoveLast > 0 && stem.Length > 0)
        {
            stem = criteria.RemoveLast >= stem.Length ? "" : stem[..^criteria.RemoveLast];
        }

        stem = RemoveRange(stem, criteria.RemoveFrom, criteria.RemoveTo);
        if (criteria.RemoveChars.Length > 0)
        {
            var strip = criteria.RemoveChars.ToHashSet();
            stem = new string(stem.Where(ch => !strip.Contains(ch)).ToArray());
        }

        if (criteria.RemoveWords.Length > 0)
        {
            var words = criteria.RemoveWords.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            stem = Regex.Replace(stem, @"\S+", match =>
                words.Any(word => string.Equals(word, match.Value, StringComparison.OrdinalIgnoreCase)) ? "" : match.Value);
            stem = Regex.Replace(stem, @" {2,}", " ").Trim();
        }

        if (criteria.CropMode != CropMode.None && criteria.CropMarker.Length > 0)
        {
            var index = stem.IndexOf(criteria.CropMarker, StringComparison.Ordinal);
            if (index >= 0)
            {
                stem = criteria.CropMode switch
                {
                    CropMode.Before => stem[..index],
                    CropMode.After => stem[(index + criteria.CropMarker.Length)..],
                    _ => stem.Replace(criteria.CropMarker, "", StringComparison.Ordinal),
                };
            }
        }

        if (criteria.RemoveDigits)
        {
            stem = new string(stem.Where(ch => !char.IsDigit(ch)).ToArray());
        }

        if (criteria.RemoveHigh)
        {
            stem = new string(stem.Where(ch => ch <= 127).ToArray());
        }

        if (criteria.RemoveSymbols)
        {
            stem = new string(stem.Where(ch => !char.IsPunctuation(ch) && !char.IsSymbol(ch)).ToArray());
        }

        if (criteria.RemoveAccents)
        {
            stem = RemoveDiacritics(stem);
        }

        if (criteria.CollapseSpaces)
        {
            while (stem.Contains("  ", StringComparison.Ordinal))
            {
                stem = stem.Replace("  ", " ", StringComparison.Ordinal);
            }
        }

        if (criteria.TrimBlanks)
        {
            stem = stem.Trim();
        }

        stem = criteria.LeadDots switch
        {
            LeadDotMode.DotDot when stem.StartsWith("..", StringComparison.Ordinal) => stem[2..],
            LeadDotMode.Both => stem.Trim('.'),
            _ => stem,
        };
        return stem;
    }

    private static string RemoveRange(string stem, int from, int to)
    {
        if ((from <= 0 && to <= 0) || stem.Length == 0)
        {
            return stem;
        }

        var start = from <= 0 ? 1 : from;
        var end = to <= 0 ? stem.Length : to;
        if (start > end)
        {
            (start, end) = (end, start);
        }

        start = Math.Clamp(start, 1, stem.Length);
        end = Math.Clamp(end, 1, stem.Length);
        return stem[..(start - 1)] + stem[end..];
    }

    private static string RemoveDiacritics(string stem)
    {
        var decomposed = stem.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string ApplyMove(string stem, RenameCriteria criteria)
    {
        if (criteria.MoveSource == MoveCopySource.None
            || criteria.MoveTarget == MoveCopyTarget.None
            || criteria.MoveCount <= 0
            || stem.Length == 0)
        {
            return stem;
        }

        var count = Math.Min(criteria.MoveCount, stem.Length);
        var fromStart = criteria.MoveSource is MoveCopySource.CopyFirst or MoveCopySource.MoveFirst;
        var moving = criteria.MoveSource is MoveCopySource.MoveFirst or MoveCopySource.MoveLast;
        var chunk = fromStart ? stem[..count] : stem[^count..];
        var rest = !moving ? stem : fromStart ? stem[count..] : stem[..^count];
        var separator = criteria.MoveSeparator;
        if (criteria.MoveTarget == MoveCopyTarget.Start)
        {
            return chunk + separator + rest;
        }

        if (criteria.MoveTarget == MoveCopyTarget.End)
        {
            return rest + separator + chunk;
        }

        var at = criteria.MovePosition <= 1 ? 0 : Math.Min(criteria.MovePosition - 1, rest.Length);
        return at == 0
            ? chunk + separator + rest
            : rest[..at] + separator + chunk + rest[at..];
    }

    private static string ApplyAdd(string stem, RenameCriteria criteria, FileEntry entry)
    {
        if (criteria.Prefix.Length > 0)
        {
            stem = ExpandTokens(criteria.Prefix, entry) + stem;
        }

        if (criteria.InsertText.Length > 0 && criteria.InsertAt > 0)
        {
            var at = Math.Clamp(criteria.InsertAt - 1, 0, stem.Length);
            stem = stem[..at] + ExpandTokens(criteria.InsertText, entry) + stem[at..];
        }

        if (criteria.Suffix.Length > 0)
        {
            stem += ExpandTokens(criteria.Suffix, entry);
        }

        if (!criteria.WordSpace || stem.Length < 2)
        {
            return stem;
        }

        var builder = new StringBuilder(stem.Length + 8);
        builder.Append(stem[0]);
        for (var i = 1; i < stem.Length; i++)
        {
            if (char.IsUpper(stem[i]) && char.IsLower(stem[i - 1]))
            {
                builder.Append(' ');
            }

            builder.Append(stem[i]);
        }

        return builder.ToString();
    }

    private static string ApplyFolder(string stem, FileEntry entry, RenameCriteria criteria)
    {
        var levels = Math.Max(1, criteria.FolderLevels);
        var names = new List<string>();
        var current = entry.DirectoryPath;
        for (var i = 0; i < levels; i++)
        {
            var name = Path.GetFileName(current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(name))
            {
                break;
            }

            names.Add(name);
            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent))
            {
                break;
            }

            current = parent;
        }

        if (names.Count == 0)
        {
            return stem;
        }

        names.Reverse();
        var folder = string.Join(criteria.FolderSeparator, names);
        var separator = criteria.FolderSeparator;
        if (criteria.FolderMode is FolderPlacement.Prefix or FolderPlacement.Both)
        {
            stem = folder + separator + stem;
        }

        if (criteria.FolderMode is FolderPlacement.Suffix or FolderPlacement.Both)
        {
            stem = stem + separator + folder;
        }

        return stem;
    }

    private static string ApplyNumber(string stem, int number, RenameCriteria criteria)
    {
        var token = NumberFormatter.Format(number, criteria);
        var separator = criteria.NumberSeparator;
        if (criteria.NumberMode == NumberPlacement.Prefix)
        {
            return token + separator + stem;
        }

        if (criteria.NumberMode == NumberPlacement.Suffix)
        {
            return stem + separator + token;
        }

        var at = criteria.NumberAt <= 1 ? 0 : Math.Min(criteria.NumberAt - 1, stem.Length);
        return stem[..at] + token + stem[at..];
    }

    private static string ApplyExtension(string stem, string extension, RenameCriteria criteria, FileEntry entry)
    {
        switch (criteria.ExtensionMode)
        {
            case ExtensionMode.Lower:
                return extension.ToLowerInvariant();
            case ExtensionMode.Upper:
                return extension.ToUpperInvariant();
            case ExtensionMode.Same:
                if (stem.Any(char.IsLetter) && stem.Where(char.IsLetter).All(char.IsUpper))
                {
                    return extension.ToUpperInvariant();
                }

                if (stem.Any(char.IsLetter) && stem.Where(char.IsLetter).All(char.IsLower))
                {
                    return extension.ToLowerInvariant();
                }

                return extension;
            case ExtensionMode.Fixed:
                return ExpandTokens(criteria.ExtensionFixed, entry).Trim().TrimStart('.');
            case ExtensionMode.Extra:
                var extra = ExpandTokens(criteria.ExtensionFixed, entry).Trim().TrimStart('.');
                if (extra.Length == 0)
                {
                    return extension;
                }

                return extension.Length == 0 ? extra : extension + "." + extra;
            case ExtensionMode.Remove:
                return "";
            default:
                return extension;
        }
    }

    private static string DestinationDirectory(FileEntry entry, RenameCriteria criteria, string? scanRoot)
    {
        if (!criteria.LocationEnabled || string.IsNullOrWhiteSpace(criteria.NewLocation))
        {
            return entry.DirectoryPath;
        }

        if (string.IsNullOrWhiteSpace(scanRoot))
        {
            return criteria.NewLocation;
        }

        var root = Path.GetFullPath(scanRoot);
        var parent = Path.GetFullPath(entry.DirectoryPath);
        if (!parent.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return criteria.NewLocation;
        }

        var relative = Path.GetRelativePath(root, parent);
        return relative is "." or "" ? criteria.NewLocation : Path.Combine(criteria.NewLocation, relative);
    }

    private static void ResolveCollisions(List<RenamePreview> previews, RenameCriteria criteria)
    {
        var leaving = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var preview in previews)
        {
            if (preview.Selected && preview.Status != RenameStatus.Invalid && preview.WillChange)
            {
                leaving.Add(Path.GetFullPath(preview.Entry.FullPath));
            }
        }

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var preview in previews)
        {
            if (!preview.Selected || preview.Status == RenameStatus.Invalid || !preview.WillChange)
            {
                continue;
            }

            var directory = preview.DestinationDirectory;
            var fileName = preview.NewFileName;
            if (!Collides(preview, Path.Combine(directory, fileName), used, leaving, criteria))
            {
                used.Add(Path.GetFullPath(Path.Combine(directory, fileName)));
                continue;
            }

            if (!criteria.PreventDuplicates)
            {
                preview.Status = RenameStatus.Invalid;
                preview.Message = "Another file already uses this name.";
                used.Add(Path.GetFullPath(Path.Combine(directory, fileName)));
                continue;
            }

            FileNameRules.Split(fileName, out var stem, out var extension);
            var placed = false;
            for (var n = 2; n < 10000; n++)
            {
                var next = FileNameRules.Join(stem + " (" + n.ToString(CultureInfo.InvariantCulture) + ")", extension);
                var path = Path.Combine(directory, next);
                if (!Collides(preview, path, used, leaving, criteria))
                {
                    preview.NewFileName = next;
                    used.Add(Path.GetFullPath(path));
                    placed = true;
                    break;
                }
            }

            if (!placed)
            {
                preview.Status = RenameStatus.Invalid;
                preview.Message = "A unique name could not be found.";
            }
        }
    }

    private static bool Collides(
        RenamePreview preview,
        string path,
        HashSet<string> used,
        HashSet<string> leaving,
        RenameCriteria criteria)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (Exception)
        {
            return true;
        }

        if (used.Contains(full))
        {
            return true;
        }

        if (string.Equals(full, Path.GetFullPath(preview.Entry.FullPath), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (leaving.Contains(full))
        {
            return false;
        }

        var exists = preview.Entry.IsDirectory ? Directory.Exists(full) : File.Exists(full) || Directory.Exists(full);
        if (!exists)
        {
            return false;
        }

        return !(criteria.OverwriteTargets && !preview.Entry.IsDirectory && File.Exists(full));
    }

    public static string ExpandTokens(string text, FileEntry entry)
    {
        if (text.Length == 0 || !text.Contains('<'))
        {
            return text;
        }

        text = Swap(text, "title", entry.Id3Title);
        text = Swap(text, "artist", entry.Id3Artist);
        text = Swap(text, "album", entry.Id3Album);
        text = Swap(text, "track", entry.Id3Track);
        text = Swap(text, "year", entry.Id3Year);
        return text;
    }

    private static string Swap(string text, string token, string? value)
    {
        return Regex.Replace(
            text,
            "<" + token + ">",
            (value ?? "").Replace("$", "$$", StringComparison.Ordinal),
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string ConvertBackreferences(string replacement)
    {
        return Regex.Replace(replacement, @"\\([1-9])", "$$$1");
    }
}
