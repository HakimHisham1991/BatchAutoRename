using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class AboutWindow : Window
{
    public AboutWindow()
    {
        DialogChrome.Prepare(this, "About BatchAutoRename", 440, 240);
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = version is null
            ? ""
            : version.Revision > 0 ? version.ToString() : version.ToString(3);
        var stack = new StackPanel { Margin = new Thickness(20) };
        stack.Children.Add(new TextBlock
        {
            Text = "BatchAutoRename",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        stack.Children.Add(new TextBlock { Text = "Version " + versionText, Margin = new Thickness(0, 0, 0, 12) });
        stack.Children.Add(new TextBlock
        {
            Text = "Renames files and folders on this computer from one list. Settings stay beside the program. Nothing is sent over the network.",
            TextWrapping = TextWrapping.Wrap,
        });
        var close = new Button { Content = "Close", Width = 88, Margin = new Thickness(0, 18, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true, IsCancel = true };
        close.Click += (_, _) => Close();
        stack.Children.Add(close);
        Content = stack;
    }
}
