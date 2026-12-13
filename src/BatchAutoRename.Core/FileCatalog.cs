namespace BatchAutoRename;

public static class FileCatalog
{
    public static IReadOnlyList<FileEntry> List(
        string root,
        bool subfolders,
        bool includeHidden,
        bool readExif,
        bool readId3,
        CancellationToken cancellationToken = default)
    {
        var results = new List<FileEntry>();
        Walk(Path.GetFullPath(root), subfolders, includeHidden, readExif, readId3, results, cancellationToken);
        return results;
    }

    private static void Walk(
        string directory,
        bool subfolders,
        bool includeHidden,
        bool readExif,
        bool readId3,
        List<FileEntry> results,
        CancellationToken cancellationToken)
    {
        IEnumerable<string> children;
        try
        {
            children = Directory.EnumerateFileSystemEntries(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }

        foreach (var path in children)
        {
            cancellationToken.ThrowIfCancellationRequested();
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            var isDirectory = (attributes & FileAttributes.Directory) != 0;
            var hidden = (attributes & FileAttributes.Hidden) != 0;
            if (hidden && !includeHidden)
            {
                continue;
            }

            if ((attributes & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }

            if (isDirectory)
            {
                results.Add(Create(path, attributes, true, false, false));
                if (subfolders)
                {
                    Walk(path, true, includeHidden, readExif, readId3, results, cancellationToken);
                }
            }
            else
            {
                results.Add(Create(path, attributes, false, readExif, readId3));
            }
        }
    }

    private static FileEntry Create(string path, FileAttributes attributes, bool isDirectory, bool readExif, bool readId3)
    {
        var info = new FileInfo(path);
        var fileName = info.Name;
        FileNameRules.Split(fileName, out var stem, out var extension);
        if (isDirectory)
        {
            stem = fileName;
            extension = "";
        }
        DateTime? takenOriginal = null;
        DateTime? takenDigitized = null;
        DateTime? takenModified = null;
        string? title = null;
        string? artist = null;
        string? album = null;
        string? track = null;
        string? year = null;
        if (!isDirectory && readExif)
        {
            var exif = MediaTags.ReadExifDates(path);
            takenOriginal = exif.Original;
            takenDigitized = exif.Digitized;
            takenModified = exif.Modified;
        }

        if (!isDirectory && readId3)
        {
            var id3 = MediaTags.ReadId3(path);
            title = id3.Title;
            artist = id3.Artist;
            album = id3.Album;
            track = id3.Track;
            year = id3.Year;
        }

        return new FileEntry
        {
            FullPath = path,
            DirectoryPath = info.DirectoryName ?? "",
            Stem = stem,
            Extension = extension,
            IsDirectory = isDirectory,
            IsHidden = (attributes & FileAttributes.Hidden) != 0,
            IsReadOnly = (attributes & FileAttributes.ReadOnly) != 0,
            IsArchive = (attributes & FileAttributes.Archive) != 0,
            IsSystem = (attributes & FileAttributes.System) != 0,
            Size = isDirectory ? 0 : info.Length,
            Created = info.CreationTime,
            Modified = info.LastWriteTime,
            Accessed = info.LastAccessTime,
            TakenOriginal = takenOriginal,
            TakenDigitized = takenDigitized,
            TakenModified = takenModified,
            Id3Title = title,
            Id3Artist = artist,
            Id3Album = album,
            Id3Track = track,
            Id3Year = year,
        };
    }
}
