namespace BatchAutoRename;

public static class RenameApply
{
    public sealed class Step
    {
        public required string Kind { get; init; }
        public required string From { get; init; }
        public required string To { get; init; }
        public string? Backup { get; init; }
    }

    public sealed class Result
    {
        public int Renamed { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public List<string> Errors { get; } = [];
        public List<Step> Steps { get; } = [];
    }

    public static Result Execute(
        IReadOnlyList<RenamePreview> previews,
        bool copyNotMove,
        bool overwrite,
        bool log,
        string? logPath,
        string? backupDirectory)
    {
        var result = new Result();
        var work = new List<RenamePreview>();
        var movingDirectories = new List<string>();
        foreach (var preview in previews)
        {
            if (!preview.Selected || preview.Status == RenameStatus.Invalid)
            {
                continue;
            }

            if (!preview.WillChange)
            {
                result.Skipped++;
                continue;
            }

            work.Add(preview);
            if (preview.Entry.IsDirectory)
            {
                movingDirectories.Add(Path.GetFullPath(preview.Entry.FullPath));
            }
        }

        var ready = new List<RenamePreview>();
        foreach (var preview in work)
        {
            var full = Path.GetFullPath(preview.Entry.FullPath);
            var blocked = movingDirectories.Any(directory =>
                !string.Equals(directory, full, StringComparison.OrdinalIgnoreCase)
                && full.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
            if (blocked)
            {
                result.Failed++;
                result.Errors.Add(preview.Entry.FileName + ": it is inside a folder that is also being renamed.");
                continue;
            }

            ready.Add(preview);
        }

        ready.Sort((left, right) => right.Entry.FullPath.Length.CompareTo(left.Entry.FullPath.Length));
        var copies = new List<RenamePreview>();
        var moves = new List<RenamePreview>();
        foreach (var preview in ready)
        {
            var sameDirectory = string.Equals(
                Path.GetFullPath(preview.DestinationDirectory),
                Path.GetFullPath(preview.Entry.DirectoryPath),
                StringComparison.OrdinalIgnoreCase);
            if (copyNotMove && !sameDirectory)
            {
                copies.Add(preview);
            }
            else
            {
                moves.Add(preview);
            }
        }

        foreach (var preview in copies)
        {
            try
            {
                CopyItem(preview, result, overwrite, backupDirectory);
                WriteLog(log, logPath, preview);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result.Failed++;
                result.Errors.Add(preview.Entry.FileName + ": " + ex.Message);
            }
        }

        var staged = new List<(RenamePreview Preview, string Temp)>();
        foreach (var preview in moves)
        {
            var temp = Path.Combine(preview.Entry.DirectoryPath, ".batchautorename-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                if (preview.Entry.IsDirectory)
                {
                    Directory.Move(preview.Entry.FullPath, temp);
                }
                else
                {
                    File.Move(preview.Entry.FullPath, temp);
                }

                staged.Add((preview, temp));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result.Failed++;
                result.Errors.Add(preview.Entry.FileName + ": " + ex.Message);
            }
        }

        foreach (var (preview, temp) in staged)
        {
            try
            {
                Commit(preview, temp, result, overwrite, backupDirectory);
                WriteLog(log, logPath, preview);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Restore(preview, temp);
                result.Failed++;
                result.Errors.Add(preview.Entry.FileName + ": " + ex.Message);
            }
        }

        return result;
    }

    public static Result Undo(IReadOnlyList<Step> steps)
    {
        var result = new Result();
        for (var i = steps.Count - 1; i >= 0; i--)
        {
            var step = steps[i];
            try
            {
                if (step.Kind == "Copy")
                {
                    if (Directory.Exists(step.To))
                    {
                        Directory.Delete(step.To, recursive: true);
                    }
                    else if (File.Exists(step.To))
                    {
                        File.Delete(step.To);
                    }
                }
                else if (Directory.Exists(step.To))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(step.From)!);
                    Directory.Move(step.To, step.From);
                }
                else if (File.Exists(step.To))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(step.From)!);
                    File.Move(step.To, step.From, overwrite: true);
                }

                if (!string.IsNullOrEmpty(step.Backup) && File.Exists(step.Backup))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(step.To)!);
                    File.Copy(step.Backup, step.To, overwrite: true);
                }

                result.Renamed++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                result.Failed++;
                result.Errors.Add(ex.Message);
            }
        }

        return result;
    }

    public static string BuildBatch(IReadOnlyList<Step> steps)
    {
        var builder = new StringBuilder();
        builder.AppendLine("@echo off");
        foreach (var step in steps.Reverse())
        {
            if (step.Kind == "Copy")
            {
                builder.Append("del /F /Q \"").Append(step.To).AppendLine("\"");
                continue;
            }

            var directory = Path.GetDirectoryName(step.To);
            if (!string.IsNullOrEmpty(directory)
                && string.Equals(directory, Path.GetDirectoryName(step.From), StringComparison.OrdinalIgnoreCase))
            {
                builder.Append("cd /d \"").Append(directory).AppendLine("\"");
                builder.Append("REN \"").Append(Path.GetFileName(step.To)).Append("\" \"").Append(Path.GetFileName(step.From)).AppendLine("\"");
            }
            else
            {
                builder.Append("move /Y \"").Append(step.To).Append("\" \"").Append(step.From).AppendLine("\"");
            }
        }

        return builder.ToString();
    }

    private static void CopyItem(RenamePreview preview, Result result, bool overwrite, string? backupDirectory)
    {
        var destination = preview.DestinationPath;
        Directory.CreateDirectory(preview.DestinationDirectory);
        string? backup = null;
        if (File.Exists(destination) || Directory.Exists(destination))
        {
            if (!overwrite || preview.Entry.IsDirectory)
            {
                throw new IOException("The target already exists.");
            }

            backup = Backup(destination, backupDirectory);
        }

        if (preview.Entry.IsDirectory)
        {
            CopyDirectory(preview.Entry.FullPath, destination);
        }
        else
        {
            File.Copy(preview.Entry.FullPath, destination, overwrite: true);
        }

        result.Steps.Add(new Step { Kind = "Copy", From = preview.Entry.FullPath, To = destination, Backup = backup });
        result.Renamed++;
    }

    private static void Commit(RenamePreview preview, string temp, Result result, bool overwrite, string? backupDirectory)
    {
        var destination = preview.DestinationPath;
        Directory.CreateDirectory(preview.DestinationDirectory);
        string? backup = null;
        var occupied = preview.Entry.IsDirectory ? Directory.Exists(destination) : File.Exists(destination);
        if (occupied)
        {
            if (!overwrite || preview.Entry.IsDirectory)
            {
                throw new IOException("The target already exists.");
            }

            backup = Backup(destination, backupDirectory);
            File.Delete(destination);
        }

        if (preview.Entry.IsDirectory)
        {
            Directory.Move(temp, destination);
        }
        else
        {
            File.Move(temp, destination);
        }

        result.Steps.Add(new Step { Kind = "Move", From = preview.Entry.FullPath, To = destination, Backup = backup });
        result.Renamed++;
    }

    private static void Restore(RenamePreview preview, string temp)
    {
        if (!File.Exists(temp) && !Directory.Exists(temp))
        {
            return;
        }

        if (File.Exists(preview.Entry.FullPath) || Directory.Exists(preview.Entry.FullPath))
        {
            return;
        }

        if (preview.Entry.IsDirectory)
        {
            Directory.Move(temp, preview.Entry.FullPath);
        }
        else
        {
            File.Move(temp, preview.Entry.FullPath);
        }
    }

    private static void WriteLog(bool log, string? logPath, RenamePreview preview)
    {
        if (!log || string.IsNullOrWhiteSpace(logPath))
        {
            return;
        }

        var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            + "\t" + preview.Entry.FullPath
            + "\t" + preview.DestinationPath;
        File.AppendAllText(logPath, line + Environment.NewLine);
    }

    private static string? Backup(string destination, string? backupDirectory)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            return null;
        }

        var backup = Path.Combine(backupDirectory, Guid.NewGuid().ToString("N"), Path.GetFileName(destination));
        Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
        File.Copy(destination, backup, overwrite: true);
        return backup;
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var directory in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }
}
