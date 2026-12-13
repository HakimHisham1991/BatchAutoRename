namespace BatchAutoRename;

public enum RenameStatus
{
    Ok,
    Unchanged,
    Warning,
    Invalid,
}

public sealed class RenamePreview
{
    public required FileEntry Entry { get; init; }
    public bool Selected { get; init; }
    public string NewFileName { get; set; } = "";
    public string DestinationDirectory { get; set; } = "";
    public RenameStatus Status { get; set; }
    public string Message { get; set; } = "";
    public string DebugText { get; set; } = "";

    public string DestinationPath => Path.Combine(DestinationDirectory, NewFileName);

    public bool WillChange
    {
        get
        {
            if (!string.Equals(NewFileName, Entry.FileName, StringComparison.Ordinal))
            {
                return true;
            }

            try
            {
                return !string.Equals(
                    Path.GetFullPath(DestinationDirectory),
                    Path.GetFullPath(Entry.DirectoryPath),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return true;
            }
        }
    }
}
