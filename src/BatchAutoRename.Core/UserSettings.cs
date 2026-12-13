namespace BatchAutoRename;

public sealed class UserSettings
{
    public RenameCriteria Criteria { get; set; } = RenameCriteria.CreateDefault();
    public DisplaySettings Display { get; set; } = DisplaySettings.CreateDefault();

    public static string ExeDirectory =>
        Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;

    public static string SettingsPath => Path.Combine(ExeDirectory, "BatchAutoRename.ini");

    public static string LogPath => Path.Combine(ExeDirectory, "BatchAutoRename.log");

    public static string UndoBackupDirectory => Path.Combine(ExeDirectory, "UndoBackup");

    public static UserSettings Load(string path)
    {
        var settings = new UserSettings();
        var sections = IniDocument.Read(path);
        settings.Criteria = RenameCriteria.CreateDefault();
        BruDocument.Apply(sections, settings.Criteria);
        var display = settings.Display;
        display.FavouritePath = IniDocument.Get(sections, "Preferences", "Favourite Path", "");
        display.RenamePairsPath = IniDocument.Get(sections, "Preferences", "Rename Pairs Path", "");
        display.AutoSaveFavouriteOnExit = Flag(sections, "Auto Save Favourite On Exit");
        display.StoreFavouritePath = Flag(sections, "Store Favourite Pathnames");
        display.ShowIcons = Flag(sections, "Display Icons", true);
        display.HighlightActiveCriteria = Flag(sections, "Highlight Active Criteria", true);
        display.ShowWarning = Flag(sections, "Display Warning Message", true);
        display.ShowConfirmation = Flag(sections, "Display Confirmation Message", true);
        display.ShowGridlines = Flag(sections, "Display Gridlines");
        display.ShowPictureViewer = Flag(sections, "Display Picture Viewer");
        display.GroupAffectedFiles = Flag(sections, "Group Affected Files");
        display.SortFilesAndFoldersTogether = Flag(sections, "Sort FF Together");
        display.FullRowSelect = Flag(sections, "Full Row Select");
        display.AutoSelectEntries = Flag(sections, "Auto Select Entries");
        display.LogicalSorting = Flag(sections, "Logical Sorting", true);
        display.AlwaysOnTop = Flag(sections, "Always On Top");
        display.ShowTree = Flag(sections, "Show Tree", true);
        display.LogActivity = Flag(sections, "Log Activity");
        display.ExtractExif = Flag(sections, "Extract Exif Data");
        display.ExtractId3 = Flag(sections, "Extract ID3 Data");
        display.ShowTipsOnStartup = Flag(sections, "Show Tips", true);
        display.TipIndex = Number(sections, "Tip Index");
        display.FileSizeDisplay = Enum.IsDefined(typeof(SizeDisplay), Number(sections, "Display Filesizes As", 4))
            ? (SizeDisplay)Number(sections, "Display Filesizes As", 4)
            : SizeDisplay.Mixed;
        display.ColourNewNameOk = Number(sections, "Colour New Name OK", 32772);
        display.ColourNewNameInvalid = Number(sections, "Colour New Name Invalid", 255);
        display.ColourActiveCriteria = Number(sections, "Colour Active Criteria", 17919);
        display.SortColumn = Number(sections, "Sort Column");
        display.SortDirection = Number(sections, "Sort Dir", 1);
        display.WindowLeft = Double(sections, "Window Left");
        display.WindowTop = Double(sections, "Window Top");
        display.WindowWidth = Double(sections, "Window Width", 1180);
        display.WindowHeight = Double(sections, "Window Height", 820);
        display.CriteriaHeight = Double(sections, "Criteria Height", 340);
        display.WindowMaximized = Flag(sections, "Window Maximized");
        display.LastFolder = IniDocument.Get(sections, "Preferences", "Last Folder", "");
        display.CriteriaRevision = Number(sections, "Criteria Revision");
        if (display.CriteriaRevision < 2)
        {
            settings.Criteria.IncludeFolders = true;
            display.CriteriaRevision = 2;
        }

        return settings;
    }

    public void Save(string path)
    {
        var sections = BruDocument.Capture(Criteria).ToList();
        var display = Display;
        sections.Insert(0, ("Preferences", new (string, string)[]
        {
            ("Favourite Path", display.FavouritePath),
            ("Rename Pairs Path", display.RenamePairsPath),
            ("Auto Save Favourite On Exit", Bit(display.AutoSaveFavouriteOnExit)),
            ("Store Favourite Pathnames", Bit(display.StoreFavouritePath)),
            ("Display Icons", Bit(display.ShowIcons)),
            ("Highlight Active Criteria", Bit(display.HighlightActiveCriteria)),
            ("Display Warning Message", Bit(display.ShowWarning)),
            ("Display Confirmation Message", Bit(display.ShowConfirmation)),
            ("Display Gridlines", Bit(display.ShowGridlines)),
            ("Display Picture Viewer", Bit(display.ShowPictureViewer)),
            ("Group Affected Files", Bit(display.GroupAffectedFiles)),
            ("Sort FF Together", Bit(display.SortFilesAndFoldersTogether)),
            ("Full Row Select", Bit(display.FullRowSelect)),
            ("Auto Select Entries", Bit(display.AutoSelectEntries)),
            ("Logical Sorting", Bit(display.LogicalSorting)),
            ("Always On Top", Bit(display.AlwaysOnTop)),
            ("Show Tree", Bit(display.ShowTree)),
            ("Log Activity", Bit(display.LogActivity)),
            ("Extract Exif Data", Bit(display.ExtractExif)),
            ("Extract ID3 Data", Bit(display.ExtractId3)),
            ("Show Tips", Bit(display.ShowTipsOnStartup)),
            ("Tip Index", display.TipIndex.ToString(CultureInfo.InvariantCulture)),
            ("Display Filesizes As", ((int)display.FileSizeDisplay).ToString(CultureInfo.InvariantCulture)),
            ("Colour New Name OK", display.ColourNewNameOk.ToString(CultureInfo.InvariantCulture)),
            ("Colour New Name Invalid", display.ColourNewNameInvalid.ToString(CultureInfo.InvariantCulture)),
            ("Colour Active Criteria", display.ColourActiveCriteria.ToString(CultureInfo.InvariantCulture)),
            ("Sort Column", display.SortColumn.ToString(CultureInfo.InvariantCulture)),
            ("Sort Dir", display.SortDirection.ToString(CultureInfo.InvariantCulture)),
            ("Window Left", display.WindowLeft.ToString(CultureInfo.InvariantCulture)),
            ("Window Top", display.WindowTop.ToString(CultureInfo.InvariantCulture)),
            ("Window Width", display.WindowWidth.ToString(CultureInfo.InvariantCulture)),
            ("Window Height", display.WindowHeight.ToString(CultureInfo.InvariantCulture)),
            ("Criteria Height", display.CriteriaHeight.ToString(CultureInfo.InvariantCulture)),
            ("Window Maximized", Bit(display.WindowMaximized)),
            ("Last Folder", display.LastFolder),
            ("Criteria Revision", display.CriteriaRevision.ToString(CultureInfo.InvariantCulture)),
        }));
        IniDocument.Write(path, sections);
    }

    public static void Reset(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static string Bit(bool value) => value ? "1" : "0";

    private static bool Flag(Dictionary<string, Dictionary<string, string>> sections, string key, bool fallback = false)
    {
        var text = IniDocument.Get(sections, "Preferences", key, "");
        if (text.Length == 0)
        {
            return fallback;
        }

        return text is "1" or "true" or "True";
    }

    private static int Number(Dictionary<string, Dictionary<string, string>> sections, string key, int fallback = 0)
    {
        var text = IniDocument.Get(sections, "Preferences", key, "");
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }

    private static double Double(Dictionary<string, Dictionary<string, string>> sections, string key, double fallback = double.NaN)
    {
        var text = IniDocument.Get(sections, "Preferences", key, "");
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }
}
