namespace BatchAutoRename;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "BatchAutoRename", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
        foreach (var arg in e.Args)
        {
            if (arg.Equals("/RESET", StringComparison.OrdinalIgnoreCase)
                || arg.Equals("-RESET", StringComparison.OrdinalIgnoreCase))
            {
                UserSettings.Reset(UserSettings.SettingsPath);
            }
        }

        string? folder = null;
        foreach (var arg in e.Args)
        {
            if (arg.StartsWith('/') || arg.StartsWith('-'))
            {
                continue;
            }

            if (Directory.Exists(arg))
            {
                folder = Path.GetFullPath(arg);
                break;
            }
        }

        var window = new MainWindow(folder);
        MainWindow = window;
        window.Show();
    }
}
