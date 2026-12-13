namespace BatchAutoRename;

public static class SelectionFilter
{
    public static bool Allows(FileEntry entry, RenameCriteria criteria)
    {
        if (!criteria.SelectionEnabled)
        {
            return true;
        }

        if (entry.IsDirectory && !criteria.IncludeFolders)
        {
            return false;
        }

        if (!entry.IsDirectory && !criteria.IncludeFiles)
        {
            return false;
        }

        if (entry.IsHidden && !criteria.IncludeHidden)
        {
            return false;
        }

        var name = entry.FileName;
        if (criteria.NameLengthMin > 0 && name.Length < criteria.NameLengthMin)
        {
            return false;
        }

        if (criteria.NameLengthMax > 0 && name.Length > criteria.NameLengthMax)
        {
            return false;
        }

        if (criteria.PathLengthMin > 0 && entry.FullPath.Length < criteria.PathLengthMin)
        {
            return false;
        }

        if (criteria.PathLengthMax > 0 && entry.FullPath.Length > criteria.PathLengthMax)
        {
            return false;
        }

        return WildcardPattern.Matches(name, criteria.Filter, criteria.FilterMatchCase);
    }
}
