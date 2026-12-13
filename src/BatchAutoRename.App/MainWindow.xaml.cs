using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BatchAutoRename;

public partial class MainWindow : Window
{
    private readonly UserSettings _settings;
    private readonly CriteriaPanel _panel;
    private readonly ObservableCollection<FileRow> _rows = [];
    private readonly ObservableCollection<FolderNode> _roots = [];
    private readonly DispatcherTimer _previewTimer;
    private readonly string? _startupFolder;
    private List<FileEntry> _catalog = [];
    private List<RenamePair> _pairs = [];
    private List<RenameApply.Step> _undo = [];
    private CancellationTokenSource? _scanCts;
    private int _scanGeneration;
    private int _previewGeneration;
    private int _nextNumber = 1;
    private string _folder = "";
    private string _scanKey = "";
    private string _filterKey = "";
    private string _jump = "";
    private bool _suspend;
    private bool _manualOrder;
    private bool _ready;
    private readonly DispatcherTimer _marqueeTimer;
    private Point _press;
    private Point _marqueeContentStart;
    private Point _marqueePointer;
    private bool _pressInRows;
    private bool _marqueeActive;
    private bool _marqueeAdd;
    private int _marqueeFirst = -1;
    private int _marqueeLast = -1;
    private HashSet<FileRow> _marqueeBase = [];
    private MarqueeAdorner? _marqueeAdorner;
    private ScrollViewer? _fileScroll;
    private FileRow? _dragRow;
    private PictureWindow? _picture;
    private bool _closing;
    private double _criteriaHeight = 340;

    public MainWindow(string? startupFolder)
    {
        _startupFolder = startupFolder;
        InitializeComponent();
        _settings = UserSettings.Load(UserSettings.SettingsPath);
        _panel = new CriteriaPanel(_settings.Criteria);
        CriteriaHost.Content = _panel;
        FileList.ItemsSource = _rows;
        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(130) };
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();
            RebuildPreview();
        };
        _marqueeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _marqueeTimer.Tick += (_, _) => ScrollMarquee();
        _panel.CriteriaChanged += (_, _) => OnCriteriaChanged();
        FileList.SelectionChanged += (_, _) =>
        {
            if (_suspend)
            {
                return;
            }

            SchedulePreview();
            UpdatePicture();
        };
        FileList.AddHandler(GridViewColumnHeader.ClickEvent, new RoutedEventHandler(SortByColumn));
        FolderTree.AddHandler(TreeViewItem.ExpandedEvent, new RoutedEventHandler(TreeExpanded));
        Loaded += OnLoaded;
    }

    public ObservableCollection<FileRow> Rows => _rows;

    protected override void OnClosing(CancelEventArgs e)
    {
        var display = _settings.Display;
        display.WindowMaximized = WindowState == WindowState.Maximized;
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        display.WindowLeft = bounds.Left;
        display.WindowTop = bounds.Top;
        display.WindowWidth = bounds.Width;
        display.WindowHeight = bounds.Height;
        display.CriteriaHeight = _criteriaHeight;
        display.LastFolder = "";
        _closing = true;
        if (display.AutoSaveFavouriteOnExit && !string.IsNullOrWhiteSpace(display.FavouritePath))
        {
            WriteFavourite(display.FavouritePath);
        }

        _settings.Criteria = RenameCriteria.CreateDefault();
        _settings.Save(UserSettings.SettingsPath);
        base.OnClosing(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled || Keyboard.FocusedElement is TextBox or ComboBox)
        {
            return;
        }

        var control = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (e.Key == Key.F5 && control)
        {
            RefreshTree(this, e);
        }
        else if (e.Key == Key.F5)
        {
            RefreshList(this, e);
        }
        else if (e.Key == Key.F11)
        {
            TreeMenu.IsChecked = !TreeMenu.IsChecked;
            ToggleTree(TreeMenu, e);
        }
        else if (e.Key == Key.F8)
        {
            ZoomList(this, e);
        }
        else if (control && e.Key == Key.R)
        {
            RenameFiles(this, e);
        }
        else if (control && e.Key == Key.Z)
        {
            UndoRename(this, e);
        }
        else if (control && e.Key == Key.B)
        {
            SaveUndoScript(this, e);
        }
        else if (control && e.Key == Key.T)
        {
            ResetCriteria(this, e);
        }
        else if (control && e.Key == Key.J)
        {
            JumpToName(this, e);
        }
        else if (control && e.Key == Key.I)
        {
            InvertSelection(this, e);
        }
        else if (control && e.Key == Key.D)
        {
            ClearSelection(this, e);
        }
        else if (control && e.Key == Key.W)
        {
            PictureMenu.IsChecked = _picture is not { IsVisible: true };
            TogglePicture(PictureMenu, e);
        }
        else if (control && e.Key == Key.L)
        {
            LogMenu.IsChecked = !LogMenu.IsChecked;
            ToggleLog(LogMenu, e);
        }
        else if (control && e.Key == Key.F3)
        {
            EditAttributes(this, e);
        }
        else if (control && e.Key == Key.F4)
        {
            EditTimestamps(this, e);
        }
        else if (control && e.Key == Key.F6)
        {
            EditTranslations(this, e);
        }
        else
        {
            return;
        }

        e.Handled = true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var display = _settings.Display;
        if (!double.IsNaN(display.WindowLeft) && !double.IsNaN(display.WindowTop))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = display.WindowLeft;
            Top = display.WindowTop;
        }

        Width = Math.Max(MinWidth, display.WindowWidth);
        Height = Math.Max(MinHeight, display.WindowHeight);
        if (display.CriteriaHeight > 0)
        {
            _criteriaHeight = display.CriteriaHeight;
            CriteriaRow.Height = new GridLength(_criteriaHeight);
        }
        if (display.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }

        Topmost = display.AlwaysOnTop;
        if (File.Exists(display.RenamePairsPath))
        {
            _pairs = RenamePairs.Parse(File.ReadAllText(display.RenamePairsPath)).ToList();
        }

        SyncMenus();
        ApplyChrome();
        BuildTree();
        _ready = true;
        if (!string.IsNullOrWhiteSpace(_startupFolder) && Directory.Exists(_startupFolder))
        {
            OpenFolder(_startupFolder);
        }
        else
        {
            FolderPath.Text = "";
            _folder = "";
            _catalog.Clear();
            _rows.Clear();
            StatusText.Text = "Open a folder to begin.";
        }
        if (display.ShowTipsOnStartup && HelpTopics.Tips.Count > 0)
        {
            var tips = new TipWindow(display.TipIndex, true) { Owner = this };
            tips.ShowDialog();
            display.TipIndex = (tips.Index + 1) % HelpTopics.Tips.Count;
            display.ShowTipsOnStartup = tips.ShowOnStartup;
            TipsMenu.IsChecked = display.ShowTipsOnStartup;
        }

        if (display.ShowPictureViewer)
        {
            PictureMenu.IsChecked = true;
            TogglePicture(PictureMenu, new RoutedEventArgs());
        }

        Dispatcher.BeginInvoke(ApplyListSplit, DispatcherPriority.Loaded);
    }

    private void OnCriteriaChanged()
    {
        if (!_ready)
        {
            return;
        }

        SyncMenus();
        if (ScanKey() != _scanKey)
        {
            StartScan();
            return;
        }

        if (FilterKey() != _filterKey)
        {
            ApplyFilter();
            return;
        }

        SchedulePreview();
    }

    private void OpenFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            StatusText.Text = "That folder is not available.";
            return;
        }

        path = Path.GetFullPath(path);
        FolderPath.Text = path;
        if (string.Equals(path, _folder, StringComparison.OrdinalIgnoreCase) && _scanKey == ScanKey() && _catalog.Count > 0)
        {
            return;
        }

        _folder = path;
        _settings.Display.LastFolder = path;
        StartScan();
    }

    private async void StartScan()
    {
        if (!Directory.Exists(_folder))
        {
            StatusText.Text = "That folder is not available.";
            return;
        }

        _scanCts?.Cancel();
        _scanCts = new CancellationTokenSource();
        var token = _scanCts.Token;
        var generation = ++_scanGeneration;
        var criteria = _settings.Criteria;
        var subfolders = criteria.SelectionEnabled && criteria.IncludeSubfolders;
        var hidden = criteria.SelectionEnabled && criteria.IncludeHidden;
        var exif = _settings.Display.ExtractExif;
        var id3 = _settings.Display.ExtractId3;
        var folder = _folder;
        _scanKey = ScanKey();
        StatusText.Text = "Reading " + folder + "...";
        RenameButton.IsEnabled = false;
        try
        {
            var entries = await Task.Run(() => FileCatalog.List(folder, subfolders, hidden, exif, id3, token), token).ConfigureAwait(true);
            if (generation != _scanGeneration)
            {
                return;
            }

            _catalog = entries.ToList();
            ApplyFilter();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusText.Text = ex.Message;
        }
    }

    private void ApplyFilter()
    {
        _filterKey = FilterKey();
        var selected = SelectedPaths();
        _suspend = true;
        _rows.Clear();
        foreach (var entry in _catalog)
        {
            if (SelectionFilter.Allows(entry, _settings.Criteria))
            {
                _rows.Add(new FileRow(entry, _folder, _settings.Display.FileSizeDisplay));
            }
        }

        FileList.SelectedItems.Clear();
        if (_settings.Display.AutoSelectEntries)
        {
            FileList.SelectAll();
        }
        else
        {
            foreach (var row in _rows)
            {
                if (selected.Contains(row.Entry.FullPath))
                {
                    FileList.SelectedItems.Add(row);
                }
            }
        }

        _suspend = false;
        SchedulePreview();
        Dispatcher.BeginInvoke(ApplyListSplit, DispatcherPriority.Loaded);
    }

    private void SchedulePreview()
    {
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private async void RebuildPreview()
    {
        var generation = ++_previewGeneration;
        if (!await ApplyPlan(generation).ConfigureAwait(true) || generation != _previewGeneration)
        {
            return;
        }

        if (!_manualOrder && (_settings.Display.SortColumn >= 0 || _settings.Display.GroupAffectedFiles))
        {
            var before = string.Join("\n", _rows.Select(row => row.Entry.FullPath));
            SortRows();
            var after = string.Join("\n", _rows.Select(row => row.Entry.FullPath));
            if (!string.Equals(before, after, StringComparison.Ordinal))
            {
                await ApplyPlan(generation).ConfigureAwait(true);
            }
        }

        UpdateStatus();
    }

    private async Task<bool> ApplyPlan(int generation)
    {
        var entries = _rows.Select(row => row.Entry).ToList();
        var selectedSet = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        var selected = _rows.Select(row => selectedSet.Contains(row)).ToList();
        var criteria = _settings.Criteria.Clone();
        var pairs = _pairs.ToList();
        var root = _folder;
        var changed = BrushOf(_settings.Display.ColourNewNameOk);
        var invalid = BrushOf(_settings.Display.ColourNewNameInvalid);
        var next = criteria.NumberStart;
        IReadOnlyList<RenamePreview> plan;
        try
        {
            plan = await Task.Run(() =>
            {
                var built = RenameEngine.Build(entries, selected, criteria, root, pairs, out var localNext);
                next = localNext;
                return built;
            }).ConfigureAwait(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            StatusText.Text = ex.Message;
            return false;
        }

        if (generation != _previewGeneration || plan.Count != _rows.Count)
        {
            return false;
        }

        for (var i = 0; i < plan.Count; i++)
        {
            if (!ReferenceEquals(_rows[i].Entry, plan[i].Entry))
            {
                return false;
            }

            _rows[i].ApplyPreview(plan[i], changed, invalid);
        }

        _nextNumber = next;
        return true;
    }

    private void UpdateStatus()
    {
        var selected = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        var invalid = _rows.Count(row => row.Status == RenameStatus.Invalid);
        var ready = _rows.Count(row => selected.Contains(row) && row.CanRename);
        StatusText.Text = selected.Count.ToString(CultureInfo.InvariantCulture)
            + " selected, "
            + _rows.Count.ToString(CultureInfo.InvariantCulture)
            + " shown, "
            + invalid.ToString(CultureInfo.InvariantCulture)
            + " invalid, "
            + ready.ToString(CultureInfo.InvariantCulture)
            + " ready";
        if (_pairs.Count > 0)
        {
            StatusText.Text += ", " + _pairs.Count.ToString(CultureInfo.InvariantCulture) + " pairs";
        }

        RenameButton.IsEnabled = ready > 0;
    }

    private void RenameFiles(object sender, RoutedEventArgs e)
    {
        _previewTimer.Stop();
        var selectedSet = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        var entries = _rows.Select(row => row.Entry).ToList();
        var selected = _rows.Select(row => selectedSet.Contains(row)).ToList();
        var plan = RenameEngine.Build(entries, selected, _settings.Criteria, _folder, _pairs, out var next);
        var changed = BrushOf(_settings.Display.ColourNewNameOk);
        var invalidBrush = BrushOf(_settings.Display.ColourNewNameInvalid);
        for (var i = 0; i < plan.Count && i < _rows.Count; i++)
        {
            _rows[i].ApplyPreview(plan[i], changed, invalidBrush);
        }

        var ready = plan.Where(item => item.Selected && item.Status != RenameStatus.Invalid && item.WillChange).ToList();
        var invalid = plan.Count(item => item.Selected && item.Status == RenameStatus.Invalid);
        if (ready.Count == 0)
        {
            MessageBox.Show(this, "Nothing selected will change.", "Rename", MessageBoxButton.OK, MessageBoxImage.Information);
            UpdateStatus();
            return;
        }

        var detail = "Rename " + ready.Count.ToString(CultureInfo.InvariantCulture) + " item" + (ready.Count == 1 ? "" : "s") + "?";
        if (invalid > 0)
        {
            detail += " " + invalid.ToString(CultureInfo.InvariantCulture) + " invalid name" + (invalid == 1 ? "" : "s") + " will be skipped.";
        }

        detail += " The last batch can be undone.";
        if (_settings.Display.ShowConfirmation || _settings.Display.ShowWarning)
        {
            var buttons = _settings.Display.ShowConfirmation ? MessageBoxButton.YesNo : MessageBoxButton.OKCancel;
            if (MessageBox.Show(this, detail, "Rename", buttons, MessageBoxImage.Warning) is not (MessageBoxResult.Yes or MessageBoxResult.OK))
            {
                return;
            }
        }

        var result = RenameApply.Execute(
            plan,
            _settings.Criteria.CopyNotMove,
            _settings.Criteria.OverwriteTargets,
            _settings.Display.LogActivity,
            UserSettings.LogPath,
            UserSettings.UndoBackupDirectory);
        if (result.Renamed > 0)
        {
            _undo = result.Steps;
            if (_settings.Criteria.RetainAutonumber)
            {
                _settings.Criteria.NumberStart = next;
                _panel.Refresh();
            }
        }

        var summary = "Renamed " + result.Renamed.ToString(CultureInfo.InvariantCulture)
            + ", skipped " + result.Skipped.ToString(CultureInfo.InvariantCulture)
            + ", failed " + result.Failed.ToString(CultureInfo.InvariantCulture) + ".";
        if (result.Errors.Count > 0)
        {
            summary += Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, result.Errors.Take(8));
            MessageBox.Show(this, summary, "Rename", MessageBoxButton.OK, result.Failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
        }

        StatusText.Text = summary.Replace(Environment.NewLine, " ");
        _settings.Save(UserSettings.SettingsPath);
        StartScan();
    }

    private void UndoRename(object sender, RoutedEventArgs e)
    {
        if (_undo.Count == 0)
        {
            MessageBox.Show(this, "There is no rename to undo in this session.", "Undo", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var count = _undo.Count;
        var prompt = "Undo the last rename of " + count.ToString(CultureInfo.InvariantCulture) + " item" + (count == 1 ? "" : "s") + "?";
        if (MessageBox.Show(this, prompt, "Undo", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        var result = RenameApply.Undo(_undo);
        _undo = [];
        var summary = "Restored " + result.Renamed.ToString(CultureInfo.InvariantCulture) + ", failed " + result.Failed.ToString(CultureInfo.InvariantCulture) + ".";
        if (result.Errors.Count > 0)
        {
            MessageBox.Show(this, summary + Environment.NewLine + string.Join(Environment.NewLine, result.Errors.Take(8)), "Undo");
        }

        StatusText.Text = summary;
        StartScan();
    }

    private void SaveUndoScript(object sender, RoutedEventArgs e)
    {
        if (_undo.Count == 0)
        {
            MessageBox.Show(this, "Rename something first. The script is written from the last batch.", "Undo script");
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "Command script (*.cmd)|*.cmd",
            FileName = "UndoRename.cmd",
            InitialDirectory = UserSettings.ExeDirectory,
        };
        if (dialog.ShowDialog(this) == true)
        {
            File.WriteAllText(dialog.FileName, RenameApply.BuildBatch(_undo));
            StatusText.Text = "Saved " + dialog.FileName;
        }
    }

    private void BrowseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Open a folder", InitialDirectory = Directory.Exists(_folder) ? _folder : "" };
        if (dialog.ShowDialog(this) == true)
        {
            OpenFolder(dialog.FolderName);
        }
    }

    private void RefreshList(object sender, RoutedEventArgs e) => StartScan();

    private void RefreshTree(object sender, RoutedEventArgs e)
    {
        BuildTree();
        StartScan();
    }

    private void FolderPathKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            OpenFolder(FolderPath.Text.Trim());
            e.Handled = true;
        }
    }

    private void FolderPathLostFocus(object sender, RoutedEventArgs e)
    {
        var path = FolderPath.Text.Trim();
        if (!string.Equals(path, _folder, StringComparison.OrdinalIgnoreCase) && Directory.Exists(path))
        {
            OpenFolder(path);
        }
    }

    private void FolderPathDragOver(object sender, DragEventArgs e)
    {
        e.Effects = FolderFromDrop(e.Data) is null ? DragDropEffects.None : DragDropEffects.Copy;
        e.Handled = true;
    }

    private void FolderPathDrop(object sender, DragEventArgs e)
    {
        var folder = FolderFromDrop(e.Data);
        if (folder is not null)
        {
            OpenFolder(folder);
        }

        e.Handled = true;
    }

    private static string? FolderFromDrop(IDataObject data)
    {
        if (!data.GetDataPresent(DataFormats.FileDrop))
        {
            return null;
        }

        if (data.GetData(DataFormats.FileDrop) is not string[] paths)
        {
            return null;
        }

        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                return path;
            }

            if (File.Exists(path))
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    return directory;
                }
            }
        }

        return null;
    }

    private void LoadFavourite(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Favourites (*.bru)|*.bru|All files|*.*",
            InitialDirectory = FavouriteDirectory(),
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var fresh = RenameCriteria.CreateDefault();
        BruDocument.Apply(IniDocument.Read(dialog.FileName), fresh);
        _settings.Criteria = fresh;
        _settings.Display.FavouritePath = dialog.FileName;
        _panel.Bind(fresh);
    }

    private void SaveFavourite(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_settings.Display.FavouritePath))
        {
            SaveFavouriteAs(sender, e);
            return;
        }

        WriteFavourite(_settings.Display.FavouritePath);
        StatusText.Text = "Saved " + _settings.Display.FavouritePath;
    }

    private void SaveFavouriteAs(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Favourites (*.bru)|*.bru",
            FileName = "Favourite.bru",
            InitialDirectory = FavouriteDirectory(),
        };
        if (dialog.ShowDialog(this) == true)
        {
            _settings.Display.FavouritePath = dialog.FileName;
            WriteFavourite(dialog.FileName);
            StatusText.Text = "Saved " + dialog.FileName;
        }
    }

    private void WriteFavourite(string path)
    {
        var location = _settings.Criteria.NewLocation;
        if (!_settings.Display.StoreFavouritePath)
        {
            _settings.Criteria.NewLocation = "";
        }

        IniDocument.Write(path, BruDocument.Capture(_settings.Criteria));
        _settings.Criteria.NewLocation = location;
    }

    private string FavouriteDirectory()
    {
        if (File.Exists(_settings.Display.FavouritePath))
        {
            return Path.GetDirectoryName(_settings.Display.FavouritePath)!;
        }

        var samples = Path.Combine(UserSettings.ExeDirectory, "Samples");
        return Directory.Exists(samples) ? samples : UserSettings.ExeDirectory;
    }

    private void LoadPairs(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Text files (*.txt;*.pairs)|*.txt;*.pairs|All files|*.*" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        _pairs = RenamePairs.Parse(File.ReadAllText(dialog.FileName)).ToList();
        _settings.Display.RenamePairsPath = dialog.FileName;
        SchedulePreview();
        StatusText.Text = _pairs.Count.ToString(CultureInfo.InvariantCulture) + " rename pairs loaded.";
    }

    private void ClearPairs(object sender, RoutedEventArgs e)
    {
        _pairs = [];
        _settings.Display.RenamePairsPath = "";
        SchedulePreview();
    }

    private void SelectAllRows(object sender, RoutedEventArgs e) => FileList.SelectAll();
    private void ClearSelection(object sender, RoutedEventArgs e) => FileList.SelectedItems.Clear();

    private void InvertSelection(object sender, RoutedEventArgs e)
    {
        var selected = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        _suspend = true;
        FileList.SelectedItems.Clear();
        foreach (var row in _rows)
        {
            if (!selected.Contains(row))
            {
                FileList.SelectedItems.Add(row);
            }
        }

        _suspend = false;
        SchedulePreview();
    }

    private void SelectClipboard(object sender, RoutedEventArgs e)
    {
        string text;
        try
        {
            text = Clipboard.GetText();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
        {
            return;
        }

        var names = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _suspend = true;
        FileList.SelectedItems.Clear();
        foreach (var row in _rows)
        {
            if (names.Contains(row.Name) || names.Contains(row.Entry.FullPath))
            {
                FileList.SelectedItems.Add(row);
            }
        }

        _suspend = false;
        SchedulePreview();
    }

    private void JumpToName(object sender, RoutedEventArgs e)
    {
        var dialog = new JumpWindow(_jump) { Owner = this };
        if (dialog.ShowDialog() != true || dialog.Query.Length == 0)
        {
            return;
        }

        _jump = dialog.Query;
        var start = Math.Max(0, FileList.SelectedIndex + 1);
        for (var offset = 0; offset < _rows.Count; offset++)
        {
            var index = (start + offset) % _rows.Count;
            if (_rows[index].Name.Contains(_jump, StringComparison.OrdinalIgnoreCase))
            {
                FileList.SelectedItems.Clear();
                FileList.SelectedItems.Add(_rows[index]);
                FileList.ScrollIntoView(_rows[index]);
                return;
            }
        }

        StatusText.Text = "No name contains \"" + _jump + "\".";
    }

    private void RandomSort(object sender, RoutedEventArgs e)
    {
        var selected = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        var list = _rows.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var swap = Random.Shared.Next(i + 1);
            (list[i], list[swap]) = (list[swap], list[i]);
        }

        _manualOrder = true;
        _settings.Display.SortColumn = -1;
        ReplaceRows(list, selected);
        SchedulePreview();
    }

    private void EditAttributes(object sender, RoutedEventArgs e)
    {
        var paths = FileList.SelectedItems.Cast<FileRow>().Select(row => row.Entry.FullPath).ToList();
        if (paths.Count == 0)
        {
            MessageBox.Show(this, "Select one or more items.", "Attributes");
            return;
        }

        var dialog = new AttributesWindow { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var errors = FileAttributeEdit.Apply(paths, dialog.ReadOnlyChoice, dialog.ArchiveChoice, dialog.SystemChoice, dialog.HiddenChoice);
        if (errors.Count > 0)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, errors.Take(8)), "Attributes");
        }

        StartScan();
    }

    private void EditTimestamps(object sender, RoutedEventArgs e)
    {
        var entries = FileList.SelectedItems.Cast<FileRow>().Select(row => row.Entry).ToList();
        if (entries.Count == 0)
        {
            MessageBox.Show(this, "Select one or more items.", "Timestamps");
            return;
        }

        var dialog = new TimestampsWindow { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var request = dialog.Build();
        if (request is null)
        {
            return;
        }

        var errors = FileTimestampEdit.Apply(entries, request);
        if (errors.Count > 0)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, errors.Take(8)), "Timestamps");
        }

        StatusText.Text = "Timestamps updated. New-date rules use them until the list is refreshed.";
        SchedulePreview();
    }

    private void EditTranslations(object sender, RoutedEventArgs e)
    {
        var dialog = new TranslationsWindow(_settings.Criteria.CharacterTranslations) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _settings.Criteria.CharacterTranslations = dialog.Translations.Replace("\r\n", "\n", StringComparison.Ordinal);
            SchedulePreview();
        }
    }

    private void ResetCriteria(object sender, RoutedEventArgs e)
    {
        _settings.Criteria = RenameCriteria.CreateDefault();
        _panel.Bind(_settings.Criteria);
    }

    private void ShowDebug(object sender, RoutedEventArgs e)
    {
        var text = string.Join(Environment.NewLine + Environment.NewLine, FileList.SelectedItems.Cast<FileRow>().Select(row => row.Preview?.DebugText ?? row.Name));
        if (text.Length == 0)
        {
            text = "Select a row to see how its new name was built.";
        }

        new DebugWindow(text) { Owner = this }.Show();
    }

    private void ShowHelp(object sender, RoutedEventArgs e) => new HelpWindow { Owner = this }.ShowDialog();

    private void ShowTips(object sender, RoutedEventArgs e)
    {
        var tips = new TipWindow(_settings.Display.TipIndex, _settings.Display.ShowTipsOnStartup) { Owner = this };
        tips.ShowDialog();
        _settings.Display.TipIndex = tips.Index;
        _settings.Display.ShowTipsOnStartup = tips.ShowOnStartup;
        TipsMenu.IsChecked = tips.ShowOnStartup;
    }

    private void ShowAbout(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

    private void ExitApp(object sender, RoutedEventArgs e) => Close();

    private void ToggleAutoSave(object sender, RoutedEventArgs e) => _settings.Display.AutoSaveFavouriteOnExit = AutoSaveMenu.IsChecked;
    private void ToggleStorePaths(object sender, RoutedEventArgs e) => _settings.Display.StoreFavouritePath = StorePathsMenu.IsChecked;
    private void ToggleIcons(object sender, RoutedEventArgs e) { _settings.Display.ShowIcons = IconsMenu.IsChecked; ApplyChrome(); }
    private void ToggleHighlight(object sender, RoutedEventArgs e) { _settings.Display.HighlightActiveCriteria = HighlightMenu.IsChecked; ApplyChrome(); }
    private void ToggleWarning(object sender, RoutedEventArgs e) => _settings.Display.ShowWarning = WarningMenu.IsChecked;
    private void ToggleConfirm(object sender, RoutedEventArgs e) => _settings.Display.ShowConfirmation = ConfirmMenu.IsChecked;
    private void ToggleGrid(object sender, RoutedEventArgs e) { _settings.Display.ShowGridlines = GridMenu.IsChecked; ApplyChrome(); }
    private void ToggleGroup(object sender, RoutedEventArgs e) { _settings.Display.GroupAffectedFiles = GroupMenu.IsChecked; _manualOrder = false; SchedulePreview(); }
    private void ToggleTogether(object sender, RoutedEventArgs e) { _settings.Display.SortFilesAndFoldersTogether = TogetherMenu.IsChecked; _manualOrder = false; SchedulePreview(); }
    private void ToggleFullRow(object sender, RoutedEventArgs e) => _settings.Display.FullRowSelect = FullRowMenu.IsChecked;
    private void ToggleAutoSelect(object sender, RoutedEventArgs e) => _settings.Display.AutoSelectEntries = AutoSelectMenu.IsChecked;
    private void ToggleLogical(object sender, RoutedEventArgs e) { _settings.Display.LogicalSorting = LogicalMenu.IsChecked; SchedulePreview(); }
    private void ToggleTop(object sender, RoutedEventArgs e) { _settings.Display.AlwaysOnTop = TopMenu.IsChecked; Topmost = TopMenu.IsChecked; }
    private void ToggleTree(object sender, RoutedEventArgs e) { _settings.Display.ShowTree = TreeMenu.IsChecked; ApplyChrome(); }
    private void ToggleLog(object sender, RoutedEventArgs e) => _settings.Display.LogActivity = LogMenu.IsChecked;
    private void ToggleTips(object sender, RoutedEventArgs e) => _settings.Display.ShowTipsOnStartup = TipsMenu.IsChecked;
    private void ToggleExif(object sender, RoutedEventArgs e) { _settings.Display.ExtractExif = ExifMenu.IsChecked; StartScan(); }
    private void ToggleId3(object sender, RoutedEventArgs e) { _settings.Display.ExtractId3 = Id3Menu.IsChecked; StartScan(); }

    private void TogglePicture(object sender, RoutedEventArgs e)
    {
        _settings.Display.ShowPictureViewer = PictureMenu.IsChecked;
        if (PictureMenu.IsChecked)
        {
            if (_picture is null)
            {
                _picture = new PictureWindow();
                _picture.Closing += (_, args) =>
                {
                    if (_closing)
                    {
                        return;
                    }

                    args.Cancel = true;
                    _picture.Hide();
                    PictureMenu.IsChecked = false;
                    _settings.Display.ShowPictureViewer = false;
                };
            }

            _picture.Owner = this;
            if (!_picture.IsVisible)
            {
                _picture.Show();
            }

            UpdatePicture();
        }
        else if (_picture is { IsVisible: true })
        {
            _picture.Hide();
        }
    }

    private void ToggleIgnoreFile(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.IgnoreFileExtensions = IgnoreFileMenu.IsChecked);
    private void ToggleIgnoreFolder(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.IgnoreFolderExtensions = IgnoreFolderMenu.IsChecked);
    private void TogglePrevent(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.PreventDuplicates = PreventMenu.IsChecked);
    private void ToggleOverwrite(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.OverwriteTargets = OverwriteMenu.IsChecked);
    private void ToggleReverse(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.ReverseOrder = ReverseMenu.IsChecked);
    private void ToggleRetain(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.RetainAutonumber = RetainMenu.IsChecked);
    private void ToggleCopy(object sender, RoutedEventArgs e) => SetOption(() => _settings.Criteria.CopyNotMove = CopyMenu.IsChecked);

    private void SetOption(Action apply)
    {
        apply();
        _panel.Refresh();
        SchedulePreview();
    }

    private void ChooseSize(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item)
        {
            return;
        }

        _settings.Display.FileSizeDisplay = (SizeDisplay)int.Parse(item.Tag?.ToString() ?? "4", CultureInfo.InvariantCulture);
        foreach (var row in _rows)
        {
            row.SetPlace(_folder, _settings.Display.FileSizeDisplay);
        }

        SyncMenus();
    }

    private void PickOkColour(object sender, RoutedEventArgs e) => PickColour("New name colour", value => _settings.Display.ColourNewNameOk = value, _settings.Display.ColourNewNameOk);
    private void PickInvalidColour(object sender, RoutedEventArgs e) => PickColour("Invalid name colour", value => _settings.Display.ColourNewNameInvalid = value, _settings.Display.ColourNewNameInvalid);

    private void PickActiveColour(object sender, RoutedEventArgs e)
    {
        PickColour("Active group colour", value => _settings.Display.ColourActiveCriteria = value, _settings.Display.ColourActiveCriteria);
        ApplyChrome();
    }

    private void PickColour(string title, Action<int> assign, int current)
    {
        var dialog = new ColourWindow(title, current) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            assign(dialog.ColorRef);
            SchedulePreview();
        }
    }

    private void ZoomList(object sender, RoutedEventArgs e)
    {
        var dialog = new ZoomWindow(FileList.FontSize) { Owner = this };
        dialog.ShowDialog();
        FileList.FontSize = dialog.FontSizeValue;
        Dispatcher.BeginInvoke(ApplyListSplit, DispatcherPriority.Loaded);
    }

    private void ListHostSized(object sender, SizeChangedEventArgs e) => ApplyListSplit();

    private void ListSplitDelta(object sender, DragDeltaEventArgs e)
    {
        var current = CriteriaRow.Height.IsAbsolute ? CriteriaRow.Height.Value : CriteriaRow.ActualHeight;
        _criteriaHeight = Math.Clamp(current + e.VerticalChange, CriteriaRow.MinHeight, CriteriaRow.MaxHeight);
        CriteriaRow.Height = new GridLength(_criteriaHeight);
    }

    private void ApplyListSplit()
    {
        if (ListHost.ActualHeight <= 0)
        {
            return;
        }

        var band = _panel.GroupBandHeight();
        if (band <= 0)
        {
            return;
        }

        var criteriaMin = band * 1.5;
        var listMin = ListFloor();
        var splitter = ListSplitter.ActualHeight > 0 ? ListSplitter.ActualHeight : 8;
        var room = ListHost.ActualHeight - splitter;
        if (room <= 0)
        {
            return;
        }

        if (criteriaMin + listMin > room)
        {
            criteriaMin = Math.Max(band, room - listMin);
            if (criteriaMin + listMin > room)
            {
                listMin = Math.Max(0, room - criteriaMin);
            }
        }

        CriteriaRow.MinHeight = criteriaMin;
        ListRow.MinHeight = listMin;
        var criteriaMax = Math.Max(criteriaMin, room - listMin);
        CriteriaRow.MaxHeight = criteriaMax;
        var height = Math.Clamp(_criteriaHeight, criteriaMin, criteriaMax);
        if (!CriteriaRow.Height.IsAbsolute || Math.Abs(CriteriaRow.Height.Value - height) > 0.5)
        {
            CriteriaRow.Height = new GridLength(height);
        }
    }

    private double ListFloor()
    {
        var header = FindDescendant<GridViewHeaderRowPresenter>(FileList)?.ActualHeight ?? 0;
        if (header < 8)
        {
            header = 28;
        }

        var item = 0.0;
        if (_rows.Count > 0)
        {
            item = (FileList.ItemContainerGenerator.ContainerFromIndex(0) as ListViewItem)?.ActualHeight ?? 0;
        }

        if (item < 8)
        {
            item = Math.Max(18, FileList.FontSize + 8);
        }

        return header + item * 5 + FileList.Margin.Top + FileList.Margin.Bottom + 2;
    }

    private void OpenLog(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(UserSettings.LogPath))
        {
            MessageBox.Show(this, "There is no log yet. Turn on Options, Log renames, and rename a file.", "Log");
            return;
        }

        Process.Start(new ProcessStartInfo(UserSettings.LogPath) { UseShellExecute = true });
    }

    private void BuildTree()
    {
        _roots.Clear();
        foreach (var drive in DriveInfo.GetDrives().Where(drive => drive.IsReady))
        {
            _roots.Add(new FolderNode(drive.Name.TrimEnd('\\'), drive.RootDirectory.FullName));
        }

        FolderTree.ItemsSource = _roots;
    }

    private void TreeExpanded(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is TreeViewItem item && item.DataContext is FolderNode node)
        {
            LoadNode(node);
        }
    }

    private void FolderSelected(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_ready && FolderTree.SelectedItem is FolderNode node && !node.IsPlaceholder && node.FullPath.Length > 0)
        {
            OpenFolder(node.FullPath);
        }
    }

    private static void LoadNode(FolderNode node)
    {
        if (node.Loaded || node.IsPlaceholder)
        {
            return;
        }

        node.Loaded = true;
        node.Children.Clear();
        List<string> directories;
        try
        {
            directories = Directory.EnumerateDirectories(node.FullPath)
                .Where(path => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                .OrderBy(path => Path.GetFileName(path), Comparer<string>.Create((left, right) => NaturalSort.Compare(left, right, true)))
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        foreach (var directory in directories)
        {
            node.Children.Add(new FolderNode(Path.GetFileName(directory), directory));
        }
    }

    private void SortByColumn(object sender, RoutedEventArgs e)
    {
        var source = e.OriginalSource as DependencyObject;
        while (source is not null && source is not GridViewColumnHeader)
        {
            source = VisualTreeHelper.GetParent(source);
        }

        if (source is not GridViewColumnHeader header)
        {
            return;
        }

        var title = header.Column?.Header as string ?? header.Content as string;
        var column = title switch
        {
            "Name" => 0,
            "New name" => 1,
            "Note" => 2,
            "Folder" => 3,
            "Type" => 4,
            "Size" => 5,
            "Created" => 6,
            "Modified" => 7,
            "Accessed" => 8,
            "Length" => 9,
            "Taken" => 10,
            "Attributes" => 11,
            "Track" => 12,
            _ => -2,
        };
        if (column < 0)
        {
            return;
        }

        var display = _settings.Display;
        if (display.SortColumn == column)
        {
            if (display.SortDirection > 0)
            {
                display.SortDirection = -1;
            }
            else
            {
                display.SortColumn = -1;
                display.SortDirection = 1;
                _manualOrder = true;
                return;
            }
        }
        else
        {
            display.SortColumn = column;
            display.SortDirection = 1;
        }

        _manualOrder = false;
        SchedulePreview();
    }

    private void SortRows()
    {
        var selected = new HashSet<FileRow>(FileList.SelectedItems.Cast<FileRow>());
        var ordered = _rows.ToList();
        ordered.Sort(CompareRows);
        ReplaceRows(ordered, selected);
    }

    private void ReplaceRows(List<FileRow> ordered, HashSet<FileRow> selected)
    {
        _suspend = true;
        _rows.Clear();
        foreach (var row in ordered)
        {
            _rows.Add(row);
        }

        FileList.SelectedItems.Clear();
        foreach (var row in _rows)
        {
            if (selected.Contains(row))
            {
                FileList.SelectedItems.Add(row);
            }
        }

        _suspend = false;
    }

    private int CompareRows(FileRow left, FileRow right)
    {
        var display = _settings.Display;
        if (display.GroupAffectedFiles)
        {
            var group = Rank(left).CompareTo(Rank(right));
            if (group != 0)
            {
                return group;
            }
        }

        if (!display.SortFilesAndFoldersTogether)
        {
            var kind = left.Entry.IsDirectory.CompareTo(right.Entry.IsDirectory);
            if (kind != 0)
            {
                return -kind;
            }
        }

        var column = ColumnCompare(left, right, display.SortColumn);
        return display.SortDirection < 0 ? -column : column;
    }

    private int ColumnCompare(FileRow left, FileRow right, int column)
    {
        var logical = _settings.Display.LogicalSorting;
        return column switch
        {
            0 => NaturalSort.Compare(left.Name, right.Name, logical),
            1 => NaturalSort.Compare(left.NewName, right.NewName, logical),
            2 => NaturalSort.Compare(left.Note, right.Note, logical),
            3 => NaturalSort.Compare(left.SubDir, right.SubDir, logical),
            4 => NaturalSort.Compare(left.Type, right.Type, logical),
            5 => left.Entry.Size.CompareTo(right.Entry.Size),
            6 => left.Entry.Created.CompareTo(right.Entry.Created),
            7 => left.Entry.Modified.CompareTo(right.Entry.Modified),
            8 => left.Entry.Accessed.CompareTo(right.Entry.Accessed),
            9 => left.NewName.Length.CompareTo(right.NewName.Length),
            10 => (left.Entry.TakenOriginal ?? DateTime.MinValue).CompareTo(right.Entry.TakenOriginal ?? DateTime.MinValue),
            11 => NaturalSort.Compare(left.Attributes, right.Attributes, logical),
            12 => NaturalSort.Compare(left.Track, right.Track, logical),
            _ => 0,
        };
    }

    private static int Rank(FileRow row) => row.Status == RenameStatus.Unchanged ? 1 : 0;

    private void FileOpen(object sender, MouseButtonEventArgs e)
    {
        var row = RowFrom(e.OriginalSource as DependencyObject);
        if (row is null)
        {
            return;
        }

        if (row.Entry.IsDirectory)
        {
            OpenFolder(row.Entry.FullPath);
            e.Handled = true;
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(row.Entry.FullPath) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            MessageBox.Show(this, ex.Message, "Open", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        e.Handled = true;
    }

    private void FilePress(object sender, MouseButtonEventArgs e)
    {
        _press = e.GetPosition(null);
        _dragRow = RowFrom(e.OriginalSource as DependencyObject);
        _pressInRows = IsInFileRows(e.OriginalSource as DependencyObject);
        _marqueeActive = false;
        _marqueeFirst = -1;
        _marqueeLast = -1;
        _marqueeAdd = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        _marqueeBase = _marqueeAdd
            ? FileList.SelectedItems.Cast<FileRow>().ToHashSet()
            : [];
        var scroll = FileScroll();
        if (!_pressInRows || scroll is null)
        {
            return;
        }

        var point = e.GetPosition(scroll);
        _marqueePointer = point;
        _marqueeContentStart = new Point(point.X + scroll.HorizontalOffset, point.Y + scroll.VerticalOffset);
    }

    private void FileDrag(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || !_pressInRows)
        {
            return;
        }

        var point = e.GetPosition(null);
        if (!_marqueeActive && Math.Abs(point.X - _press.X) < 5 && Math.Abs(point.Y - _press.Y) < 5)
        {
            return;
        }

        if (!_marqueeActive && Keyboard.Modifiers.HasFlag(ModifierKeys.Alt) && _dragRow is not null)
        {
            _pressInRows = false;
            DragDrop.DoDragDrop(FileList, _dragRow, DragDropEffects.Move);
            _dragRow = null;
            return;
        }

        var scroll = FileScroll();
        if (scroll is null)
        {
            return;
        }

        if (!_marqueeActive)
        {
            _marqueeActive = true;
            var layer = AdornerLayer.GetAdornerLayer(FileList);
            if (layer is not null)
            {
                _marqueeAdorner = new MarqueeAdorner(FileList);
                layer.Add(_marqueeAdorner);
            }

            FileList.CaptureMouse();
            _marqueeTimer.Start();
        }

        _marqueePointer = e.GetPosition(scroll);
        UpdateMarquee(scroll);
        e.Handled = true;
    }

    private void FileRelease(object sender, RoutedEventArgs e)
    {
        if (!_marqueeActive)
        {
            return;
        }

        _marqueeActive = false;
        _pressInRows = false;
        _marqueeTimer.Stop();
        if (FileList.IsMouseCaptured)
        {
            FileList.ReleaseMouseCapture();
        }

        if (_marqueeAdorner is not null)
        {
            AdornerLayer.GetAdornerLayer(FileList)?.Remove(_marqueeAdorner);
            _marqueeAdorner = null;
        }

        SchedulePreview();
        UpdatePicture();
    }

    private void ScrollMarquee()
    {
        var scroll = FileScroll();
        if (scroll is null || !_marqueeActive)
        {
            return;
        }

        var delta = 0d;
        if (_marqueePointer.Y < 24)
        {
            delta = -Math.Max(12, 24 - _marqueePointer.Y);
        }
        else if (_marqueePointer.Y > scroll.ViewportHeight - 24)
        {
            delta = Math.Max(12, _marqueePointer.Y - (scroll.ViewportHeight - 24));
        }

        if (Math.Abs(delta) < 1)
        {
            return;
        }

        scroll.ScrollToVerticalOffset(Math.Clamp(scroll.VerticalOffset + delta, 0, scroll.ScrollableHeight));
        UpdateMarquee(scroll);
    }

    private void UpdateMarquee(ScrollViewer scroll)
    {
        var current = new Point(
            _marqueePointer.X + scroll.HorizontalOffset,
            _marqueePointer.Y + scroll.VerticalOffset);
        var x0 = Math.Min(_marqueeContentStart.X, current.X);
        var y0 = Math.Min(_marqueeContentStart.Y, current.Y);
        var x1 = Math.Max(_marqueeContentStart.X, current.X);
        var y1 = Math.Max(_marqueeContentStart.Y, current.Y);
        var origin = scroll.TranslatePoint(new Point(0, 0), FileList);
        var visual = new Rect(
            origin.X + x0 - scroll.HorizontalOffset,
            origin.Y + y0 - scroll.VerticalOffset,
            Math.Max(1, x1 - x0),
            Math.Max(1, y1 - y0));
        visual.Intersect(new Rect(0, 0, FileList.ActualWidth, FileList.ActualHeight));
        _marqueeAdorner?.SetRect(visual);
        ApplyMarqueeSelection(scroll, x0, x1, y0, y1);
    }

    private void ApplyMarqueeSelection(ScrollViewer scroll, double x0, double x1, double y0, double y1)
    {
        if (_rows.Count == 0 || !TryGetRowMetrics(scroll, out var rowOrigin, out var rowHeight))
        {
            return;
        }

        var rowRight = Math.Max(scroll.ExtentWidth, scroll.ViewportWidth);
        if (x1 < 0 || x0 > rowRight)
        {
            return;
        }

        var first = (int)Math.Floor((y0 - rowOrigin) / rowHeight);
        var last = (int)Math.Ceiling((y1 - rowOrigin) / rowHeight) - 1;
        if (first > last)
        {
            (first, last) = (last, first);
        }

        first = Math.Clamp(first, 0, _rows.Count - 1);
        last = Math.Clamp(last, 0, _rows.Count - 1);
        if (first == _marqueeFirst && last == _marqueeLast)
        {
            return;
        }

        _marqueeFirst = first;
        _marqueeLast = last;
        var chosen = _marqueeAdd ? new HashSet<FileRow>(_marqueeBase) : [];
        for (var i = first; i <= last; i++)
        {
            chosen.Add(_rows[i]);
        }

        _suspend = true;
        FileList.SelectedItems.Clear();
        foreach (var row in chosen)
        {
            FileList.SelectedItems.Add(row);
        }

        _suspend = false;
    }

    private bool TryGetRowMetrics(ScrollViewer scroll, out double origin, out double height)
    {
        origin = 0;
        height = 0;
        var panel = FindDescendant<VirtualizingStackPanel>(scroll);
        if (panel is null)
        {
            return false;
        }

        foreach (var child in panel.Children)
        {
            if (child is not ListViewItem item || item.DataContext is not FileRow row || item.ActualHeight <= 0)
            {
                continue;
            }

            var index = _rows.IndexOf(row);
            if (index < 0)
            {
                continue;
            }

            var top = item.TranslatePoint(new Point(0, 0), scroll).Y + scroll.VerticalOffset;
            height = item.ActualHeight;
            origin = top - index * height;
            return true;
        }

        return false;
    }

    private ScrollViewer? FileScroll()
    {
        return _fileScroll ??= FindDescendant<ScrollViewer>(FileList);
    }

    private bool IsInFileRows(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is GridViewColumnHeader or GridViewHeaderRowPresenter or ScrollBar or Thumb)
            {
                return false;
            }

            if (ReferenceEquals(source, FileList))
            {
                return true;
            }

            source = VisualTreeHelper.GetParent(source);
        }

        return false;
    }

    private static T? FindDescendant<T>(DependencyObject parent) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                return match;
            }

            var nested = FindDescendant<T>(child);
            if (nested is not null)
            {
                return nested;
            }
        }

        return null;
    }

    private void FileDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(FileRow)) ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void FileDropped(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(FileRow)) is not FileRow source)
        {
            return;
        }

        var target = RowFrom(e.OriginalSource as DependencyObject);
        var oldIndex = _rows.IndexOf(source);
        var newIndex = target is null ? _rows.Count - 1 : _rows.IndexOf(target);
        if (oldIndex < 0 || newIndex < 0 || oldIndex == newIndex)
        {
            return;
        }

        _rows.Move(oldIndex, newIndex);
        _manualOrder = true;
        _settings.Display.SortColumn = -1;
        SchedulePreview();
        e.Handled = true;
    }

    private FileRow? RowFrom(DependencyObject? source)
    {
        while (source is not null && source is not ListViewItem)
        {
            source = VisualTreeHelper.GetParent(source);
        }

        return source is ListViewItem item ? item.DataContext as FileRow : null;
    }

    private void SyncMenus()
    {
        var display = _settings.Display;
        var criteria = _settings.Criteria;
        AutoSaveMenu.IsChecked = display.AutoSaveFavouriteOnExit;
        StorePathsMenu.IsChecked = display.StoreFavouritePath;
        IconsMenu.IsChecked = display.ShowIcons;
        HighlightMenu.IsChecked = display.HighlightActiveCriteria;
        WarningMenu.IsChecked = display.ShowWarning;
        ConfirmMenu.IsChecked = display.ShowConfirmation;
        GridMenu.IsChecked = display.ShowGridlines;
        PictureMenu.IsChecked = display.ShowPictureViewer;
        GroupMenu.IsChecked = display.GroupAffectedFiles;
        TogetherMenu.IsChecked = display.SortFilesAndFoldersTogether;
        FullRowMenu.IsChecked = display.FullRowSelect;
        AutoSelectMenu.IsChecked = display.AutoSelectEntries;
        LogicalMenu.IsChecked = display.LogicalSorting;
        TopMenu.IsChecked = display.AlwaysOnTop;
        TreeMenu.IsChecked = display.ShowTree;
        LogMenu.IsChecked = display.LogActivity;
        ExifMenu.IsChecked = display.ExtractExif;
        Id3Menu.IsChecked = display.ExtractId3;
        TipsMenu.IsChecked = display.ShowTipsOnStartup;
        IgnoreFileMenu.IsChecked = criteria.IgnoreFileExtensions;
        IgnoreFolderMenu.IsChecked = criteria.IgnoreFolderExtensions;
        PreventMenu.IsChecked = criteria.PreventDuplicates;
        OverwriteMenu.IsChecked = criteria.OverwriteTargets;
        ReverseMenu.IsChecked = criteria.ReverseOrder;
        RetainMenu.IsChecked = criteria.RetainAutonumber;
        CopyMenu.IsChecked = criteria.CopyNotMove;
        var size = ((int)display.FileSizeDisplay).ToString(CultureInfo.InvariantCulture);
        foreach (var item in AllItems(MainMenu))
        {
            if (item.Tag?.ToString() == size)
            {
                item.IsChecked = true;
            }
            else if (item.Tag is string tag && tag.Length == 1 && char.IsDigit(tag[0]))
            {
                item.IsChecked = false;
            }
        }
    }

    private void ApplyChrome()
    {
        if (FileList.View is GridView view && view.Columns.Count > 0)
        {
            view.Columns[0].Width = _settings.Display.ShowIcons ? 48 : 0;
        }

        TreeColumn.Width = _settings.Display.ShowTree ? new GridLength(240) : new GridLength(0);
        TreeSplitter.Visibility = _settings.Display.ShowTree ? Visibility.Visible : Visibility.Collapsed;
        var style = new Style(typeof(ListViewItem));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(220, 224, 228))));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, _settings.Display.ShowGridlines ? new Thickness(0, 0, 0, 1) : new Thickness(0)));
        style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new System.Windows.Data.Binding("Note")));
        FileList.ItemContainerStyle = style;
        _panel.ApplyDisplay(_settings.Display.HighlightActiveCriteria, _settings.Display.ColourActiveCriteria);
        Topmost = _settings.Display.AlwaysOnTop;
    }

    private void UpdatePicture()
    {
        if (_picture is not { IsVisible: true })
        {
            return;
        }

        var row = FileList.SelectedItems.Cast<FileRow>().LastOrDefault();
        _picture.ShowFile(row?.Entry.IsDirectory == true ? null : row?.Entry.FullPath);
    }

    private string ScanKey()
    {
        var criteria = _settings.Criteria;
        return string.Join('\n', _folder, criteria.SelectionEnabled && criteria.IncludeSubfolders, criteria.SelectionEnabled && criteria.IncludeHidden, _settings.Display.ExtractExif, _settings.Display.ExtractId3);
    }

    private string FilterKey()
    {
        var criteria = _settings.Criteria;
        return string.Join('\n', criteria.SelectionEnabled, criteria.Filter, criteria.FilterMatchCase, criteria.IncludeFolders, criteria.IncludeFiles, criteria.IncludeHidden, criteria.NameLengthMin, criteria.NameLengthMax, criteria.PathLengthMin, criteria.PathLengthMax);
    }

    private HashSet<string> SelectedPaths() =>
        FileList.SelectedItems.Cast<FileRow>().Select(row => row.Entry.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<MenuItem> AllItems(ItemsControl menu)
    {
        foreach (var item in menu.Items.OfType<MenuItem>())
        {
            yield return item;
            foreach (var child in AllItems(item))
            {
                yield return child;
            }
        }
    }

    private static SolidColorBrush BrushOf(int colorRef)
    {
        var brush = new SolidColorBrush(DialogChrome.FromColorRef(colorRef));
        brush.Freeze();
        return brush;
    }

    private sealed class MarqueeAdorner : Adorner
    {
        private static readonly Brush Fill = Freeze(new SolidColorBrush(Color.FromArgb(70, 18, 74, 110)));
        private static readonly Pen Edge = FreezePen(new Pen(new SolidColorBrush(Color.FromRgb(18, 74, 110)), 1));
        private Rect _rect;

        public MarqueeAdorner(UIElement adorned)
            : base(adorned)
        {
            IsHitTestVisible = false;
        }

        public void SetRect(Rect rect)
        {
            _rect = rect;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext context)
        {
            if (_rect.Width < 1 || _rect.Height < 1)
            {
                return;
            }

            context.DrawRectangle(Fill, Edge, _rect);
        }

        private static Brush Freeze(Brush brush)
        {
            brush.Freeze();
            return brush;
        }

        private static Pen FreezePen(Pen pen)
        {
            pen.Brush.Freeze();
            pen.Freeze();
            return pen;
        }
    }
}
