namespace BatchAutoRename;

public enum AttributeChoice
{
    NoChange,
    Clear,
    Set,
}

public static class FileAttributeEdit
{
    public static IReadOnlyList<string> Apply(
        IEnumerable<string> paths,
        AttributeChoice readOnly,
        AttributeChoice archive,
        AttributeChoice system,
        AttributeChoice hidden)
    {
        var errors = new List<string>();
        foreach (var path in paths)
        {
            try
            {
                var attributes = File.GetAttributes(path);
                attributes = Update(attributes, FileAttributes.ReadOnly, readOnly);
                attributes = Update(attributes, FileAttributes.Archive, archive);
                attributes = Update(attributes, FileAttributes.System, system);
                attributes = Update(attributes, FileAttributes.Hidden, hidden);
                File.SetAttributes(path, attributes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                errors.Add(Path.GetFileName(path) + ": " + ex.Message);
            }
        }

        return errors;
    }

    private static FileAttributes Update(FileAttributes attributes, FileAttributes flag, AttributeChoice choice)
    {
        return choice switch
        {
            AttributeChoice.Set => attributes | flag,
            AttributeChoice.Clear => attributes & ~flag,
            _ => attributes,
        };
    }
}
