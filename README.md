**Current version:** 1.0.9

# BatchAutoRename

BatchAutoRename is an offline Windows desktop tool for renaming files and folders. You set the rules, check the new names, and then rename or copy the items you selected.

The portable build in `release` is a self-contained 64-bit program. It does not install a runtime, register a shell extension, or contact a network.

## Rename rules

Rules run in this order. An empty field does nothing, and each numbered group can be switched off.

1. Regular expression
2. Name: keep, remove, fixed text, or reverse
3. Plain text replace
4. Case, with exception words
5. Remove characters, words, a range, digits, symbols, accents, or a crop marker
6. Move or copy characters
7. Prefix, insert, suffix, and word spacing
8. Auto date, including Exif taken dates and timestamps assigned in this session
9. Parent folder name
10. Numbering of the selected rows, in list order
11. Extension
12. Which names are listed
13. A new folder, as a move or a copy

Character translations run before those rules. A rename-pair list can replace a whole new name. ID3 tags can be inserted with `<title>`, `<artist>`, `<album>`, `<track>`, and `<year>`.

## Run

Start `release\BatchAutoRename.exe`. Settings are stored in `BatchAutoRename.ini` beside that file.

- A normal start leaves the address bar and the file list empty. Pass a folder path to open that folder.
- Pass `/RESET` to delete the settings file and start from the default rules.
- Sample rule files are in `Samples` beside the program. Load one from File, Load favourite.

Undo restores the last batch. File, Save undo script writes a batch file you can run later. A log is optional and is written to `BatchAutoRename.log`.
