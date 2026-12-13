using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BatchAutoRename;

public sealed class ColourWindow : Window
{
    private readonly Slider _red;
    private readonly Slider _green;
    private readonly Slider _blue;
    private readonly Rectangle _sample;

    public ColourWindow(string title, int colorRef)
    {
        DialogChrome.Prepare(this, title, 380, 240);
        var color = DialogChrome.FromColorRef(colorRef);
        var stack = new StackPanel { Margin = new Thickness(16) };
        _red = Channel("Red", color.R, stack);
        _green = Channel("Green", color.G, stack);
        _blue = Channel("Blue", color.B, stack);
        _sample = new Rectangle { Height = 28, Margin = new Thickness(0, 8, 0, 0) };
        stack.Children.Add(_sample);
        var ok = new Button { Content = "OK", Width = 88, Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        ok.Click += (_, _) => DialogResult = true;
        stack.Children.Add(ok);
        Content = stack;
        Paint();
    }

    public int ColorRef => DialogChrome.ToColorRef(Color.FromRgb((byte)_red.Value, (byte)_green.Value, (byte)_blue.Value));

    private Slider Channel(string name, byte value, Panel parent)
    {
        parent.Children.Add(new TextBlock { Text = name, Margin = new Thickness(0, 4, 0, 0) });
        var slider = new Slider { Minimum = 0, Maximum = 255, Value = value, TickFrequency = 1, IsSnapToTickEnabled = true };
        slider.ValueChanged += (_, _) => Paint();
        parent.Children.Add(slider);
        return slider;
    }

    private void Paint()
    {
        if (_sample is null)
        {
            return;
        }

        _sample.Fill = new SolidColorBrush(Color.FromRgb((byte)_red.Value, (byte)_green.Value, (byte)_blue.Value));
    }
}
