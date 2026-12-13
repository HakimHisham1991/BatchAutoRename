using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class DebugWindow : Window
{
    public DebugWindow(string text)
    {
        DialogChrome.Prepare(this, "Name generation", 640, 480, resizable: true);
        Content = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            Margin = new Thickness(12),
        };
    }
}
