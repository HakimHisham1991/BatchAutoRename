namespace BatchAutoRename;

public enum NameMode
{
    Keep = 0,
    Remove = 1,
    Fixed = 2,
    Reverse = 3,
}

public enum CaseMode
{
    Same = 0,
    Lower = 1,
    Upper = 2,
    Title = 3,
    Sentence = 4,
}

public enum CropMode
{
    None = 0,
    Before = 1,
    After = 2,
    Special = 3,
}

public enum LeadDotMode
{
    None = 0,
    DotDot = 1,
    Both = 2,
}

public enum MoveCopySource
{
    None = 0,
    CopyFirst = 1,
    CopyLast = 2,
    MoveFirst = 3,
    MoveLast = 4,
}

public enum MoveCopyTarget
{
    None = 0,
    Start = 1,
    End = 2,
    Position = 3,
}

public enum DatePlacement
{
    None = 0,
    Prefix = 1,
    Suffix = 2,
}

public enum DateKind
{
    CreationCurrent = 0,
    CreationNew = 1,
    ModifiedCurrent = 2,
    ModifiedNew = 3,
    AccessedCurrent = 4,
    AccessedNew = 5,
    TakenOriginal = 6,
    TakenDigitized = 7,
    TakenModified = 8,
    TakenRecent = 9,
    Current = 10,
}

public enum DateFormatKind
{
    Dmy = 0,
    DmyHm = 1,
    DmyHms = 2,
    Mdy = 3,
    MdyHm = 4,
    MdyHms = 5,
    Ymd = 6,
    YmdHm = 7,
    YmdHms = 8,
    Custom = 9,
}

public enum FolderPlacement
{
    None = 0,
    Prefix = 1,
    Suffix = 2,
    Both = 3,
}

public enum NumberPlacement
{
    None = 0,
    Prefix = 1,
    Suffix = 2,
    Insert = 3,
}

public enum AlphaSequence
{
    None = 0,
    Upper = 1,
    Lower = 2,
}

public enum RomanStyle
{
    None = 0,
    Upper = 1,
    Lower = 2,
}

public enum ExtensionMode
{
    Keep = 0,
    Lower = 1,
    Upper = 2,
    Same = 3,
    Fixed = 4,
    Extra = 5,
    Remove = 6,
}

public sealed class RenameCriteria
{
    public bool RegexEnabled { get; set; } = true;
    public string RegexMatch { get; set; } = "";
    public string RegexReplace { get; set; } = "";
    public bool RegexIncludeExtension { get; set; }

    public bool NameEnabled { get; set; } = true;
    public NameMode NameMode { get; set; } = NameMode.Keep;
    public string NameFixed { get; set; } = "";

    public bool ReplaceEnabled { get; set; } = true;
    public string ReplaceText { get; set; } = "";
    public string ReplaceWith { get; set; } = "";
    public bool ReplaceMatchCase { get; set; }

    public bool CaseEnabled { get; set; } = true;
    public CaseMode CaseMode { get; set; } = CaseMode.Same;
    public string CaseExceptions { get; set; } = "";

    public bool RemoveEnabled { get; set; } = true;
    public int RemoveFirst { get; set; }
    public int RemoveLast { get; set; }
    public int RemoveFrom { get; set; }
    public int RemoveTo { get; set; }
    public string RemoveChars { get; set; } = "";
    public string RemoveWords { get; set; } = "";
    public CropMode CropMode { get; set; } = CropMode.None;
    public string CropMarker { get; set; } = "";
    public bool RemoveDigits { get; set; }
    public bool RemoveHigh { get; set; }
    public bool TrimBlanks { get; set; }
    public bool CollapseSpaces { get; set; }
    public bool RemoveAccents { get; set; }
    public bool RemoveAllText { get; set; }
    public bool RemoveSymbols { get; set; }
    public LeadDotMode LeadDots { get; set; } = LeadDotMode.None;

    public bool MoveEnabled { get; set; } = true;
    public MoveCopySource MoveSource { get; set; } = MoveCopySource.None;
    public int MoveCount { get; set; }
    public MoveCopyTarget MoveTarget { get; set; } = MoveCopyTarget.None;
    public int MovePosition { get; set; }
    public string MoveSeparator { get; set; } = "";

    public bool AddEnabled { get; set; } = true;
    public string Prefix { get; set; } = "";
    public string InsertText { get; set; } = "";
    public int InsertAt { get; set; }
    public string Suffix { get; set; } = "";
    public bool WordSpace { get; set; }

    public bool DateEnabled { get; set; } = true;
    public DatePlacement DateMode { get; set; } = DatePlacement.None;
    public DateKind DateKind { get; set; } = DateKind.CreationCurrent;
    public DateFormatKind DateFormat { get; set; } = DateFormatKind.Ymd;
    public string DateSeparator { get; set; } = " ";
    public string DateSegment { get; set; } = "-";
    public string DateCustom { get; set; } = "";
    public bool DateCentury { get; set; } = true;
    public int DateOffsetHours { get; set; }

    public bool FolderEnabled { get; set; } = true;
    public FolderPlacement FolderMode { get; set; } = FolderPlacement.None;
    public string FolderSeparator { get; set; } = " ";
    public int FolderLevels { get; set; } = 1;

    public bool NumberEnabled { get; set; } = true;
    public NumberPlacement NumberMode { get; set; } = NumberPlacement.None;
    public int NumberAt { get; set; }
    public int NumberStart { get; set; } = 1;
    public int NumberIncrement { get; set; } = 1;
    public int NumberPad { get; set; }
    public string NumberSeparator { get; set; } = "";
    public int NumberBreak { get; set; }
    public bool NumberRestartEachFolder { get; set; }
    public int NumberBase { get; set; } = 10;
    public AlphaSequence NumberAlpha { get; set; } = AlphaSequence.None;
    public RomanStyle NumberRoman { get; set; } = RomanStyle.None;

    public bool ExtensionEnabled { get; set; } = true;
    public ExtensionMode ExtensionMode { get; set; } = ExtensionMode.Keep;
    public string ExtensionFixed { get; set; } = "";

    public bool SelectionEnabled { get; set; } = true;
    public string Filter { get; set; } = "";
    public bool FilterMatchCase { get; set; }
    public bool IncludeFolders { get; set; } = true;
    public bool IncludeFiles { get; set; } = true;
    public bool IncludeHidden { get; set; }
    public bool IncludeSubfolders { get; set; }
    public int NameLengthMin { get; set; }
    public int NameLengthMax { get; set; }
    public int PathLengthMin { get; set; }
    public int PathLengthMax { get; set; }

    public bool LocationEnabled { get; set; } = true;
    public string NewLocation { get; set; } = "";
    public bool CopyNotMove { get; set; }

    public bool IgnoreFileExtensions { get; set; }
    public bool IgnoreFolderExtensions { get; set; } = true;
    public bool PreventDuplicates { get; set; }
    public bool OverwriteTargets { get; set; }
    public bool ReverseOrder { get; set; }
    public bool RetainAutonumber { get; set; }
    public string CharacterTranslations { get; set; } = "";

    public static RenameCriteria CreateDefault() => new();

    public RenameCriteria Clone()
    {
        return (RenameCriteria)MemberwiseClone();
    }
}
