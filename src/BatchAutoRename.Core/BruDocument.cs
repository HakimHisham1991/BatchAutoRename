namespace BatchAutoRename;

public static class BruDocument
{
    public static void Apply(Dictionary<string, Dictionary<string, string>> sections, RenameCriteria criteria)
    {
        criteria.RegexMatch = IniDocument.Get(sections, "RegEx", "Match", criteria.RegexMatch);
        criteria.RegexReplace = IniDocument.Get(sections, "RegEx", "Replace", criteria.RegexReplace);
        criteria.RegexIncludeExtension = Bool(sections, "RegEx", "IncludeExt", criteria.RegexIncludeExtension);

        criteria.NameMode = EnumOf(sections, "Filename", "Mode", criteria.NameMode);
        criteria.NameFixed = IniDocument.Get(sections, "Filename", "Fixed", criteria.NameFixed);

        criteria.ReplaceText = IniDocument.Get(sections, "Replacements", "Replace", criteria.ReplaceText);
        criteria.ReplaceWith = IniDocument.Get(sections, "Replacements", "With", criteria.ReplaceWith);
        criteria.ReplaceMatchCase = Bool(sections, "Replacements", "MatchCase", criteria.ReplaceMatchCase);

        criteria.CaseMode = EnumOf(sections, "Case", "Change", criteria.CaseMode);
        criteria.CaseExceptions = IniDocument.Get(sections, "Case", "Exceptions", criteria.CaseExceptions);

        criteria.RemoveFirst = Int(sections, "Remove", "First", criteria.RemoveFirst);
        criteria.RemoveLast = Int(sections, "Remove", "Last", criteria.RemoveLast);
        criteria.RemoveFrom = Int(sections, "Remove", "From", criteria.RemoveFrom);
        criteria.RemoveTo = Int(sections, "Remove", "To", criteria.RemoveTo);
        criteria.RemoveChars = IniDocument.Get(sections, "Remove", "Chars", criteria.RemoveChars);
        criteria.RemoveWords = IniDocument.Get(sections, "Remove", "Words", criteria.RemoveWords);
        criteria.CropMode = EnumOf(sections, "Remove", "Crop", criteria.CropMode);
        criteria.CropMarker = IniDocument.Get(sections, "Remove", "Marker", criteria.CropMarker);
        criteria.RemoveDigits = Bool(sections, "Remove", "Digits", criteria.RemoveDigits);
        criteria.RemoveHigh = Bool(sections, "Remove", "High", criteria.RemoveHigh);
        criteria.TrimBlanks = Bool(sections, "Remove", "Trim", criteria.TrimBlanks);
        criteria.CollapseSpaces = Bool(sections, "Remove", "DoubleSpace", criteria.CollapseSpaces);
        criteria.RemoveAccents = Bool(sections, "Remove", "Accents", criteria.RemoveAccents);
        criteria.RemoveAllText = Bool(sections, "Remove", "AllChars", criteria.RemoveAllText);
        criteria.RemoveSymbols = Bool(sections, "Remove", "Symbols", criteria.RemoveSymbols);
        criteria.LeadDots = EnumOf(sections, "Remove", "LeadDots", criteria.LeadDots);

        criteria.MoveSource = EnumOf(sections, "MoveCopy", "Source", criteria.MoveSource);
        criteria.MoveCount = Int(sections, "MoveCopy", "Count", criteria.MoveCount);
        criteria.MoveTarget = EnumOf(sections, "MoveCopy", "Target", criteria.MoveTarget);
        criteria.MovePosition = Int(sections, "MoveCopy", "Position", criteria.MovePosition);
        criteria.MoveSeparator = IniDocument.Get(sections, "MoveCopy", "Separator", criteria.MoveSeparator);

        criteria.Prefix = IniDocument.Get(sections, "Add", "Prefix", criteria.Prefix);
        criteria.InsertText = IniDocument.Get(sections, "Add", "Insert", criteria.InsertText);
        criteria.InsertAt = Int(sections, "Add", "At", criteria.InsertAt);
        criteria.Suffix = IniDocument.Get(sections, "Add", "Suffix", criteria.Suffix);
        criteria.WordSpace = Bool(sections, "Add", "WordSpace", criteria.WordSpace);

        criteria.DateMode = EnumOf(sections, "Auto Date", "Mode", criteria.DateMode);
        criteria.DateKind = EnumOf(sections, "Auto Date", "Type", criteria.DateKind);
        criteria.DateFormat = EnumOf(sections, "Auto Date", "Format", criteria.DateFormat);
        criteria.DateSeparator = IniDocument.Get(sections, "Auto Date", "Separator", criteria.DateSeparator);
        criteria.DateSegment = IniDocument.Get(sections, "Auto Date", "Segments", criteria.DateSegment);
        criteria.DateCustom = IniDocument.Get(sections, "Auto Date", "Custom", criteria.DateCustom);
        criteria.DateCentury = Bool(sections, "Auto Date", "Century", criteria.DateCentury);
        criteria.DateOffsetHours = Int(sections, "Auto Date", "Offset", criteria.DateOffsetHours);

        criteria.FolderMode = EnumOf(sections, "Folder", "Mode", criteria.FolderMode);
        criteria.FolderSeparator = IniDocument.Get(sections, "Folder", "Separator", criteria.FolderSeparator);
        criteria.FolderLevels = Int(sections, "Folder", "Levels", criteria.FolderLevels);

        criteria.NumberMode = EnumOf(sections, "Auto-Number", "Mode", criteria.NumberMode);
        criteria.NumberAt = Int(sections, "Auto-Number", "Insert", criteria.NumberAt);
        criteria.NumberStart = Int(sections, "Auto-Number", "Start", criteria.NumberStart);
        criteria.NumberIncrement = Int(sections, "Auto-Number", "Increment", criteria.NumberIncrement);
        criteria.NumberPad = Int(sections, "Auto-Number", "Pad", criteria.NumberPad);
        criteria.NumberBreak = Int(sections, "Auto-Number", "Break", criteria.NumberBreak);
        criteria.NumberSeparator = IniDocument.Get(sections, "Auto-Number", "Separator", criteria.NumberSeparator);
        if (sections.TryGetValue("Auto-Number", out var numberKeys) && numberKeys.ContainsKey("Base"))
        {
            DecodeNumberType(Int(sections, "Auto-Number", "Base", 8), criteria);
        }

        criteria.NumberRestartEachFolder = Bool(sections, "Auto-Number", "Folder", criteria.NumberRestartEachFolder);
        criteria.NumberRoman = EnumOf(sections, "Auto-Number", "Roman", criteria.NumberRoman);

        criteria.ExtensionMode = EnumOf(sections, "Extension", "Mode", criteria.ExtensionMode);
        criteria.ExtensionFixed = IniDocument.Get(sections, "Extension", "Fixed", criteria.ExtensionFixed);

        criteria.Filter = IniDocument.Get(sections, "Selections", "Filter", criteria.Filter);
        criteria.FilterMatchCase = Bool(sections, "Selections", "MatchCase", criteria.FilterMatchCase);
        criteria.IncludeFolders = Bool(sections, "Selections", "Folders", criteria.IncludeFolders);
        criteria.IncludeFiles = Bool(sections, "Selections", "Files", criteria.IncludeFiles);
        criteria.IncludeHidden = Bool(sections, "Selections", "Hidden", criteria.IncludeHidden);
        criteria.IncludeSubfolders = Bool(sections, "Selections", "Subfolders", criteria.IncludeSubfolders);
        criteria.NameLengthMin = Int(sections, "Selections", "NameMin", criteria.NameLengthMin);
        criteria.NameLengthMax = Int(sections, "Selections", "NameMax", criteria.NameLengthMax);
        criteria.PathLengthMin = Int(sections, "Selections", "PathMin", criteria.PathLengthMin);
        criteria.PathLengthMax = Int(sections, "Selections", "PathMax", criteria.PathLengthMax);

        criteria.NewLocation = IniDocument.Get(sections, "Location", "Path", criteria.NewLocation);
        criteria.CopyNotMove = Bool(sections, "Location", "Copy", criteria.CopyNotMove);
        criteria.IgnoreFileExtensions = Bool(sections, "Options", "IgnoreFileExtensions", criteria.IgnoreFileExtensions);
        criteria.IgnoreFolderExtensions = Bool(sections, "Options", "IgnoreFolderExtensions", criteria.IgnoreFolderExtensions);
        criteria.PreventDuplicates = Bool(sections, "Options", "PreventDuplicates", criteria.PreventDuplicates);
        criteria.OverwriteTargets = Bool(sections, "Options", "Overwrite", criteria.OverwriteTargets);
        criteria.ReverseOrder = Bool(sections, "Options", "Reverse", criteria.ReverseOrder);
        criteria.RetainAutonumber = Bool(sections, "Options", "RetainAutonumber", criteria.RetainAutonumber);
        criteria.CharacterTranslations = IniDocument.Get(sections, "Translations", "Text", criteria.CharacterTranslations).Replace("\\n", "\n", StringComparison.Ordinal);
    }

    public static List<(string Section, IReadOnlyList<(string Key, string Value)> Keys)> Capture(RenameCriteria criteria)
    {
        return
        [
            ("RegEx", Pairs(("Match", criteria.RegexMatch), ("Replace", criteria.RegexReplace), ("IncludeExt", Bit(criteria.RegexIncludeExtension)))),
            ("Filename", Pairs(("Mode", IntText(criteria.NameMode)), ("Fixed", criteria.NameFixed))),
            ("Replacements", Pairs(("Replace", criteria.ReplaceText), ("With", criteria.ReplaceWith), ("MatchCase", Bit(criteria.ReplaceMatchCase)))),
            ("Case", Pairs(("Change", IntText(criteria.CaseMode)), ("Exceptions", criteria.CaseExceptions))),
            ("Remove", Pairs(
                ("First", IntText(criteria.RemoveFirst)), ("Last", IntText(criteria.RemoveLast)),
                ("From", IntText(criteria.RemoveFrom)), ("To", IntText(criteria.RemoveTo)),
                ("Chars", criteria.RemoveChars), ("Words", criteria.RemoveWords),
                ("Crop", IntText(criteria.CropMode)), ("Marker", criteria.CropMarker),
                ("Digits", Bit(criteria.RemoveDigits)), ("High", Bit(criteria.RemoveHigh)),
                ("Trim", Bit(criteria.TrimBlanks)), ("DoubleSpace", Bit(criteria.CollapseSpaces)),
                ("Accents", Bit(criteria.RemoveAccents)), ("AllChars", Bit(criteria.RemoveAllText)),
                ("Symbols", Bit(criteria.RemoveSymbols)), ("LeadDots", IntText(criteria.LeadDots)))),
            ("MoveCopy", Pairs(
                ("Source", IntText(criteria.MoveSource)), ("Count", IntText(criteria.MoveCount)),
                ("Target", IntText(criteria.MoveTarget)), ("Position", IntText(criteria.MovePosition)),
                ("Separator", criteria.MoveSeparator))),
            ("Add", Pairs(
                ("Prefix", criteria.Prefix), ("Insert", criteria.InsertText), ("At", IntText(criteria.InsertAt)),
                ("Suffix", criteria.Suffix), ("WordSpace", Bit(criteria.WordSpace)))),
            ("Auto Date", Pairs(
                ("Mode", IntText(criteria.DateMode)), ("Type", IntText(criteria.DateKind)),
                ("Format", IntText(criteria.DateFormat)), ("Separator", criteria.DateSeparator),
                ("Segments", criteria.DateSegment), ("Custom", criteria.DateCustom),
                ("Century", Bit(criteria.DateCentury)), ("Offset", IntText(criteria.DateOffsetHours)))),
            ("Folder", Pairs(("Mode", IntText(criteria.FolderMode)), ("Separator", criteria.FolderSeparator), ("Levels", IntText(criteria.FolderLevels)))),
            ("Auto-Number", Pairs(
                ("Mode", IntText(criteria.NumberMode)), ("Start", IntText(criteria.NumberStart)),
                ("Insert", IntText(criteria.NumberAt)), ("Increment", IntText(criteria.NumberIncrement)),
                ("Pad", IntText(criteria.NumberPad)), ("Break", IntText(criteria.NumberBreak)),
                ("Separator", criteria.NumberSeparator), ("Base", IntText(EncodeNumberType(criteria))),
                ("Folder", Bit(criteria.NumberRestartEachFolder)), ("Roman", IntText(criteria.NumberRoman)))),
            ("Extension", Pairs(("Mode", IntText(criteria.ExtensionMode)), ("Fixed", criteria.ExtensionFixed))),
            ("Selections", Pairs(
                ("Filter", criteria.Filter), ("MatchCase", Bit(criteria.FilterMatchCase)),
                ("Folders", Bit(criteria.IncludeFolders)), ("Files", Bit(criteria.IncludeFiles)),
                ("Hidden", Bit(criteria.IncludeHidden)), ("Subfolders", Bit(criteria.IncludeSubfolders)),
                ("NameMin", IntText(criteria.NameLengthMin)), ("NameMax", IntText(criteria.NameLengthMax)),
                ("PathMin", IntText(criteria.PathLengthMin)), ("PathMax", IntText(criteria.PathLengthMax)))),
            ("Location", Pairs(("Path", criteria.NewLocation), ("Copy", Bit(criteria.CopyNotMove)))),
            ("Options", Pairs(
                ("IgnoreFileExtensions", Bit(criteria.IgnoreFileExtensions)),
                ("IgnoreFolderExtensions", Bit(criteria.IgnoreFolderExtensions)),
                ("PreventDuplicates", Bit(criteria.PreventDuplicates)),
                ("Overwrite", Bit(criteria.OverwriteTargets)),
                ("Reverse", Bit(criteria.ReverseOrder)),
                ("RetainAutonumber", Bit(criteria.RetainAutonumber)))),
            ("Translations", Pairs(("Text", criteria.CharacterTranslations.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal)))),
        ];
    }

    public static int EncodeNumberType(RenameCriteria criteria)
    {
        if (criteria.NumberAlpha == AlphaSequence.Upper)
        {
            return 35;
        }

        if (criteria.NumberAlpha == AlphaSequence.Lower)
        {
            return 36;
        }

        return Math.Clamp(criteria.NumberBase - 2, 0, 34);
    }

    public static void DecodeNumberType(int index, RenameCriteria criteria)
    {
        if (index >= 36)
        {
            criteria.NumberAlpha = AlphaSequence.Lower;
            criteria.NumberBase = 10;
            return;
        }

        if (index == 35)
        {
            criteria.NumberAlpha = AlphaSequence.Upper;
            criteria.NumberBase = 10;
            return;
        }

        criteria.NumberAlpha = AlphaSequence.None;
        criteria.NumberBase = Math.Clamp(index, 0, 34) + 2;
    }

    private static IReadOnlyList<(string Key, string Value)> Pairs(params (string Key, string Value)[] pairs) => pairs;

    private static string Bit(bool value) => value ? "1" : "0";

    private static string IntText<TEnum>(TEnum value) where TEnum : struct, Enum
        => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    private static string IntText(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static int Int(Dictionary<string, Dictionary<string, string>> sections, string section, string key, int fallback)
    {
        var text = IniDocument.Get(sections, section, key, "");
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }

    private static bool Bool(Dictionary<string, Dictionary<string, string>> sections, string section, string key, bool fallback)
    {
        var text = IniDocument.Get(sections, section, key, "");
        if (text.Length == 0)
        {
            return fallback;
        }

        return text is "1" or "true" or "True" or "yes";
    }

    private static TEnum EnumOf<TEnum>(Dictionary<string, Dictionary<string, string>> sections, string section, string key, TEnum fallback)
        where TEnum : struct, Enum
    {
        var number = Int(sections, section, key, Convert.ToInt32(fallback, CultureInfo.InvariantCulture));
        if (Enum.IsDefined(typeof(TEnum), number))
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), number);
        }

        return fallback;
    }
}
