using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class HelpWindow : Window
{
    public HelpWindow()
    {
        DialogChrome.Prepare(this, "BatchAutoRename help", 760, 520, resizable: true);
        var topics = new ListBox { Width = 220, Margin = new Thickness(12) };
        var body = new TextBox
        {
            Margin = new Thickness(0, 12, 12, 12),
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            BorderThickness = new Thickness(0),
            Background = System.Windows.Media.Brushes.Transparent,
        };
        foreach (var topic in HelpTopics.Topics)
        {
            topics.Items.Add(topic.Title);
        }

        topics.SelectionChanged += (_, _) =>
        {
            var index = topics.SelectedIndex;
            body.Text = index >= 0 && index < HelpTopics.Topics.Count ? HelpTopics.Topics[index].Body : "";
        };
        topics.SelectedIndex = 0;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(topics);
        Grid.SetColumn(body, 1);
        grid.Children.Add(body);
        Content = grid;
    }
}
