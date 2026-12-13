using System.ComponentModel;
using System.Windows.Media;

namespace BatchAutoRename;

public sealed class FileRow : INotifyPropertyChanged
{
    public FileRow(FileEntry entry, string root, SizeDisplay sizeDisplay)
    {
        Entry = entry;
        Root = root;
        SizeMode = sizeDisplay;
        SubDir = Relative(root, entry.DirectoryPath);
        NewName = entry.FileName;
    }

    public FileEntry Entry { get; }
    public string Root { get; private set; }
    public SizeDisplay SizeMode { get; private set; }
    public RenamePreview? Preview { get; private set; }
    public RenameStatus Status { get; private set; } = RenameStatus.Unchanged;
    public string SubDir { get; private set; }
    public string NewName { get; private set; }
    public string Note { get; private set; } = "";
    public Brush NameBrush { get; private set; } = Brushes.Gray;

    public string Name => Entry.FileName;
    public string Glyph => Entry.IsDirectory ? "DIR" : "FILE";
    public string Type => Entry.IsDirectory ? "Folder" : Entry.Extension.Length == 0 ? "File" : Entry.Extension.ToUpperInvariant();
    public string Size => Entry.IsDirectory ? "" : FileNameRules.FormatSize(Entry.Size, SizeMode);
    public string Created => Stamp(Entry.Created);
    public string Modified => Stamp(Entry.Modified);
    public string Accessed => Stamp(Entry.Accessed);
    public string Taken => Entry.TakenOriginal is DateTime taken ? Stamp(taken) : "";
    public string Attributes => Entry.AttributeText;
    public string Track => Entry.Id3Track ?? "";
    public string NewLength => NewName.Length.ToString(CultureInfo.InvariantCulture);
    public bool CanRename => Preview is { Selected: true, Status: not RenameStatus.Invalid } && Preview.WillChange;

    public event PropertyChangedEventHandler? PropertyChanged;

    public void SetPlace(string root, SizeDisplay sizeDisplay)
    {
        Root = root;
        SizeMode = sizeDisplay;
        SubDir = Relative(root, Entry.DirectoryPath);
        Raise(nameof(SubDir));
        Raise(nameof(Size));
    }

    public void ApplyPreview(RenamePreview preview, Brush changed, Brush invalid)
    {
        Preview = preview;
        Status = preview.Status;
        NewName = preview.NewFileName;
        Note = preview.Message;
        NameBrush = preview.Status == RenameStatus.Invalid
            ? invalid
            : preview.WillChange ? changed : Brushes.Gray;
        Raise(nameof(NewName));
        Raise(nameof(Note));
        Raise(nameof(NewLength));
        Raise(nameof(NameBrush));
        Raise(nameof(Status));
    }

    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private static string Stamp(DateTime value) => value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public static string Relative(string root, string directory)
    {
        var basePath = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (directory.Equals(basePath, StringComparison.OrdinalIgnoreCase))
        {
            return "";
        }

        var prefix = basePath + Path.DirectorySeparatorChar;
        if (directory.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return directory[prefix.Length..];
        }

        return directory;
    }
}
