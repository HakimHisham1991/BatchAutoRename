using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class TipWindow : Window
{
    private readonly TextBlock _body;
    private readonly CheckBox _show;
    private int _index;

    public TipWindow(int index, bool showOnStartup)
    {
        DialogChrome.Prepare(this, "Tip", 480, 240);
        _index = index % Math.Max(1, HelpTopics.Tips.Count);
        var stack = new StackPanel { Margin = new Thickness(18) };
        _body = new TextBlock { TextWrapping = TextWrapping.Wrap, MinHeight = 72, FontSize = 15 };
        stack.Children.Add(_body);
        _show = new CheckBox { Content = "Show a tip when BatchAutoRename starts", IsChecked = showOnStartup, Margin = new Thickness(0, 16, 0, 0) };
        stack.Children.Add(_show);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var previous = new Button { Content = "Previous", Width = 88, Margin = new Thickness(0, 0, 8, 0) };
        var next = new Button { Content = "Next", Width = 88, Margin = new Thickness(0, 0, 8, 0) };
        var close = new Button { Content = "Close", Width = 88, IsCancel = true, IsDefault = true };
        previous.Click += (_, _) => Step(-1);
        next.Click += (_, _) => Step(1);
        close.Click += (_, _) => Close();
        buttons.Children.Add(previous);
        buttons.Children.Add(next);
        buttons.Children.Add(close);
        stack.Children.Add(buttons);
        Content = stack;
        ShowTip();
    }

    public int Index => _index;
    public bool ShowOnStartup => _show.IsChecked == true;

    private void Step(int delta)
    {
        var count = HelpTopics.Tips.Count;
        _index = ((_index + delta) % count + count) % count;
        ShowTip();
    }

    private void ShowTip()
    {
        _body.Text = HelpTopics.Tips[_index];
    }
}
