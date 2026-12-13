using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class TimestampsWindow : Window
{
    private static readonly string[] Choices =
    [
        "No change", "Current time", "Created", "Modified", "Accessed", "Taken", "Fixed date", "Add or subtract",
    ];

    private readonly ComboBox _created;
    private readonly ComboBox _modified;
    private readonly ComboBox _accessed;
    private readonly TextBox _createdFixed;
    private readonly TextBox _modifiedFixed;
    private readonly TextBox _accessedFixed;
    private readonly TextBox _createdDelta;
    private readonly TextBox _modifiedDelta;
    private readonly TextBox _accessedDelta;

    public TimestampsWindow()
    {
        DialogChrome.Prepare(this, "Change timestamps", 560, 390, resizable: true);
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var grid = new Grid { Margin = new Thickness(16) };
        for (var i = 0; i < 5; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        Header(grid, 1, "Choice");
        Header(grid, 2, "Fixed date");
        Header(grid, 3, "Delta  d:h:m:s");
        _created = Row(grid, 1, "Created", now, out _createdFixed, out _createdDelta);
        _modified = Row(grid, 2, "Modified", now, out _modifiedFixed, out _modifiedDelta);
        _accessed = Row(grid, 3, "Accessed", now, out _accessedFixed, out _accessedDelta);
        var ok = new Button { Content = "Apply", Width = 88, Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        ok.Click += (_, _) =>
        {
            if (TryBuild() is null)
            {
                MessageBox.Show(this, "Use a fixed date like 2024-03-05 06:07:08 and a delta like 1:0:0:0 or -1:2:0:0.", "Change timestamps");
                return;
            }

            DialogResult = true;
        };
        Grid.SetRow(ok, 4);
        Grid.SetColumnSpan(ok, 4);
        grid.Children.Add(ok);
        Content = grid;
    }

    public TimestampRequest? Build() => TryBuild();

    private TimestampRequest? TryBuild()
    {
        if (!Fixed(_created, _createdFixed, out var createdFixed) || !Delta(_createdDelta, out var createdDelta))
        {
            return null;
        }

        if (!Fixed(_modified, _modifiedFixed, out var modifiedFixed) || !Delta(_modifiedDelta, out var modifiedDelta))
        {
            return null;
        }

        if (!Fixed(_accessed, _accessedFixed, out var accessedFixed) || !Delta(_accessedDelta, out var accessedDelta))
        {
            return null;
        }

        return new TimestampRequest
        {
            Created = (TimestampChoice)_created.SelectedIndex,
            Modified = (TimestampChoice)_modified.SelectedIndex,
            Accessed = (TimestampChoice)_accessed.SelectedIndex,
            CreatedFixed = createdFixed,
            ModifiedFixed = modifiedFixed,
            AccessedFixed = accessedFixed,
            CreatedDelta = createdDelta,
            ModifiedDelta = modifiedDelta,
            AccessedDelta = accessedDelta,
        };
    }

    private static bool Fixed(ComboBox choice, TextBox box, out DateTime value)
    {
        value = DateTime.Now;
        if ((TimestampChoice)choice.SelectedIndex != TimestampChoice.Fixed)
        {
            return true;
        }

        return DateTime.TryParse(box.Text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value)
            || DateTime.TryParse(box.Text.Trim(), out value);
    }

    private static bool Delta(TextBox box, out TimeSpan value)
    {
        value = TimeSpan.Zero;
        var text = box.Text.Trim();
        if (text.Length == 0)
        {
            return true;
        }

        var sign = 1;
        if (text.StartsWith('-'))
        {
            sign = -1;
            text = text[1..];
        }
        else if (text.StartsWith('+'))
        {
            text = text[1..];
        }

        var parts = text.Split(':');
        if (parts.Length != 4
            || !int.TryParse(parts[0], out var days)
            || !int.TryParse(parts[1], out var hours)
            || !int.TryParse(parts[2], out var minutes)
            || !int.TryParse(parts[3], out var seconds))
        {
            return false;
        }

        value = new TimeSpan(sign * days, sign * hours, sign * minutes, sign * seconds);
        return true;
    }

    private static void Header(Grid grid, int column, string text)
    {
        var block = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 0, 0, 6) };
        Grid.SetColumn(block, column);
        grid.Children.Add(block);
    }

    private static ComboBox Row(Grid grid, int row, string label, string now, out TextBox fixedBox, out TextBox deltaBox)
    {
        var name = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        var choice = new ComboBox { ItemsSource = Choices, SelectedIndex = 0, Margin = new Thickness(6, 4, 0, 0) };
        fixedBox = new TextBox { Text = now, Margin = new Thickness(6, 4, 0, 0) };
        deltaBox = new TextBox { Text = "0:0:0:0", Margin = new Thickness(6, 4, 0, 0) };
        Grid.SetRow(name, row);
        Grid.SetRow(choice, row);
        Grid.SetColumn(choice, 1);
        Grid.SetRow(fixedBox, row);
        Grid.SetColumn(fixedBox, 2);
        Grid.SetRow(deltaBox, row);
        Grid.SetColumn(deltaBox, 3);
        grid.Children.Add(name);
        grid.Children.Add(choice);
        grid.Children.Add(fixedBox);
        grid.Children.Add(deltaBox);
        return choice;
    }
}
