using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class AttributesWindow : Window
{
    private readonly ComboBox _readOnly;
    private readonly ComboBox _archive;
    private readonly ComboBox _system;
    private readonly ComboBox _hidden;

    public AttributesWindow()
    {
        DialogChrome.Prepare(this, "Change attributes", 380, 260);
        var stack = new StackPanel { Margin = new Thickness(16) };
        _readOnly = Choice(stack, "Read-only");
        _archive = Choice(stack, "Archive");
        _system = Choice(stack, "System");
        _hidden = Choice(stack, "Hidden");
        var ok = new Button { Content = "Apply", Width = 88, Margin = new Thickness(0, 16, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        ok.Click += (_, _) => DialogResult = true;
        stack.Children.Add(ok);
        Content = stack;
    }

    public AttributeChoice ReadOnlyChoice => Pick(_readOnly);
    public AttributeChoice ArchiveChoice => Pick(_archive);
    public AttributeChoice SystemChoice => Pick(_system);
    public AttributeChoice HiddenChoice => Pick(_hidden);

    private static ComboBox Choice(Panel parent, string label)
    {
        parent.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 6, 0, 2) });
        var box = new ComboBox { ItemsSource = new[] { "No change", "Clear", "Set" }, SelectedIndex = 0 };
        parent.Children.Add(box);
        return box;
    }

    private static AttributeChoice Pick(ComboBox box) => (AttributeChoice)Math.Max(0, box.SelectedIndex);
}
