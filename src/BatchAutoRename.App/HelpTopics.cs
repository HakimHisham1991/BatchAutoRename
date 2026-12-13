namespace BatchAutoRename;

public static class HelpTopics
{
    public static IReadOnlyList<(string Title, string Body)> Topics { get; } =
    [
        ("Overview",
            """
            BatchAutoRename builds a new name for every selected file or folder, shows it before anything is written, and then renames or copies the items you accept.

            Rules run in a fixed order. An empty field does nothing. Each numbered group can be switched off. A group with an orange border is on and differs from a blank rule set.

            The program stores its settings in BatchAutoRename.ini beside the program file. It does not use the network.
            """),
        ("1  Regular expression",
            """
            Match is a .NET regular expression applied to the file name. Replace is the replacement text. \1 through \9 in the replacement become capture groups.

            Leave "Include extension" off to keep the extension outside the match. Turn it on when the pattern should see the whole name, including the dot and extension.

            An invalid pattern marks the row and skips the later rules for that item.
            """),
        ("2  Name",
            """
            Keep leaves the name alone. Remove clears it so only the extension remains. Fixed replaces the name with the text you type. Reverse writes the characters backwards.

            Tags such as <artist> and <title> are filled from ID3 data when that data was read.
            """),
        ("3  Replace",
            """
            Finds the text in "Replace" and writes "With" in its place. The search ignores case unless Match case is on. This is a plain text replace, not a pattern.
            """),
        ("4  Case",
            """
            Same, lower, UPPER, Title Case, or Sentence case. Exceptions is a list of words separated by spaces. After the case change, each of those words is put back with the exact letters you typed, wherever the same word appears.
            """),
        ("5  Remove",
            """
            First n and Last n drop characters from the ends. From and To are character positions, counting from 1, and both ends are included. 0 means that side is not set.

            Chars deletes every listed character. Words deletes whole words. Crop keeps the text before a marker, after a marker, or deletes every copy of the marker.

            Digits, symbols, accents, characters above ASCII 127, a trim, and collapsed double spaces can be combined. All characters clears the name. Lead dots can drop a leading ".." or every leading and trailing dot.
            """),
        ("6  Move / copy",
            """
            Copy or move the first or last n characters to the start, the end, or a 1-based position. The separator is placed beside the moved text. Copy keeps the original characters as well.
            """),
        ("7  Add",
            """
            Prefix is added at the start, Suffix at the end, and Insert at a 1-based position. Word space inserts a space before a capital letter that follows a lowercase letter.
            """),
        ("8  Auto date",
            """
            Places a date at the start or the end. Current dates are the ones already on the file. New dates are timestamps you assigned in this session with Actions, Change timestamps, and they stay available until you refresh the list.

            Taken dates come from the picture's Exif data: original, digitized, modified, or the most recent of those three. If a taken date is missing, the row is a warning and the date is left off.

            Formats are day-month-year, month-day-year, or year-month-day, with optional time. Seg is the character between the date parts. Sep is the character between the date and the name. Century off uses a two-digit year. Custom text uses YYYY, YY, MMMM, MMM, MM, DD, HH, NN for minutes, and SS. Other characters are copied as written. Offset adds or subtracts hours.
            """),
        ("9  Folder name",
            """
            Adds parent folder names as a prefix, a suffix, or both. Levels is how many parents to include, nearest last in the prefix. The separator is placed between the folder names and the file name.
            """),
        ("10  Numbering",
            """
            Numbers are applied only to selected rows, in the order they appear in the list. Drag a rectangle across the rows to select them. Hold Alt and drag a row to change that order, or reverse the numbering direction from Options.

            Prefix, suffix, or insert at a 1-based position. Start, increment, and pad control the counter. Pad writes leading zeros. The separator sits between the number and the name.

            Break restarts the counter when the first n characters of the original name change. Restart each folder does the same when the folder changes. Bases run from 2 to 36. A-Z and a-z count like a spreadsheet (1 is A, 27 is AA). Roman numerals replace the base while a Roman style is selected. After a successful rename, Retain number can store the next start value.
            """),
        ("11  Extension",
            """
            Keep, lower, upper, or same case as the file name. Fixed replaces the extension. Extra appends another extension. Remove drops the extension. A leading dot in the fixed text is ignored.

            Ignore file extensions treats the whole file name, including the dot, as the name while the extension rule is Keep. Ignore folder extensions does the same for folders. Turn folder ignoring off when a folder name should split at its last dot.
            """),
        ("12  Selections",
            """
            The filter decides which names appear. Separate masks with ; or |. A mask that contains * or ? matches a name. Any other text matches when it appears anywhere in the name. Match case applies to that search.

            Folders is on by default, so folders appear with the files. Files, hidden items, and minimum or maximum name and path lengths narrow the list further. Subfolders reads directories below the one you opened. Hidden items are skipped on the read, not only hidden in the list, so change that box and the folder is read again.

            Switching the group off shows every item that was read.
            """),
        ("13  New location",
            """
            Moves or copies the renamed items into another folder. Relative subfolders are kept when you scanned more than one level. Copy, not move, leaves the originals in place when the destination folder is different. A new name in the same folder is still a rename.

            Two items in one batch are never given the same destination. Prevent duplicates appends " (2)", " (3)", and so on. Overwrite can replace an existing file that is not part of this batch. An existing folder is not overwritten. A file and a parent folder are not renamed in the same batch.
            """),
        ("Names, pairs, and translations",
            """
            A new name cannot be empty, end with a space or a dot, contain \ / : * ? " < > |, or use a reserved device name such as CON or COM1. The limit is 255 characters.

            Character translations run before the numbered rules. One mapping per line: from=to, from>to, or from=>to. Lines that start with # or ; are comments.

            Rename pairs replace the whole new name and skip the rules. One pair per line, separated by =>, a tab, |, or a comma. The left side matches the file name or the full path, ignoring case.

            ID3 tags <title> <artist> <album> <track> <year> are expanded in text you type and in the finished name. Exif and ID3 are read only when those options are on.
            """),
        ("Actions",
            """
            Rename writes the preview for the selected rows only. Rows that are not selected keep their current name and are left alone. You can turn the confirmation and the last-chance warning on or off. Undo asks for confirmation, then puts the last batch back. Save undo script writes a batch file of REN and MOVE commands. Copies are undone by deleting the copy. Overwritten files are kept under UndoBackup beside the program when logging a backup was possible.

            Change attributes sets or clears Read-only, Archive, System, and Hidden. Change timestamps can use the current time, another stamp on the file, a taken date, a fixed date, or a day/hour/minute/second offset. Created is written before modified.

            Select all, deselect, invert, and select names from the clipboard work on the list. Double-click a folder to open it here; the address bar changes with it. Double-click a file to open it in the program Windows uses for that type. Drag a rectangle across the rows to select every row it crosses. Hold Ctrl to add that rectangle to the current selection. Drag the bar above the list to give the list more or less room. It stops when one and a half group rows remain, and when the list is down to five rows. Jump finds the next name that contains the text. Random sort shuffles the list. Hold Alt and drag a row when you want numbering to follow a custom order.
            """),
        ("Favourites and the command line",
            """
            A favourite is a text file of the current rules. Samples are installed beside the program in a Samples folder. Loading a favourite starts from a blank rule set and then applies the keys that file contains.

            Auto-save on exit updates the last favourite you saved. Store pathnames controls whether the new-location path is written into that file.

            Pass a folder path to open it at startup. A normal start leaves the address bar and the file list empty. /RESET deletes BatchAutoRename.ini and starts from the default rules.
            """),
    ];

    public static IReadOnlyList<string> Tips { get; } =
    [
        "The new name is shown before anything is renamed. Invalid names stay in red and are skipped.",
        "Drag a rectangle across the file list to select those rows. Numbering follows that selection, in list order.",
        "Turn a group off when you want to keep its text but ignore it for this run.",
        "A favourite stores rules. It does not rename anything until you press Rename.",
        "Use Copy, not move, when the new location should receive a copy and the originals should stay.",
        "New created, modified, and accessed dates come from Change timestamps in this session. Refresh the list if you want the file's saved dates instead.",
        "Prevent duplicates adds (2), (3), and so on when two results would land on the same name.",
        "The program keeps BatchAutoRename.ini next to the program file. /RESET deletes that file.",
    ];
}
