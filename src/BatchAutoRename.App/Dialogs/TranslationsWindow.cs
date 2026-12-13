using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class TranslationsWindow : Window
{
    private readonly TextBox _text;

    public TranslationsWindow(string current)
    {
        DialogChrome.Prepare(this, "Character translations", 520, 420, resizable: true);
        var dock = new DockPanel { Margin = new Thickness(12) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(buttons, Dock.Bottom);
        var ok = new Button { Content = "OK", Width = 88, Margin = new Thickness(0, 10, 8, 0), IsDefault = true };
        var cancel = new Button { Content = "Cancel", Width = 88, Margin = new Thickness(0, 10, 0, 0), IsCancel = true };
        ok.Click += (_, _) => DialogResult = true;
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        _text = new TextBox
        {
            Text = current,
            AcceptsReturn = true,
            AcceptsTab = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
        };
        var note = new TextBlock
        {
            Text = "One mapping per line: from=to, from>to, or from=>to. Lines starting with # or ; are skipped.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8),
        };
        DockPanel.SetDock(note, Dock.Top);
        dock.Children.Add(buttons);
        dock.Children.Add(note);
        dock.Children.Add(_text);
        Content = dock;
    }

    public string Translations => _text.Text;
}
