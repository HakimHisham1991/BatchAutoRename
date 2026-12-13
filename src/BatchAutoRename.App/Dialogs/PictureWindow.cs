using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace BatchAutoRename;

public sealed class PictureWindow : Window
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff",
    };

    private readonly Image _image;
    private readonly TextBlock _caption;

    public PictureWindow()
    {
        DialogChrome.Prepare(this, "Picture", 520, 460, resizable: true);
        var dock = new DockPanel();
        _caption = new TextBlock { Margin = new Thickness(10, 8, 10, 8), TextWrapping = TextWrapping.Wrap };
        DockPanel.SetDock(_caption, Dock.Bottom);
        _image = new Image { Margin = new Thickness(10, 10, 10, 0), Stretch = System.Windows.Media.Stretch.Uniform };
        dock.Children.Add(_caption);
        dock.Children.Add(_image);
        Content = dock;
    }

    public void ShowFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            _image.Source = null;
            _caption.Text = "Select a picture.";
            return;
        }

        var extension = Path.GetExtension(path);
        if (!Extensions.Contains(extension))
        {
            _image.Source = null;
            _caption.Text = Path.GetFileName(path) + " is not a picture this viewer opens.";
            return;
        }

        try
        {
            var bytes = File.ReadAllBytes(path);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(bytes);
            image.DecodePixelWidth = 900;
            image.EndInit();
            image.Freeze();
            _image.Source = image;
            _caption.Text = Path.GetFileName(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _image.Source = null;
            _caption.Text = ex.Message;
        }
    }
}
