using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class JumpWindow : Window
{
    private readonly TextBox _text;

    public JumpWindow(string current)
    {
        DialogChrome.Prepare(this, "Jump to a name", 420, 150);
        var stack = new StackPanel { Margin = new Thickness(16) };
        stack.Children.Add(new TextBlock { Text = "Find the next name that contains:", Margin = new Thickness(0, 0, 0, 6) });
        _text = new TextBox { Text = current };
        stack.Children.Add(_text);
        var find = new Button { Content = "Find", Width = 88, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        find.Click += (_, _) => DialogResult = true;
        stack.Children.Add(find);
        Content = stack;
        Loaded += (_, _) => _text.Focus();
    }

    public string Query => _text.Text;
}
