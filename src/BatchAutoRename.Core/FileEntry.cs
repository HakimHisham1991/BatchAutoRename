namespace BatchAutoRename;

public sealed class FileEntry
{
    public required string FullPath { get; init; }
    public required string DirectoryPath { get; init; }
    public required string Stem { get; init; }
    public required string Extension { get; init; }
    public required bool IsDirectory { get; init; }
    public bool IsHidden { get; init; }
    public bool IsReadOnly { get; init; }
    public bool IsArchive { get; init; }
    public bool IsSystem { get; init; }
    public long Size { get; init; }
    public DateTime Created { get; init; }
    public DateTime Modified { get; init; }
    public DateTime Accessed { get; init; }
    public DateTime? TakenOriginal { get; init; }
    public DateTime? TakenDigitized { get; init; }
    public DateTime? TakenModified { get; init; }
    public string? Id3Title { get; init; }
    public string? Id3Artist { get; init; }
    public string? Id3Album { get; init; }
    public string? Id3Track { get; init; }
    public string? Id3Year { get; init; }
    public DateTime? PendingCreated { get; set; }
    public DateTime? PendingModified { get; set; }
    public DateTime? PendingAccessed { get; set; }

    public string FileName => FileNameRules.Join(Stem, Extension);

    public string AttributeText
    {
        get
        {
            var letters = new StringBuilder();
            if (IsReadOnly)
            {
                letters.Append('R');
            }

            if (IsArchive)
            {
                letters.Append('A');
            }

            if (IsSystem)
            {
                letters.Append('S');
            }

            if (IsHidden)
            {
                letters.Append('H');
            }

            return letters.ToString();
        }
    }
}
