using System.Windows;
using System.Windows.Media;

namespace BatchAutoRename;

public static class DialogChrome
{
    public static void Prepare(Window window, string title, double width, double height, bool resizable = false)
    {
        window.Title = title;
        window.Width = width;
        window.Height = height;
        window.MinWidth = Math.Min(420, width);
        window.MinHeight = Math.Min(240, height);
        window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        window.ResizeMode = resizable ? ResizeMode.CanResize : ResizeMode.NoResize;
        window.Background = new SolidColorBrush(Color.FromRgb(246, 248, 250));
        window.FontFamily = new FontFamily("Segoe UI");
        window.FontSize = 13;
        window.ShowInTaskbar = false;
    }

    public static Color FromColorRef(int colorRef)
    {
        return Color.FromRgb((byte)(colorRef & 0xFF), (byte)((colorRef >> 8) & 0xFF), (byte)((colorRef >> 16) & 0xFF));
    }

    public static int ToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);
}
