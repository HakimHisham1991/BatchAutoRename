using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BatchAutoRename;

public sealed class AboutWindow : Window
{
    private const string License = """
        MIT License

        Copyright (c) 2026 Abdul Hakim Mohd Hisham

        Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

        The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

        THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
        """;

    public AboutWindow()
    {
        DialogChrome.Prepare(this, "About BatchAutoRename", 520, 560, resizable: true);
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = version is null
            ? ""
            : version.Revision > 0 ? version.ToString() : version.ToString(3);
        var root = new DockPanel { Margin = new Thickness(20) };
        var close = new Button
        {
            Content = "Close",
            Width = 88,
            Margin = new Thickness(0, 12, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
            IsDefault = true,
            IsCancel = true,
        };
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Bottom);
        root.Children.Add(close);

        var header = new StackPanel();
        header.Children.Add(new TextBlock
        {
            Text = "BatchAutoRename",
            FontSize = 22,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        header.Children.Add(new TextBlock { Text = "Version " + versionText });
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        root.Children.Add(new TextBox
        {
            Text = License,
            IsReadOnly = true,
            IsReadOnlyCaretVisible = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            BorderBrush = new SolidColorBrush(Color.FromRgb(213, 218, 223)),
            Padding = new Thickness(8),
            Margin = new Thickness(0, 16, 0, 0),
            FontSize = 12,
        });
        Content = root;
    }
}
