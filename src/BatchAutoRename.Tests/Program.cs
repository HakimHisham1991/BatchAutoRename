using System.Text;

namespace BatchAutoRename.Tests;

internal static class Program
{
    private static int _failed;

    public static int Main()
    {
        Rules();
        TextGroups();
        Numbering();
        DatesAndFolders();
        FiltersAndDocuments();
        Media();
        Disk();
        Console.WriteLine(_failed == 0 ? "All tests passed." : _failed + " failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void Rules()
    {
        var directory = @"C:\Photos\Trip";
        Check("regex replace", Name(Entry(directory, "Hello.txt"), C(c =>
        {
            c.RegexMatch = "ell";
            c.RegexReplace = "a";
        })) == "Hao.txt");
        Check("regex keeps extension out", Name(Entry(directory, "a.txt"), C(c =>
        {
            c.RegexMatch = "txt";
            c.RegexReplace = "bin";
        })) == "a.txt");
        Check("regex include extension", Name(Entry(directory, "a.txt"), C(c =>
        {
            c.RegexMatch = "txt";
            c.RegexReplace = "bin";
            c.RegexIncludeExtension = true;
        })) == "a.bin");
        Check("invalid regex", Preview(Entry(directory, "a.txt"), C(c => c.RegexMatch = "(")).Status == RenameStatus.Invalid);

        Check("remove name", Name(Entry(directory, "Hello.txt"), C(c => c.NameMode = NameMode.Remove)) == ".txt");
        Check("fixed name", Name(Entry(directory, "Hello.txt"), C(c =>
        {
            c.NameMode = NameMode.Fixed;
            c.NameFixed = "Picture";
        })) == "Picture.txt");
        Check("reverse name", Name(Entry(directory, "Hello.txt"), C(c => c.NameMode = NameMode.Reverse)) == "olleH.txt");

        Check("replace ignore case", Name(Entry(directory, "Photo_photo.txt"), C(c =>
        {
            c.ReplaceText = "photo";
            c.ReplaceWith = "pic";
        })) == "pic_pic.txt");
        Check("replace match case", Name(Entry(directory, "Photo_photo.txt"), C(c =>
        {
            c.ReplaceText = "photo";
            c.ReplaceWith = "pic";
            c.ReplaceMatchCase = true;
        })) == "Photo_pic.txt");

        Check("upper case", Name(Entry(directory, "Hello World.txt"), C(c => c.CaseMode = CaseMode.Upper)) == "HELLO WORLD.txt");
        Check("title case", Name(Entry(directory, "hello world.txt"), C(c => c.CaseMode = CaseMode.Title)) == "Hello World.txt");
        Check("sentence case", Name(Entry(directory, "hello world.txt"), C(c => c.CaseMode = CaseMode.Sentence)) == "Hello world.txt");
        Check("case exception", Name(Entry(directory, "my ipod.txt"), C(c =>
        {
            c.CaseMode = CaseMode.Title;
            c.CaseExceptions = "iPod";
        })) == "My iPod.txt");
    }

    private static void TextGroups()
    {
        var directory = @"C:\Photos\Trip";
        Check("remove first last", Name(Entry(directory, "abcdef.txt"), C(c =>
        {
            c.RemoveFirst = 2;
            c.RemoveLast = 1;
        })) == "cde.txt");
        Check("remove range", Name(Entry(directory, "abcdef.txt"), C(c =>
        {
            c.RemoveFrom = 2;
            c.RemoveTo = 4;
        })) == "aef.txt");
        Check("remove chars and words", Name(Entry(directory, "cat and dog.txt"), C(c =>
        {
            c.RemoveChars = "a";
            c.RemoveWords = "dog";
        })) == "ct nd.txt");
        Check("crop before", Name(Entry(directory, "before-KEEP.txt"), C(c =>
        {
            c.CropMode = CropMode.Before;
            c.CropMarker = "-";
        })) == "before.txt");
        Check("digits symbols accents trim", Name(Entry(directory, "  Café #1.txt"), C(c =>
        {
            c.RemoveDigits = true;
            c.RemoveSymbols = true;
            c.RemoveAccents = true;
            c.TrimBlanks = true;
        })) == "Cafe.txt");
        Check("double space and high", Name(Entry(directory, "A  B\u00A9.txt"), C(c =>
        {
            c.CollapseSpaces = true;
            c.RemoveHigh = true;
        })) == "A B.txt");
        Check("lead dots", Name(Entry(directory, "..secret.txt"), C(c => c.LeadDots = LeadDotMode.DotDot)) == "secret.txt");
        Check("clear text", Name(Entry(directory, "secret.txt"), C(c => c.RemoveAllText = true)) == ".txt");

        Check("move first to end", Name(Entry(directory, "abcdef.txt"), C(c =>
        {
            c.MoveSource = MoveCopySource.MoveFirst;
            c.MoveCount = 2;
            c.MoveTarget = MoveCopyTarget.End;
            c.MoveSeparator = "-";
        })) == "cdef-ab.txt");
        Check("copy last to start", Name(Entry(directory, "abcdef.txt"), C(c =>
        {
            c.MoveSource = MoveCopySource.CopyLast;
            c.MoveCount = 2;
            c.MoveTarget = MoveCopyTarget.Start;
            c.MoveSeparator = "-";
        })) == "ef-abcdef.txt");

        Check("prefix insert suffix", Name(Entry(directory, "Name.txt"), C(c =>
        {
            c.Prefix = "Pre_";
            c.InsertText = "X";
            c.InsertAt = 2;
            c.Suffix = "_Suf";
        })) == "PXre_Name_Suf.txt");
        Check("word space", Name(Entry(directory, "CamelCase.txt"), C(c => c.WordSpace = true)) == "Camel Case.txt");
        Check("extension fixed extra remove", Name(Entry(directory, "A.TXT"), C(c =>
        {
            c.ExtensionMode = ExtensionMode.Fixed;
            c.ExtensionFixed = ".html";
        })) == "A.html");
        Check("extension extra", Name(Entry(directory, "A.txt"), C(c =>
        {
            c.ExtensionMode = ExtensionMode.Extra;
            c.ExtensionFixed = "bak";
        })) == "A.txt.bak");
        Check("ignore extension", Name(Entry(directory, "Hello.txt"), C(c =>
        {
            c.IgnoreFileExtensions = true;
            c.CaseMode = CaseMode.Lower;
        })) == "hello.txt");
        Check("folder extension", Name(Folder(directory, "Trip.backup"), C(c =>
        {
            c.IgnoreFolderExtensions = false;
            c.ExtensionMode = ExtensionMode.Fixed;
            c.ExtensionFixed = "html";
        })) == "Trip.html");
        Check("id3 token", Name(Entry(directory, "song.mp3", title: "Song", artist: "Ada"), C(c =>
        {
            c.NameMode = NameMode.Fixed;
            c.NameFixed = "<artist> - <title>";
        })) == "Ada - Song.mp3");
        Check("character map", Name(Entry(directory, "a-b.txt"), C(c => c.CharacterTranslations = "-=_")) == "a_b.txt");
        Check("imported pair", Name(Entry(directory, "a.txt"), C(_ => { }), [new RenamePair { From = "a.txt", To = "b.log" }]) == "b.log");
        Check("invalid character", Preview(Entry(directory, "a.txt"), C(c =>
        {
            c.NameMode = NameMode.Fixed;
            c.NameFixed = "a:b";
        })).Status == RenameStatus.Invalid);
    }

    private static void Numbering()
    {
        var directory = @"C:\Photos";
        var files = new[] { Entry(directory, "b.txt"), Entry(directory, "a.txt"), Entry(directory + @"\Sub", "c.txt") };
        var criteria = C(c =>
        {
            c.NumberMode = NumberPlacement.Prefix;
            c.NumberPad = 3;
            c.NumberSeparator = "-";
        });
        var names = Names(files, criteria, @"C:\Photos");
        Check("number pad", names[0] == "001-b.txt" && names[1] == "002-a.txt");
        criteria.NumberBase = 16;
        criteria.NumberPad = 0;
        criteria.NumberStart = 10;
        criteria.NumberSeparator = "";
        Check("hex number", Name(files[0], criteria) == "Ab.txt");
        criteria.NumberBase = 10;
        criteria.NumberStart = 1;
        criteria.NumberAlpha = AlphaSequence.Upper;
        criteria.NumberMode = NumberPlacement.Suffix;
        criteria.NumberSeparator = "";
        Check("alpha number", Name(files[0], criteria) == "bA.txt");
        criteria.NumberAlpha = AlphaSequence.None;
        criteria.NumberRoman = RomanStyle.Upper;
        criteria.NumberStart = 4;
        Check("roman number", Name(files[0], criteria) == "bIV.txt");
        criteria.NumberRoman = RomanStyle.None;
        criteria.NumberMode = NumberPlacement.Prefix;
        criteria.NumberSeparator = "-";
        criteria.NumberStart = 1;
        criteria.NumberBreak = 1;
        var broken = Names([Entry(directory, "apple.txt"), Entry(directory, "apricot.txt"), Entry(directory, "banana.txt")], criteria, directory);
        Check("break restart", broken[0] == "1-apple.txt" && broken[1] == "2-apricot.txt" && broken[2] == "1-banana.txt");
        criteria.NumberBreak = 0;
        criteria.NumberRestartEachFolder = true;
        var folders = Names([Entry(directory, "a.txt"), Entry(directory + @"\Sub", "b.txt")], criteria, directory);
        Check("folder restart", folders[0] == "1-a.txt" && folders[1] == "1-b.txt");
        criteria.NumberRestartEachFolder = false;
        criteria.ReverseOrder = true;
        var reversed = Names([Entry(directory, "a.txt"), Entry(directory, "b.txt")], criteria, directory);
        Check("reverse numbers", reversed[0] == "2-a.txt" && reversed[1] == "1-b.txt");
        var unselected = Names([Entry(directory, "a.txt"), Entry(directory, "b.txt")], C(c =>
        {
            c.Prefix = "n_";
            c.NumberMode = NumberPlacement.Prefix;
            c.NumberSeparator = "-";
            c.ReverseOrder = false;
        }), directory, [false, true]);
        Check("unselected skips number", unselected[0] == "a.txt" && unselected[1] == "1-n_b.txt");
    }

    private static void DatesAndFolders()
    {
        var when = new DateTime(2024, 3, 5, 6, 7, 8);
        var entry = Entry(@"C:\Photos\2024\Trip", "img.txt", when);
        Check("date prefix", Name(entry, C(c =>
        {
            c.DateMode = DatePlacement.Prefix;
            c.DateFormat = DateFormatKind.Ymd;
            c.DateSeparator = " ";
            c.DateSegment = "-";
            c.DateCentury = true;
        })) == "2024-03-05 img.txt");
        Check("custom date", Name(entry, C(c =>
        {
            c.DateMode = DatePlacement.Suffix;
            c.DateFormat = DateFormatKind.Custom;
            c.DateCustom = "YYYYMMDD";
            c.DateSeparator = "_";
        })) == "img_20240305.txt");
        Check("new date warning", Preview(entry, C(c =>
        {
            c.DateMode = DatePlacement.Suffix;
            c.DateKind = DateKind.CreationNew;
        })).Status == RenameStatus.Warning);
        Check("folder both levels", Name(entry, C(c =>
        {
            c.FolderMode = FolderPlacement.Both;
            c.FolderLevels = 2;
            c.FolderSeparator = "-";
        })) == "2024-Trip-img-2024-Trip.txt");
        var taken = Entry(@"C:\Photos", "pic.jpg", when);
        taken = new FileEntry
        {
            FullPath = taken.FullPath,
            DirectoryPath = taken.DirectoryPath,
            Stem = taken.Stem,
            Extension = taken.Extension,
            IsDirectory = false,
            Created = when,
            Modified = when,
            Accessed = when,
            TakenOriginal = new DateTime(1999, 1, 2, 3, 4, 5),
        };
        Check("taken date", Name(taken, C(c =>
        {
            c.DateMode = DatePlacement.Prefix;
            c.DateKind = DateKind.TakenOriginal;
            c.DateFormat = DateFormatKind.Ymd;
            c.DateSeparator = "_";
            c.DateSegment = "";
        })) == "19990102_pic.jpg");
    }

    private static void FiltersAndDocuments()
    {
        var entry = Entry(@"C:\Photos", "Cat.JPG");
        Check("wildcard", SelectionFilter.Allows(entry, C(c => c.Filter = "*.jpg")));
        Check("contains", SelectionFilter.Allows(entry, C(c =>
        {
            c.Filter = "cat";
            c.FilterMatchCase = false;
        })));
        Check("match case filter", !SelectionFilter.Allows(entry, C(c =>
        {
            c.Filter = "cat";
            c.FilterMatchCase = true;
        })));
        Check("name length", !SelectionFilter.Allows(entry, C(c => c.NameLengthMin = 20)));
        Check("natural sort", NaturalSort.Compare("a2", "a10", true) < 0);
        Check("duplicate suffix", Duplicate());

        var criteria = RenameCriteria.CreateDefault();
        var ini = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Case"] = new(StringComparer.OrdinalIgnoreCase) { ["Change"] = "2" },
            ["Extension"] = new(StringComparer.OrdinalIgnoreCase) { ["Mode"] = "4", ["Fixed"] = "html" },
            ["Filename"] = new(StringComparer.OrdinalIgnoreCase) { ["Mode"] = "1" },
            ["Auto-Number"] = new(StringComparer.OrdinalIgnoreCase) { ["Mode"] = "1", ["Base"] = "8", ["Pad"] = "3" },
            ["Auto Date"] = new(StringComparer.OrdinalIgnoreCase) { ["Mode"] = "1", ["Type"] = "0", ["Format"] = "8", ["Century"] = "1" },
            ["Replacements"] = new(StringComparer.OrdinalIgnoreCase) { ["Replace"] = " ", ["With"] = "_" },
        };
        BruDocument.Apply(ini, criteria);
        Check("sample case", criteria.CaseMode == CaseMode.Upper);
        Check("sample extension", criteria.ExtensionMode == ExtensionMode.Fixed && criteria.ExtensionFixed == "html");
        Check("sample filename", criteria.NameMode == NameMode.Remove);
        Check("sample number", criteria.NumberMode == NumberPlacement.Prefix && criteria.NumberBase == 10 && criteria.NumberPad == 3);
        Check("sample date", criteria.DateMode == DatePlacement.Prefix && criteria.DateKind == DateKind.CreationCurrent && criteria.DateFormat == DateFormatKind.YmdHms);
        Check("sample replace", criteria.ReplaceText == " " && criteria.ReplaceWith == "_");

        var round = C(c =>
        {
            c.Prefix = "A";
            c.CaseMode = CaseMode.Lower;
            c.NumberMode = NumberPlacement.Suffix;
        });
        var path = Path.Combine(Path.GetTempPath(), "bar-criteria-" + Guid.NewGuid().ToString("N") + ".bru");
        var settings = new UserSettings { Criteria = round, Display = DisplaySettings.CreateDefault() };
        settings.Display.LogicalSorting = false;
        settings.Display.CriteriaHeight = 280;
        settings.Save(path);
        var loaded = UserSettings.Load(path);
        File.Delete(path);
        Check("settings roundtrip", loaded.Criteria.Prefix == "A" && loaded.Criteria.CaseMode == CaseMode.Lower && !loaded.Display.LogicalSorting && Math.Abs(loaded.Display.CriteriaHeight - 280) < 0.01);
        Check("folders default", RenameCriteria.CreateDefault().IncludeFolders);

        var legacy = Path.Combine(Path.GetTempPath(), "bar-legacy-" + Guid.NewGuid().ToString("N") + ".ini");
        File.WriteAllText(legacy, "[Selections]\r\nFolders=0\r\nFiles=1\r\n");
        var migrated = UserSettings.Load(legacy);
        File.Delete(legacy);
        Check("folders migrate", migrated.Criteria.IncludeFolders && migrated.Criteria.IncludeFiles);

        var choicePath = Path.Combine(Path.GetTempPath(), "bar-folders-" + Guid.NewGuid().ToString("N") + ".ini");
        var choice = new UserSettings { Criteria = RenameCriteria.CreateDefault(), Display = DisplaySettings.CreateDefault() };
        choice.Criteria.IncludeFolders = false;
        choice.Display.CriteriaRevision = 2;
        choice.Save(choicePath);
        var kept = UserSettings.Load(choicePath);
        File.Delete(choicePath);
        Check("folders choice kept", !kept.Criteria.IncludeFolders);
    }

    private static void Media()
    {
        var path = Path.Combine(Path.GetTempPath(), "bar-id3-" + Guid.NewGuid().ToString("N") + ".mp3");
        var tag = new byte[128];
        tag[0] = (byte)'T';
        tag[1] = (byte)'A';
        tag[2] = (byte)'G';
        Encoding.Latin1.GetBytes("Song").CopyTo(tag, 3);
        Encoding.Latin1.GetBytes("Ada").CopyTo(tag, 33);
        Encoding.Latin1.GetBytes("1998").CopyTo(tag, 93);
        tag[125] = 0;
        tag[126] = 4;
        File.WriteAllBytes(path, tag);
        var id3 = MediaTags.ReadId3(path);
        File.Delete(path);
        Check("id3v1", id3.Title == "Song" && id3.Artist == "Ada" && id3.Year == "1998" && id3.Track == "4");

        var jpeg = ExifJpeg(new DateTime(2010, 8, 9, 10, 11, 12));
        var photo = Path.Combine(Path.GetTempPath(), "bar-exif-" + Guid.NewGuid().ToString("N") + ".jpg");
        File.WriteAllBytes(photo, jpeg);
        var dates = MediaTags.ReadExifDates(photo);
        File.Delete(photo);
        Check("exif date", dates.Original == new DateTime(2010, 8, 9, 10, 11, 12));
    }

    private static void Disk()
    {
        var root = Path.Combine(Path.GetTempPath(), "bar-apply-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var first = Path.Combine(root, "a.txt");
        var second = Path.Combine(root, "b.txt");
        File.WriteAllText(first, "one");
        File.WriteAllText(second, "two");
        var entries = FileCatalog.List(root, false, false, false, false);
        var criteria = RenameCriteria.CreateDefault();
        criteria.Prefix = "n_";
        var selected = entries.Select(_ => true).ToArray();
        var plan = RenameEngine.Build(entries, selected, criteria, root, [], out var next);
        var applied = RenameApply.Execute(plan, false, false, true, Path.Combine(root, "log.txt"), null);
        Check("apply rename", applied.Failed == 0 && File.Exists(Path.Combine(root, "n_a.txt")) && File.Exists(Path.Combine(root, "n_b.txt")));
        Check("next number stays", next == 1);
        var undone = RenameApply.Undo(applied.Steps);
        Check("undo rename", undone.Failed == 0 && File.Exists(first) && File.ReadAllText(first) == "one");
        Check("undo batch", RenameApply.BuildBatch(applied.Steps).Contains("REN \"", StringComparison.Ordinal));

        File.WriteAllText(first, "one");
        File.WriteAllText(second, "two");
        var left = Entry(root, "a.txt");
        var right = Entry(root, "b.txt");
        var swap = new[]
        {
            new RenamePreview
            {
                Entry = Real(first),
                Selected = true,
                NewFileName = "b.txt",
                DestinationDirectory = root,
                Status = RenameStatus.Ok,
            },
            new RenamePreview
            {
                Entry = Real(second),
                Selected = true,
                NewFileName = "a.txt",
                DestinationDirectory = root,
                Status = RenameStatus.Ok,
            },
        };
        _ = left;
        _ = right;
        var swapped = RenameApply.Execute(swap, false, false, false, null, null);
        Check("swap files", swapped.Failed == 0 && File.ReadAllText(first) == "two" && File.ReadAllText(second) == "one");

        File.SetAttributes(first, FileAttributes.ReadOnly);
        var attributeErrors = FileAttributeEdit.Apply([first], AttributeChoice.Clear, AttributeChoice.Set, AttributeChoice.NoChange, AttributeChoice.NoChange);
        var attributes = File.GetAttributes(first);
        Check("attributes", attributeErrors.Count == 0 && (attributes & FileAttributes.ReadOnly) == 0 && (attributes & FileAttributes.Archive) != 0);
        var stamped = Real(first);
        var stampErrors = FileTimestampEdit.Apply([stamped], new TimestampRequest
        {
            Modified = TimestampChoice.Fixed,
            ModifiedFixed = new DateTime(2001, 2, 3, 4, 5, 6),
        });
        Check("timestamp", stampErrors.Count == 0 && File.GetLastWriteTime(first) == new DateTime(2001, 2, 3, 4, 5, 6) && stamped.PendingModified is not null);
        Directory.Delete(root, true);
    }

    private static bool Duplicate()
    {
        var directory = @"C:\Photos";
        var criteria = C(c =>
        {
            c.NameMode = NameMode.Fixed;
            c.NameFixed = "Same";
            c.PreventDuplicates = true;
        });
        var names = Names([Entry(directory, "a.txt"), Entry(directory, "b.txt")], criteria, directory);
        return names[0] == "Same.txt" && names[1] == "Same (2).txt";
    }

    private static FileEntry Real(string path)
    {
        var info = new FileInfo(path);
        FileNameRules.Split(info.Name, out var stem, out var extension);
        return new FileEntry
        {
            FullPath = path,
            DirectoryPath = info.DirectoryName ?? "",
            Stem = stem,
            Extension = extension,
            IsDirectory = false,
            Size = info.Length,
            Created = info.CreationTime,
            Modified = info.LastWriteTime,
            Accessed = info.LastAccessTime,
        };
    }

    private static byte[] ExifJpeg(DateTime moment)
    {
        var date = Encoding.ASCII.GetBytes(moment.ToString("yyyy:MM:dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "\0");
        var tiff = new List<byte> { (byte)'I', (byte)'I', 0x2A, 0x00, 8, 0, 0, 0 };
        tiff.AddRange([1, 0]);
        tiff.AddRange([0x69, 0x87]);
        tiff.AddRange([4, 0]);
        tiff.AddRange([1, 0, 0, 0]);
        var subOffset = 8 + 2 + 12 + 4;
        tiff.AddRange(BitConverter.GetBytes(subOffset));
        tiff.AddRange([0, 0, 0, 0]);
        tiff.AddRange([1, 0]);
        tiff.AddRange([0x03, 0x90]);
        tiff.AddRange([2, 0]);
        tiff.AddRange(BitConverter.GetBytes(date.Length));
        var valueOffset = subOffset + 2 + 12;
        tiff.AddRange(BitConverter.GetBytes(valueOffset));
        tiff.AddRange(date);
        var payload = Encoding.ASCII.GetBytes("Exif\0\0").Concat(tiff).ToArray();
        var size = payload.Length + 2;
        var file = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE1, (byte)(size >> 8), (byte)size };
        file.AddRange(payload);
        file.AddRange([0xFF, 0xD9]);
        return file.ToArray();
    }

    private static FileEntry Folder(string directory, string name)
    {
        var moment = new DateTime(2020, 1, 2, 3, 4, 5);
        return new FileEntry
        {
            FullPath = Path.Combine(directory, name),
            DirectoryPath = directory,
            Stem = name,
            Extension = "",
            IsDirectory = true,
            Created = moment,
            Modified = moment,
            Accessed = moment,
        };
    }

    private static FileEntry Entry(string directory, string fileName, DateTime? when = null, string? title = null, string? artist = null)
    {
        FileNameRules.Split(fileName, out var stem, out var extension);
        var moment = when ?? new DateTime(2020, 1, 2, 3, 4, 5);
        return new FileEntry
        {
            FullPath = Path.Combine(directory, fileName),
            DirectoryPath = directory,
            Stem = stem,
            Extension = extension,
            IsDirectory = false,
            Created = moment,
            Modified = moment,
            Accessed = moment,
            Id3Title = title,
            Id3Artist = artist,
        };
    }

    private static RenameCriteria C(Action<RenameCriteria> edit)
    {
        var criteria = RenameCriteria.CreateDefault();
        edit(criteria);
        return criteria;
    }

    private static RenamePreview Preview(FileEntry entry, RenameCriteria criteria, IReadOnlyList<RenamePair>? pairs = null)
    {
        return RenameEngine.Build([entry], [true], criteria, entry.DirectoryPath, pairs, out _)[0];
    }

    private static string Name(FileEntry entry, RenameCriteria criteria, IReadOnlyList<RenamePair>? pairs = null)
    {
        return Preview(entry, criteria, pairs).NewFileName;
    }

    private static string[] Names(IReadOnlyList<FileEntry> entries, RenameCriteria criteria, string root, IReadOnlyList<bool>? selected = null)
    {
        return RenameEngine.Build(entries, selected, criteria, root, [], out _).Select(item => item.NewFileName).ToArray();
    }

    private static void Check(string name, bool passed)
    {
        Console.WriteLine((passed ? "PASS " : "FAIL ") + name);
        if (!passed)
        {
            _failed++;
        }
    }
}
