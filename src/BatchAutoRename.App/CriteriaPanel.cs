using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class CriteriaPanel : UserControl
{
    private readonly RenameCriteria _stock = RenameCriteria.CreateDefault();
    private readonly List<(Border Border, Func<bool> Active)> _groups = [];
    private RenameCriteria _criteria;
    private bool _ready;
    private int _suppress;
    private Brush _accent = Brushes.DarkOrange;
    private bool _highlight = true;

    private CheckBox _regexOn = null!;
    private TextBox _regexMatch = null!;
    private TextBox _regexReplace = null!;
    private CheckBox _regexExt = null!;
    private CheckBox _nameOn = null!;
    private ComboBox _nameMode = null!;
    private TextBox _nameFixed = null!;
    private CheckBox _replaceOn = null!;
    private TextBox _replaceText = null!;
    private TextBox _replaceWith = null!;
    private CheckBox _replaceCase = null!;
    private CheckBox _caseOn = null!;
    private ComboBox _caseMode = null!;
    private TextBox _caseExceptions = null!;
    private CheckBox _removeOn = null!;
    private TextBox _removeFirst = null!;
    private TextBox _removeLast = null!;
    private TextBox _removeFrom = null!;
    private TextBox _removeTo = null!;
    private TextBox _removeChars = null!;
    private TextBox _removeWords = null!;
    private ComboBox _cropMode = null!;
    private TextBox _cropMarker = null!;
    private CheckBox _digits = null!;
    private CheckBox _high = null!;
    private CheckBox _trim = null!;
    private CheckBox _spaces = null!;
    private CheckBox _accents = null!;
    private CheckBox _all = null!;
    private CheckBox _symbols = null!;
    private ComboBox _leadDots = null!;
    private CheckBox _moveOn = null!;
    private ComboBox _moveSource = null!;
    private TextBox _moveCount = null!;
    private ComboBox _moveTarget = null!;
    private TextBox _movePosition = null!;
    private TextBox _moveSeparator = null!;
    private CheckBox _addOn = null!;
    private TextBox _prefix = null!;
    private TextBox _insert = null!;
    private TextBox _insertAt = null!;
    private TextBox _suffix = null!;
    private CheckBox _wordSpace = null!;
    private CheckBox _dateOn = null!;
    private ComboBox _dateMode = null!;
    private ComboBox _dateKind = null!;
    private ComboBox _dateFormat = null!;
    private TextBox _dateSep = null!;
    private TextBox _dateSeg = null!;
    private TextBox _dateCustom = null!;
    private CheckBox _century = null!;
    private TextBox _offset = null!;
    private CheckBox _folderOn = null!;
    private ComboBox _folderMode = null!;
    private TextBox _folderSep = null!;
    private TextBox _folderLevels = null!;
    private CheckBox _numberOn = null!;
    private ComboBox _numberMode = null!;
    private TextBox _numberAt = null!;
    private TextBox _numberStart = null!;
    private TextBox _numberIncr = null!;
    private TextBox _numberPad = null!;
    private TextBox _numberSep = null!;
    private TextBox _numberBreak = null!;
    private CheckBox _numberFolder = null!;
    private ComboBox _numberType = null!;
    private ComboBox _numberRoman = null!;
    private CheckBox _extOn = null!;
    private ComboBox _extMode = null!;
    private TextBox _extFixed = null!;
    private CheckBox _selectOn = null!;
    private TextBox _filter = null!;
    private CheckBox _filterCase = null!;
    private CheckBox _folders = null!;
    private CheckBox _files = null!;
    private CheckBox _hidden = null!;
    private CheckBox _subfolders = null!;
    private TextBox _nameMin = null!;
    private TextBox _nameMax = null!;
    private TextBox _pathMin = null!;
    private TextBox _pathMax = null!;
    private CheckBox _locationOn = null!;
    private TextBox _location = null!;
    private CheckBox _copy = null!;
    private CheckBox _ignoreFile = null!;
    private CheckBox _ignoreFolder = null!;
    private CheckBox _prevent = null!;
    private CheckBox _overwrite = null!;
    private CheckBox _reverse = null!;
    private CheckBox _retain = null!;

    public CriteriaPanel(RenameCriteria criteria)
    {
        _criteria = criteria;
        var wrap = new WrapPanel();
        Content = new ScrollViewer
        {
            Content = wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        Build(wrap);
        LoadControls();
        _ready = true;
        UpdateHighlights();
    }

    public event EventHandler? CriteriaChanged;

    public double GroupBandHeight()
    {
        if (Content is not ScrollViewer scroll || scroll.Content is not Panel panel || panel.Children.Count == 0)
        {
            return 0;
        }

        FrameworkElement? first = null;
        foreach (var child in panel.Children)
        {
            if (child is FrameworkElement element && element.ActualHeight > 0)
            {
                first = element;
                break;
            }
        }

        if (first is null)
        {
            return 0;
        }

        var top = first.TranslatePoint(new Point(0, 0), panel).Y;
        var band = 0.0;
        foreach (var child in panel.Children)
        {
            if (child is not FrameworkElement element || element.ActualHeight <= 0)
            {
                continue;
            }

            var y = element.TranslatePoint(new Point(0, 0), panel).Y;
            if (Math.Abs(y - top) > 1)
            {
                continue;
            }

            band = Math.Max(band, element.ActualHeight + element.Margin.Top + element.Margin.Bottom);
        }

        return band;
    }

    public void Bind(RenameCriteria criteria)
    {
        _criteria = criteria;
        LoadControls();
        UpdateHighlights();
        CriteriaChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Refresh()
    {
        LoadControls();
        UpdateHighlights();
    }

    public void ApplyDisplay(bool highlight, int activeColor)
    {
        _highlight = highlight;
        _accent = new SolidColorBrush(DialogChrome.FromColorRef(activeColor));
        if (_accent.CanFreeze)
        {
            _accent.Freeze();
        }

        UpdateHighlights();
    }

    private void Build(WrapPanel wrap)
    {
        wrap.Children.Add(Group(Title("1  RegEx", out _regexOn), ResetRegex, body =>
        {
            _regexMatch = Text();
            _regexReplace = Text();
            _regexExt = Check("Include extension");
            Labeled(body, "Match", _regexMatch);
            Labeled(body, "Replace", _regexReplace);
            body.Children.Add(_regexExt);
        }, RegexActive));

        wrap.Children.Add(Group(Title("2  Name", out _nameOn), ResetName, body =>
        {
            _nameMode = Combo("Keep", "Remove", "Fixed", "Reverse");
            _nameFixed = Text();
            Labeled(body, "Mode", _nameMode);
            Labeled(body, "Fixed", _nameFixed);
        }, () => On(_criteria.NameEnabled) && (_criteria.NameMode != _stock.NameMode || _criteria.NameFixed != _stock.NameFixed)));

        wrap.Children.Add(Group(Title("3  Replace", out _replaceOn), ResetReplace, body =>
        {
            _replaceText = Text();
            _replaceWith = Text();
            _replaceCase = Check("Match case");
            Labeled(body, "Replace", _replaceText);
            Labeled(body, "With", _replaceWith);
            body.Children.Add(_replaceCase);
        }, () => On(_criteria.ReplaceEnabled) && (_criteria.ReplaceText != _stock.ReplaceText || _criteria.ReplaceWith != _stock.ReplaceWith || _criteria.ReplaceMatchCase != _stock.ReplaceMatchCase)));

        wrap.Children.Add(Group(Title("4  Case", out _caseOn), ResetCase, body =>
        {
            _caseMode = Combo("Same", "lower", "UPPER", "Title", "Sentence");
            _caseExceptions = Text();
            Labeled(body, "Change", _caseMode);
            Labeled(body, "Except", _caseExceptions);
        }, () => On(_criteria.CaseEnabled) && (_criteria.CaseMode != _stock.CaseMode || _criteria.CaseExceptions != _stock.CaseExceptions)));

        wrap.Children.Add(Group(Title("5  Remove", out _removeOn), ResetRemove, body =>
        {
            _removeFirst = Num();
            _removeLast = Num();
            _removeFrom = Num();
            _removeTo = Num();
            _removeChars = Text(120);
            _removeWords = Text(120);
            _cropMode = Combo("None", "Before", "After", "Special");
            _cropMarker = Text(80);
            _digits = Check("Digits");
            _high = Check("High ASCII");
            _trim = Check("Trim");
            _spaces = Check("Double spaces");
            _accents = Check("Accents");
            _symbols = Check("Symbols");
            _all = Check("All characters");
            _leadDots = Combo("Lead dots: none", "Lead dots: ..", "Lead dots: both");
            Pair(body, "First", _removeFirst, "Last", _removeLast);
            Pair(body, "From", _removeFrom, "To", _removeTo);
            Labeled(body, "Chars", _removeChars);
            Labeled(body, "Words", _removeWords);
            Labeled(body, "Crop", _cropMode);
            Labeled(body, "Marker", _cropMarker);
            Checks(body, _digits, _high, _trim, _spaces, _accents, _symbols, _all);
            body.Children.Add(_leadDots);
        }, RemoveActive));

        wrap.Children.Add(Group(Title("6  Move / copy", out _moveOn), ResetMove, body =>
        {
            _moveSource = Combo("None", "Copy first n", "Copy last n", "Move first n", "Move last n");
            _moveCount = Num();
            _moveTarget = Combo("None", "To start", "To end", "To position");
            _movePosition = Num();
            _moveSeparator = Text(48);
            Labeled(body, "Source", _moveSource);
            Labeled(body, "Count", _moveCount);
            Labeled(body, "Target", _moveTarget);
            Labeled(body, "Position", _movePosition);
            Labeled(body, "Sep.", _moveSeparator);
        }, () => On(_criteria.MoveEnabled) && (_criteria.MoveSource != _stock.MoveSource || _criteria.MoveCount != _stock.MoveCount || _criteria.MoveTarget != _stock.MoveTarget || _criteria.MovePosition != _stock.MovePosition || _criteria.MoveSeparator != _stock.MoveSeparator)));

        wrap.Children.Add(Group(Title("7  Add", out _addOn), ResetAdd, body =>
        {
            _prefix = Text();
            _insert = Text(120);
            _insertAt = Num();
            _suffix = Text();
            _wordSpace = Check("Word space");
            Labeled(body, "Prefix", _prefix);
            Pair(body, "Insert", _insert, "At", _insertAt);
            Labeled(body, "Suffix", _suffix);
            body.Children.Add(_wordSpace);
        }, () => On(_criteria.AddEnabled) && (_criteria.Prefix != _stock.Prefix || _criteria.InsertText != _stock.InsertText || _criteria.InsertAt != _stock.InsertAt || _criteria.Suffix != _stock.Suffix || _criteria.WordSpace != _stock.WordSpace)));

        wrap.Children.Add(Group(Title("8  Auto date", out _dateOn), ResetDate, body =>
        {
            _dateMode = Combo("None", "Prefix", "Suffix");
            _dateKind = Combo("Creation (current)", "Creation (new)", "Modified (current)", "Modified (new)", "Accessed (current)", "Accessed (new)", "Taken (original)", "Taken (digitized)", "Taken (modified)", "Taken (recent)", "Current time");
            _dateFormat = Combo("DMY", "DMY HM", "DMY HMS", "MDY", "MDY HM", "MDY HMS", "YMD", "YMD HM", "YMD HMS", "Custom");
            _dateSep = Text(48);
            _dateSeg = Text(48);
            _dateCustom = Text();
            _century = Check("Century");
            _offset = Num();
            Labeled(body, "Place", _dateMode);
            Labeled(body, "Type", _dateKind);
            Labeled(body, "Format", _dateFormat);
            Pair(body, "Sep.", _dateSep, "Seg.", _dateSeg);
            Labeled(body, "Custom", _dateCustom);
            Labeled(body, "Offset h", _offset);
            body.Children.Add(_century);
        }, DateActive));

        wrap.Children.Add(Group(Title("9  Folder name", out _folderOn), ResetFolder, body =>
        {
            _folderMode = Combo("None", "Prefix", "Suffix", "Prefix and suffix");
            _folderSep = Text(48);
            _folderLevels = Num();
            Labeled(body, "Place", _folderMode);
            Labeled(body, "Sep.", _folderSep);
            Labeled(body, "Levels", _folderLevels);
        }, () => On(_criteria.FolderEnabled) && (_criteria.FolderMode != _stock.FolderMode || _criteria.FolderSeparator != _stock.FolderSeparator || _criteria.FolderLevels != _stock.FolderLevels)));

        var bases = new List<string>();
        for (var radix = 2; radix <= 36; radix++)
        {
            bases.Add("Base " + radix.ToString(CultureInfo.InvariantCulture));
        }

        bases.Add("A-Z");
        bases.Add("a-z");
        wrap.Children.Add(Group(Title("10  Numbering", out _numberOn), ResetNumber, body =>
        {
            _numberMode = Combo("None", "Prefix", "Suffix", "Insert");
            _numberAt = Num();
            _numberStart = Num();
            _numberIncr = Num();
            _numberPad = Num();
            _numberSep = Text(48);
            _numberBreak = Num();
            _numberType = Combo(bases.ToArray());
            _numberRoman = Combo("Roman: none", "Roman: I", "Roman: i");
            _numberFolder = Check("Restart each folder");
            Labeled(body, "Place", _numberMode);
            Pair(body, "Start", _numberStart, "Step", _numberIncr);
            Pair(body, "Pad", _numberPad, "At", _numberAt);
            Pair(body, "Sep.", _numberSep, "Break", _numberBreak);
            Labeled(body, "Type", _numberType);
            body.Children.Add(_numberRoman);
            body.Children.Add(_numberFolder);
        }, NumberActive));

        wrap.Children.Add(Group(Title("11  Extension", out _extOn), ResetExtension, body =>
        {
            _extMode = Combo("Keep", "lower", "UPPER", "Same as name", "Fixed", "Extra", "Remove");
            _extFixed = Text();
            Labeled(body, "Mode", _extMode);
            Labeled(body, "Fixed", _extFixed);
        }, () => On(_criteria.ExtensionEnabled) && (_criteria.ExtensionMode != _stock.ExtensionMode || _criteria.ExtensionFixed != _stock.ExtensionFixed)));

        wrap.Children.Add(Group(Title("12  Selections", out _selectOn), ResetSelection, body =>
        {
            _filter = Text();
            _filterCase = Check("Match case");
            _files = Check("Files");
            _folders = Check("Folders");
            _hidden = Check("Hidden");
            _subfolders = Check("Subfolders");
            _nameMin = Num();
            _nameMax = Num();
            _pathMin = Num();
            _pathMax = Num();
            Labeled(body, "Filter", _filter);
            body.Children.Add(_filterCase);
            Checks(body, _files, _folders, _hidden, _subfolders);
            Pair(body, "Name", _nameMin, "to", _nameMax);
            Pair(body, "Path", _pathMin, "to", _pathMax);
        }, SelectionActive));

        wrap.Children.Add(Group(Title("13  New location", out _locationOn), ResetLocation, body =>
        {
            _location = Text(150);
            var browse = new Button { Content = "...", Width = 28, Margin = new Thickness(4, 0, 0, 0) };
            browse.Click += (_, _) => BrowseLocation();
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(_location);
            row.Children.Add(browse);
            Labeled(body, "Path", row);
            _copy = Check("Copy, not move");
            body.Children.Add(_copy);
        }, () => On(_criteria.LocationEnabled) && (_criteria.NewLocation != _stock.NewLocation || _criteria.CopyNotMove != _stock.CopyNotMove)));

        wrap.Children.Add(Group(new TextBlock { Text = "Options", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 2, 0, 6) }, ResetOptions, body =>
        {
            _ignoreFile = Check("Ignore file extensions");
            _ignoreFolder = Check("Ignore folder extensions");
            _prevent = Check("Prevent duplicates");
            _overwrite = Check("Overwrite existing files");
            _reverse = Check("Reverse numbering order");
            _retain = Check("Retain the next number");
            body.Children.Add(_ignoreFile);
            body.Children.Add(_ignoreFolder);
            body.Children.Add(_prevent);
            body.Children.Add(_overwrite);
            body.Children.Add(_reverse);
            body.Children.Add(_retain);
        }, OptionsActive));
    }

    private void BrowseLocation()
    {
        var dialog = new OpenFolderDialog { Title = "New location" };
        if (Directory.Exists(_location.Text))
        {
            dialog.InitialDirectory = _location.Text;
        }

        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            _location.Text = dialog.FolderName;
        }
    }

    private void LoadControls()
    {
        _suppress++;
        try
        {
            _regexOn.IsChecked = _criteria.RegexEnabled;
            _regexMatch.Text = _criteria.RegexMatch;
            _regexReplace.Text = _criteria.RegexReplace;
            _regexExt.IsChecked = _criteria.RegexIncludeExtension;
            _nameOn.IsChecked = _criteria.NameEnabled;
            _nameMode.SelectedIndex = (int)_criteria.NameMode;
            _nameFixed.Text = _criteria.NameFixed;
            _replaceOn.IsChecked = _criteria.ReplaceEnabled;
            _replaceText.Text = _criteria.ReplaceText;
            _replaceWith.Text = _criteria.ReplaceWith;
            _replaceCase.IsChecked = _criteria.ReplaceMatchCase;
            _caseOn.IsChecked = _criteria.CaseEnabled;
            _caseMode.SelectedIndex = (int)_criteria.CaseMode;
            _caseExceptions.Text = _criteria.CaseExceptions;
            _removeOn.IsChecked = _criteria.RemoveEnabled;
            _removeFirst.Text = NumText(_criteria.RemoveFirst);
            _removeLast.Text = NumText(_criteria.RemoveLast);
            _removeFrom.Text = NumText(_criteria.RemoveFrom);
            _removeTo.Text = NumText(_criteria.RemoveTo);
            _removeChars.Text = _criteria.RemoveChars;
            _removeWords.Text = _criteria.RemoveWords;
            _cropMode.SelectedIndex = (int)_criteria.CropMode;
            _cropMarker.Text = _criteria.CropMarker;
            _digits.IsChecked = _criteria.RemoveDigits;
            _high.IsChecked = _criteria.RemoveHigh;
            _trim.IsChecked = _criteria.TrimBlanks;
            _spaces.IsChecked = _criteria.CollapseSpaces;
            _accents.IsChecked = _criteria.RemoveAccents;
            _all.IsChecked = _criteria.RemoveAllText;
            _symbols.IsChecked = _criteria.RemoveSymbols;
            _leadDots.SelectedIndex = (int)_criteria.LeadDots;
            _moveOn.IsChecked = _criteria.MoveEnabled;
            _moveSource.SelectedIndex = (int)_criteria.MoveSource;
            _moveCount.Text = NumText(_criteria.MoveCount);
            _moveTarget.SelectedIndex = (int)_criteria.MoveTarget;
            _movePosition.Text = NumText(_criteria.MovePosition);
            _moveSeparator.Text = _criteria.MoveSeparator;
            _addOn.IsChecked = _criteria.AddEnabled;
            _prefix.Text = _criteria.Prefix;
            _insert.Text = _criteria.InsertText;
            _insertAt.Text = NumText(_criteria.InsertAt);
            _suffix.Text = _criteria.Suffix;
            _wordSpace.IsChecked = _criteria.WordSpace;
            _dateOn.IsChecked = _criteria.DateEnabled;
            _dateMode.SelectedIndex = (int)_criteria.DateMode;
            _dateKind.SelectedIndex = (int)_criteria.DateKind;
            _dateFormat.SelectedIndex = (int)_criteria.DateFormat;
            _dateSep.Text = _criteria.DateSeparator;
            _dateSeg.Text = _criteria.DateSegment;
            _dateCustom.Text = _criteria.DateCustom;
            _century.IsChecked = _criteria.DateCentury;
            _offset.Text = NumText(_criteria.DateOffsetHours);
            _folderOn.IsChecked = _criteria.FolderEnabled;
            _folderMode.SelectedIndex = (int)_criteria.FolderMode;
            _folderSep.Text = _criteria.FolderSeparator;
            _folderLevels.Text = NumText(_criteria.FolderLevels);
            _numberOn.IsChecked = _criteria.NumberEnabled;
            _numberMode.SelectedIndex = (int)_criteria.NumberMode;
            _numberAt.Text = NumText(_criteria.NumberAt);
            _numberStart.Text = NumText(_criteria.NumberStart);
            _numberIncr.Text = NumText(_criteria.NumberIncrement);
            _numberPad.Text = NumText(_criteria.NumberPad);
            _numberSep.Text = _criteria.NumberSeparator;
            _numberBreak.Text = NumText(_criteria.NumberBreak);
            _numberFolder.IsChecked = _criteria.NumberRestartEachFolder;
            _numberType.SelectedIndex = BruDocument.EncodeNumberType(_criteria);
            _numberRoman.SelectedIndex = (int)_criteria.NumberRoman;
            _extOn.IsChecked = _criteria.ExtensionEnabled;
            _extMode.SelectedIndex = (int)_criteria.ExtensionMode;
            _extFixed.Text = _criteria.ExtensionFixed;
            _selectOn.IsChecked = _criteria.SelectionEnabled;
            _filter.Text = _criteria.Filter;
            _filterCase.IsChecked = _criteria.FilterMatchCase;
            _folders.IsChecked = _criteria.IncludeFolders;
            _files.IsChecked = _criteria.IncludeFiles;
            _hidden.IsChecked = _criteria.IncludeHidden;
            _subfolders.IsChecked = _criteria.IncludeSubfolders;
            _nameMin.Text = NumText(_criteria.NameLengthMin);
            _nameMax.Text = NumText(_criteria.NameLengthMax);
            _pathMin.Text = NumText(_criteria.PathLengthMin);
            _pathMax.Text = NumText(_criteria.PathLengthMax);
            _locationOn.IsChecked = _criteria.LocationEnabled;
            _location.Text = _criteria.NewLocation;
            _copy.IsChecked = _criteria.CopyNotMove;
            _ignoreFile.IsChecked = _criteria.IgnoreFileExtensions;
            _ignoreFolder.IsChecked = _criteria.IgnoreFolderExtensions;
            _prevent.IsChecked = _criteria.PreventDuplicates;
            _overwrite.IsChecked = _criteria.OverwriteTargets;
            _reverse.IsChecked = _criteria.ReverseOrder;
            _retain.IsChecked = _criteria.RetainAutonumber;
        }
        finally
        {
            _suppress--;
        }
    }

    private void Read()
    {
        _criteria.RegexEnabled = On(_regexOn);
        _criteria.RegexMatch = _regexMatch.Text;
        _criteria.RegexReplace = _regexReplace.Text;
        _criteria.RegexIncludeExtension = On(_regexExt);
        _criteria.NameEnabled = On(_nameOn);
        _criteria.NameMode = EnumAt<NameMode>(_nameMode);
        _criteria.NameFixed = _nameFixed.Text;
        _criteria.ReplaceEnabled = On(_replaceOn);
        _criteria.ReplaceText = _replaceText.Text;
        _criteria.ReplaceWith = _replaceWith.Text;
        _criteria.ReplaceMatchCase = On(_replaceCase);
        _criteria.CaseEnabled = On(_caseOn);
        _criteria.CaseMode = EnumAt<CaseMode>(_caseMode);
        _criteria.CaseExceptions = _caseExceptions.Text;
        _criteria.RemoveEnabled = On(_removeOn);
        _criteria.RemoveFirst = Int(_removeFirst);
        _criteria.RemoveLast = Int(_removeLast);
        _criteria.RemoveFrom = Int(_removeFrom);
        _criteria.RemoveTo = Int(_removeTo);
        _criteria.RemoveChars = _removeChars.Text;
        _criteria.RemoveWords = _removeWords.Text;
        _criteria.CropMode = EnumAt<CropMode>(_cropMode);
        _criteria.CropMarker = _cropMarker.Text;
        _criteria.RemoveDigits = On(_digits);
        _criteria.RemoveHigh = On(_high);
        _criteria.TrimBlanks = On(_trim);
        _criteria.CollapseSpaces = On(_spaces);
        _criteria.RemoveAccents = On(_accents);
        _criteria.RemoveAllText = On(_all);
        _criteria.RemoveSymbols = On(_symbols);
        _criteria.LeadDots = EnumAt<LeadDotMode>(_leadDots);
        _criteria.MoveEnabled = On(_moveOn);
        _criteria.MoveSource = EnumAt<MoveCopySource>(_moveSource);
        _criteria.MoveCount = Int(_moveCount);
        _criteria.MoveTarget = EnumAt<MoveCopyTarget>(_moveTarget);
        _criteria.MovePosition = Int(_movePosition);
        _criteria.MoveSeparator = _moveSeparator.Text;
        _criteria.AddEnabled = On(_addOn);
        _criteria.Prefix = _prefix.Text;
        _criteria.InsertText = _insert.Text;
        _criteria.InsertAt = Int(_insertAt);
        _criteria.Suffix = _suffix.Text;
        _criteria.WordSpace = On(_wordSpace);
        _criteria.DateEnabled = On(_dateOn);
        _criteria.DateMode = EnumAt<DatePlacement>(_dateMode);
        _criteria.DateKind = EnumAt<DateKind>(_dateKind);
        _criteria.DateFormat = EnumAt<DateFormatKind>(_dateFormat);
        _criteria.DateSeparator = _dateSep.Text;
        _criteria.DateSegment = _dateSeg.Text;
        _criteria.DateCustom = _dateCustom.Text;
        _criteria.DateCentury = On(_century);
        _criteria.DateOffsetHours = Int(_offset);
        _criteria.FolderEnabled = On(_folderOn);
        _criteria.FolderMode = EnumAt<FolderPlacement>(_folderMode);
        _criteria.FolderSeparator = _folderSep.Text;
        _criteria.FolderLevels = Math.Max(0, Int(_folderLevels));
        _criteria.NumberEnabled = On(_numberOn);
        _criteria.NumberMode = EnumAt<NumberPlacement>(_numberMode);
        _criteria.NumberAt = Int(_numberAt);
        _criteria.NumberStart = Int(_numberStart);
        _criteria.NumberIncrement = Int(_numberIncr);
        _criteria.NumberPad = Math.Max(0, Int(_numberPad));
        _criteria.NumberSeparator = _numberSep.Text;
        _criteria.NumberBreak = Math.Max(0, Int(_numberBreak));
        _criteria.NumberRestartEachFolder = On(_numberFolder);
        BruDocument.DecodeNumberType(_numberType.SelectedIndex, _criteria);
        _criteria.NumberRoman = EnumAt<RomanStyle>(_numberRoman);
        _criteria.ExtensionEnabled = On(_extOn);
        _criteria.ExtensionMode = EnumAt<ExtensionMode>(_extMode);
        _criteria.ExtensionFixed = _extFixed.Text;
        _criteria.SelectionEnabled = On(_selectOn);
        _criteria.Filter = _filter.Text;
        _criteria.FilterMatchCase = On(_filterCase);
        _criteria.IncludeFolders = On(_folders);
        _criteria.IncludeFiles = On(_files);
        _criteria.IncludeHidden = On(_hidden);
        _criteria.IncludeSubfolders = On(_subfolders);
        _criteria.NameLengthMin = Math.Max(0, Int(_nameMin));
        _criteria.NameLengthMax = Math.Max(0, Int(_nameMax));
        _criteria.PathLengthMin = Math.Max(0, Int(_pathMin));
        _criteria.PathLengthMax = Math.Max(0, Int(_pathMax));
        _criteria.LocationEnabled = On(_locationOn);
        _criteria.NewLocation = _location.Text.Trim();
        _criteria.CopyNotMove = On(_copy);
        _criteria.IgnoreFileExtensions = On(_ignoreFile);
        _criteria.IgnoreFolderExtensions = On(_ignoreFolder);
        _criteria.PreventDuplicates = On(_prevent);
        _criteria.OverwriteTargets = On(_overwrite);
        _criteria.ReverseOrder = On(_reverse);
        _criteria.RetainAutonumber = On(_retain);
    }

    private void Edited()
    {
        if (!_ready || _suppress > 0)
        {
            return;
        }

        Read();
        UpdateHighlights();
        CriteriaChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateHighlights()
    {
        var idle = new SolidColorBrush(Color.FromRgb(213, 218, 223));
        foreach (var (border, active) in _groups)
        {
            var on = _highlight && active();
            border.BorderBrush = on ? _accent : idle;
            border.BorderThickness = new Thickness(on ? 2 : 1);
        }
    }

    private Border Group(UIElement header, Action reset, Action<StackPanel> fill, Func<bool> active)
    {
        var resetButton = new Button { Content = "Reset", Padding = new Thickness(8, 1, 8, 1), MinWidth = 52, HorizontalAlignment = HorizontalAlignment.Right };
        var head = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 4) };
        DockPanel.SetDock(resetButton, Dock.Right);
        head.Children.Add(resetButton);
        head.Children.Add(header);
        var body = new StackPanel();
        fill(body);
        var stack = new StackPanel();
        stack.Children.Add(head);
        stack.Children.Add(body);
        var border = new Border
        {
            Child = stack,
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(213, 218, 223)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8),
            Margin = new Thickness(4),
            Width = 318,
        };
        resetButton.Click += (_, _) =>
        {
            reset();
            LoadControls();
            Edited();
        };
        _groups.Add((border, active));
        return border;
    }

    private CheckBox Title(string text, out CheckBox box)
    {
        box = new CheckBox { Content = text, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
        box.Checked += (_, _) => Edited();
        box.Unchecked += (_, _) => Edited();
        return box;
    }

    private TextBox Text(int width = 190)
    {
        var box = new TextBox { Width = width };
        box.TextChanged += (_, _) => Edited();
        return box;
    }

    private TextBox Num()
    {
        var box = new TextBox { Width = 64 };
        box.TextChanged += (_, _) => Edited();
        return box;
    }

    private ComboBox Combo(params string[] items)
    {
        var box = new ComboBox { ItemsSource = items, SelectedIndex = 0, MaxWidth = 210 };
        box.SelectionChanged += (_, _) => Edited();
        return box;
    }

    private CheckBox Check(string label)
    {
        var box = new CheckBox { Content = label, Margin = new Thickness(0, 2, 10, 2) };
        box.Checked += (_, _) => Edited();
        box.Unchecked += (_, _) => Edited();
        return box;
    }

    private static void Labeled(Panel panel, string label, UIElement element)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        row.Children.Add(new TextBlock { Text = label, Width = 70, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(element);
        panel.Children.Add(row);
    }

    private static void Pair(Panel panel, string leftLabel, TextBox left, string rightLabel, TextBox right)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
        row.Children.Add(new TextBlock { Text = leftLabel, Width = 52, VerticalAlignment = VerticalAlignment.Center });
        left.Width = Math.Max(left.Width, 64);
        row.Children.Add(left);
        row.Children.Add(new TextBlock { Text = rightLabel, Width = 42, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        right.Width = 64;
        row.Children.Add(right);
        panel.Children.Add(row);
    }

    private static void Checks(Panel panel, params CheckBox[] boxes)
    {
        var wrap = new WrapPanel();
        foreach (var box in boxes)
        {
            wrap.Children.Add(box);
        }

        panel.Children.Add(wrap);
    }

    private static bool On(CheckBox box) => box.IsChecked == true;
    private static bool On(bool value) => value;
    private static int Int(TextBox box) => int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
    private static string NumText(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static TEnum EnumAt<TEnum>(ComboBox box) where TEnum : struct, Enum
    {
        var index = box.SelectedIndex;
        return Enum.IsDefined(typeof(TEnum), index) ? (TEnum)Enum.ToObject(typeof(TEnum), index) : default;
    }

    private bool RegexActive() => On(_criteria.RegexEnabled) && (_criteria.RegexMatch != _stock.RegexMatch || _criteria.RegexReplace != _stock.RegexReplace || _criteria.RegexIncludeExtension != _stock.RegexIncludeExtension);

    private bool RemoveActive() => On(_criteria.RemoveEnabled) && (
        _criteria.RemoveFirst != _stock.RemoveFirst || _criteria.RemoveLast != _stock.RemoveLast || _criteria.RemoveFrom != _stock.RemoveFrom || _criteria.RemoveTo != _stock.RemoveTo
        || _criteria.RemoveChars != _stock.RemoveChars || _criteria.RemoveWords != _stock.RemoveWords || _criteria.CropMode != _stock.CropMode || _criteria.CropMarker != _stock.CropMarker
        || _criteria.RemoveDigits != _stock.RemoveDigits || _criteria.RemoveHigh != _stock.RemoveHigh || _criteria.TrimBlanks != _stock.TrimBlanks || _criteria.CollapseSpaces != _stock.CollapseSpaces
        || _criteria.RemoveAccents != _stock.RemoveAccents || _criteria.RemoveAllText != _stock.RemoveAllText || _criteria.RemoveSymbols != _stock.RemoveSymbols || _criteria.LeadDots != _stock.LeadDots);

    private bool DateActive() => On(_criteria.DateEnabled) && (
        _criteria.DateMode != _stock.DateMode || _criteria.DateKind != _stock.DateKind || _criteria.DateFormat != _stock.DateFormat || _criteria.DateSeparator != _stock.DateSeparator
        || _criteria.DateSegment != _stock.DateSegment || _criteria.DateCustom != _stock.DateCustom || _criteria.DateCentury != _stock.DateCentury || _criteria.DateOffsetHours != _stock.DateOffsetHours);

    private bool NumberActive() => On(_criteria.NumberEnabled) && (
        _criteria.NumberMode != _stock.NumberMode || _criteria.NumberAt != _stock.NumberAt || _criteria.NumberStart != _stock.NumberStart || _criteria.NumberIncrement != _stock.NumberIncrement
        || _criteria.NumberPad != _stock.NumberPad || _criteria.NumberSeparator != _stock.NumberSeparator || _criteria.NumberBreak != _stock.NumberBreak
        || _criteria.NumberRestartEachFolder != _stock.NumberRestartEachFolder || _criteria.NumberBase != _stock.NumberBase || _criteria.NumberAlpha != _stock.NumberAlpha || _criteria.NumberRoman != _stock.NumberRoman);

    private bool SelectionActive() => On(_criteria.SelectionEnabled) && (
        _criteria.Filter != _stock.Filter || _criteria.FilterMatchCase != _stock.FilterMatchCase || _criteria.IncludeFolders != _stock.IncludeFolders || _criteria.IncludeFiles != _stock.IncludeFiles
        || _criteria.IncludeHidden != _stock.IncludeHidden || _criteria.IncludeSubfolders != _stock.IncludeSubfolders || _criteria.NameLengthMin != _stock.NameLengthMin
        || _criteria.NameLengthMax != _stock.NameLengthMax || _criteria.PathLengthMin != _stock.PathLengthMin || _criteria.PathLengthMax != _stock.PathLengthMax);

    private bool OptionsActive() =>
        _criteria.IgnoreFileExtensions != _stock.IgnoreFileExtensions || _criteria.IgnoreFolderExtensions != _stock.IgnoreFolderExtensions
        || _criteria.PreventDuplicates != _stock.PreventDuplicates || _criteria.OverwriteTargets != _stock.OverwriteTargets
        || _criteria.ReverseOrder != _stock.ReverseOrder || _criteria.RetainAutonumber != _stock.RetainAutonumber;

    private void ResetRegex()
    {
        _criteria.RegexEnabled = _stock.RegexEnabled;
        _criteria.RegexMatch = _stock.RegexMatch;
        _criteria.RegexReplace = _stock.RegexReplace;
        _criteria.RegexIncludeExtension = _stock.RegexIncludeExtension;
    }

    private void ResetName()
    {
        _criteria.NameEnabled = _stock.NameEnabled;
        _criteria.NameMode = _stock.NameMode;
        _criteria.NameFixed = _stock.NameFixed;
    }

    private void ResetReplace()
    {
        _criteria.ReplaceEnabled = _stock.ReplaceEnabled;
        _criteria.ReplaceText = _stock.ReplaceText;
        _criteria.ReplaceWith = _stock.ReplaceWith;
        _criteria.ReplaceMatchCase = _stock.ReplaceMatchCase;
    }

    private void ResetCase()
    {
        _criteria.CaseEnabled = _stock.CaseEnabled;
        _criteria.CaseMode = _stock.CaseMode;
        _criteria.CaseExceptions = _stock.CaseExceptions;
    }

    private void ResetRemove()
    {
        _criteria.RemoveEnabled = _stock.RemoveEnabled;
        _criteria.RemoveFirst = _stock.RemoveFirst;
        _criteria.RemoveLast = _stock.RemoveLast;
        _criteria.RemoveFrom = _stock.RemoveFrom;
        _criteria.RemoveTo = _stock.RemoveTo;
        _criteria.RemoveChars = _stock.RemoveChars;
        _criteria.RemoveWords = _stock.RemoveWords;
        _criteria.CropMode = _stock.CropMode;
        _criteria.CropMarker = _stock.CropMarker;
        _criteria.RemoveDigits = _stock.RemoveDigits;
        _criteria.RemoveHigh = _stock.RemoveHigh;
        _criteria.TrimBlanks = _stock.TrimBlanks;
        _criteria.CollapseSpaces = _stock.CollapseSpaces;
        _criteria.RemoveAccents = _stock.RemoveAccents;
        _criteria.RemoveAllText = _stock.RemoveAllText;
        _criteria.RemoveSymbols = _stock.RemoveSymbols;
        _criteria.LeadDots = _stock.LeadDots;
    }

    private void ResetMove()
    {
        _criteria.MoveEnabled = _stock.MoveEnabled;
        _criteria.MoveSource = _stock.MoveSource;
        _criteria.MoveCount = _stock.MoveCount;
        _criteria.MoveTarget = _stock.MoveTarget;
        _criteria.MovePosition = _stock.MovePosition;
        _criteria.MoveSeparator = _stock.MoveSeparator;
    }

    private void ResetAdd()
    {
        _criteria.AddEnabled = _stock.AddEnabled;
        _criteria.Prefix = _stock.Prefix;
        _criteria.InsertText = _stock.InsertText;
        _criteria.InsertAt = _stock.InsertAt;
        _criteria.Suffix = _stock.Suffix;
        _criteria.WordSpace = _stock.WordSpace;
    }

    private void ResetDate()
    {
        _criteria.DateEnabled = _stock.DateEnabled;
        _criteria.DateMode = _stock.DateMode;
        _criteria.DateKind = _stock.DateKind;
        _criteria.DateFormat = _stock.DateFormat;
        _criteria.DateSeparator = _stock.DateSeparator;
        _criteria.DateSegment = _stock.DateSegment;
        _criteria.DateCustom = _stock.DateCustom;
        _criteria.DateCentury = _stock.DateCentury;
        _criteria.DateOffsetHours = _stock.DateOffsetHours;
    }

    private void ResetFolder()
    {
        _criteria.FolderEnabled = _stock.FolderEnabled;
        _criteria.FolderMode = _stock.FolderMode;
        _criteria.FolderSeparator = _stock.FolderSeparator;
        _criteria.FolderLevels = _stock.FolderLevels;
    }

    private void ResetNumber()
    {
        _criteria.NumberEnabled = _stock.NumberEnabled;
        _criteria.NumberMode = _stock.NumberMode;
        _criteria.NumberAt = _stock.NumberAt;
        _criteria.NumberStart = _stock.NumberStart;
        _criteria.NumberIncrement = _stock.NumberIncrement;
        _criteria.NumberPad = _stock.NumberPad;
        _criteria.NumberSeparator = _stock.NumberSeparator;
        _criteria.NumberBreak = _stock.NumberBreak;
        _criteria.NumberRestartEachFolder = _stock.NumberRestartEachFolder;
        _criteria.NumberBase = _stock.NumberBase;
        _criteria.NumberAlpha = _stock.NumberAlpha;
        _criteria.NumberRoman = _stock.NumberRoman;
    }

    private void ResetExtension()
    {
        _criteria.ExtensionEnabled = _stock.ExtensionEnabled;
        _criteria.ExtensionMode = _stock.ExtensionMode;
        _criteria.ExtensionFixed = _stock.ExtensionFixed;
    }

    private void ResetSelection()
    {
        _criteria.SelectionEnabled = _stock.SelectionEnabled;
        _criteria.Filter = _stock.Filter;
        _criteria.FilterMatchCase = _stock.FilterMatchCase;
        _criteria.IncludeFolders = _stock.IncludeFolders;
        _criteria.IncludeFiles = _stock.IncludeFiles;
        _criteria.IncludeHidden = _stock.IncludeHidden;
        _criteria.IncludeSubfolders = _stock.IncludeSubfolders;
        _criteria.NameLengthMin = _stock.NameLengthMin;
        _criteria.NameLengthMax = _stock.NameLengthMax;
        _criteria.PathLengthMin = _stock.PathLengthMin;
        _criteria.PathLengthMax = _stock.PathLengthMax;
    }

    private void ResetLocation()
    {
        _criteria.LocationEnabled = _stock.LocationEnabled;
        _criteria.NewLocation = _stock.NewLocation;
        _criteria.CopyNotMove = _stock.CopyNotMove;
    }

    private void ResetOptions()
    {
        _criteria.IgnoreFileExtensions = _stock.IgnoreFileExtensions;
        _criteria.IgnoreFolderExtensions = _stock.IgnoreFolderExtensions;
        _criteria.PreventDuplicates = _stock.PreventDuplicates;
        _criteria.OverwriteTargets = _stock.OverwriteTargets;
        _criteria.ReverseOrder = _stock.ReverseOrder;
        _criteria.RetainAutonumber = _stock.RetainAutonumber;
    }
}
