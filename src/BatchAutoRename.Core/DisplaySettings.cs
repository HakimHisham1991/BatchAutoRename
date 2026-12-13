namespace BatchAutoRename;

public sealed class DisplaySettings
{
    public string FavouritePath { get; set; } = "";
    public string RenamePairsPath { get; set; } = "";
    public bool AutoSaveFavouriteOnExit { get; set; }
    public bool StoreFavouritePath { get; set; }
    public bool ShowIcons { get; set; } = true;
    public bool HighlightActiveCriteria { get; set; } = true;
    public bool ShowWarning { get; set; } = true;
    public bool ShowConfirmation { get; set; } = true;
    public bool ShowGridlines { get; set; }
    public bool ShowPictureViewer { get; set; }
    public bool GroupAffectedFiles { get; set; }
    public bool SortFilesAndFoldersTogether { get; set; }
    public bool FullRowSelect { get; set; }
    public bool AutoSelectEntries { get; set; }
    public bool LogicalSorting { get; set; } = true;
    public bool AlwaysOnTop { get; set; }
    public bool ShowTree { get; set; } = true;
    public bool LogActivity { get; set; }
    public bool ExtractExif { get; set; }
    public bool ExtractId3 { get; set; }
    public bool ShowTipsOnStartup { get; set; } = true;
    public int TipIndex { get; set; }
    public SizeDisplay FileSizeDisplay { get; set; } = SizeDisplay.Mixed;
    public int ColourNewNameOk { get; set; } = 32772;
    public int ColourNewNameInvalid { get; set; } = 255;
    public int ColourActiveCriteria { get; set; } = 17919;
    public int SortColumn { get; set; }
    public int SortDirection { get; set; } = 1;
    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = 1180;
    public double WindowHeight { get; set; } = 820;
    public double CriteriaHeight { get; set; } = 340;
    public bool WindowMaximized { get; set; }
    public string LastFolder { get; set; } = "";
    public int CriteriaRevision { get; set; } = 2;

    public static DisplaySettings CreateDefault() => new();

    public DisplaySettings Clone() => (DisplaySettings)MemberwiseClone();
}
