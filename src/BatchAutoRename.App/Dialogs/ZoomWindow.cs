using System.Windows;
using System.Windows.Controls;

namespace BatchAutoRename;

public sealed class ZoomWindow : Window
{
    private readonly Slider _slider;
    private readonly TextBlock _label;

    public ZoomWindow(double size)
    {
        DialogChrome.Prepare(this, "List text size", 360, 150);
        var stack = new StackPanel { Margin = new Thickness(16) };
        _label = new TextBlock { Margin = new Thickness(0, 0, 0, 8) };
        _slider = new Slider { Minimum = 11, Maximum = 28, Value = size, TickFrequency = 1, IsSnapToTickEnabled = true };
        _slider.ValueChanged += (_, _) => ShowValue();
        var close = new Button { Content = "Close", Width = 88, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true, IsCancel = true };
        close.Click += (_, _) => Close();
        stack.Children.Add(_label);
        stack.Children.Add(_slider);
        stack.Children.Add(close);
        Content = stack;
        ShowValue();
    }

    public double FontSizeValue => _slider.Value;

    private void ShowValue() => _label.Text = "Size " + _slider.Value.ToString("0", CultureInfo.InvariantCulture);
}
