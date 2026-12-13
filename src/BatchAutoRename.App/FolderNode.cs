using System.Collections.ObjectModel;

namespace BatchAutoRename;

public sealed class FolderNode
{
    public FolderNode(string name, string fullPath, bool placeholder = false)
    {
        Name = name;
        FullPath = fullPath;
        IsPlaceholder = placeholder;
        if (!placeholder)
        {
            Children.Add(new FolderNode("", "", placeholder: true));
        }
    }

    public string Name { get; }
    public string FullPath { get; }
    public bool IsPlaceholder { get; }
    public bool Loaded { get; set; }
    public ObservableCollection<FolderNode> Children { get; } = [];
}
