namespace BatchAutoRename;

public enum TimestampChoice
{
    NoChange,
    Current,
    Created,
    Modified,
    Accessed,
    Taken,
    Fixed,
    Delta,
}

public sealed class TimestampRequest
{
    public TimestampChoice Created { get; set; } = TimestampChoice.NoChange;
    public TimestampChoice Modified { get; set; } = TimestampChoice.NoChange;
    public TimestampChoice Accessed { get; set; } = TimestampChoice.NoChange;
    public DateTime CreatedFixed { get; set; }
    public DateTime ModifiedFixed { get; set; }
    public DateTime AccessedFixed { get; set; }
    public TimeSpan CreatedDelta { get; set; }
    public TimeSpan ModifiedDelta { get; set; }
    public TimeSpan AccessedDelta { get; set; }
}

public static class FileTimestampEdit
{
    public static IReadOnlyList<string> Apply(IEnumerable<FileEntry> entries, TimestampRequest request)
    {
        var errors = new List<string>();
        foreach (var entry in entries)
        {
            try
            {
                var created = Resolve(request.Created, entry.Created, entry, request.CreatedFixed, request.CreatedDelta);
                var modified = Resolve(request.Modified, entry.Modified, entry, request.ModifiedFixed, request.ModifiedDelta);
                if (created is not null)
                {
                    File.SetCreationTime(entry.FullPath, created.Value);
                    entry.PendingCreated = created;
                }

                if (modified is not null)
                {
                    File.SetLastWriteTime(entry.FullPath, modified.Value);
                    entry.PendingModified = modified;
                }

                var accessed = Resolve(request.Accessed, entry.Accessed, entry, request.AccessedFixed, request.AccessedDelta);
                if (accessed is not null)
                {
                    File.SetLastAccessTime(entry.FullPath, accessed.Value);
                    entry.PendingAccessed = accessed;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(entry.FileName + ": " + ex.Message);
            }
        }

        return errors;
    }

    private static DateTime? Resolve(TimestampChoice choice, DateTime current, FileEntry entry, DateTime fixedValue, TimeSpan delta)
    {
        return choice switch
        {
            TimestampChoice.Current => DateTime.Now,
            TimestampChoice.Created => entry.Created,
            TimestampChoice.Modified => entry.Modified,
            TimestampChoice.Accessed => entry.Accessed,
            TimestampChoice.Taken => entry.TakenOriginal ?? entry.TakenDigitized ?? entry.TakenModified,
            TimestampChoice.Fixed => fixedValue,
            TimestampChoice.Delta => current.Add(delta),
            _ => null,
        };
    }
}
