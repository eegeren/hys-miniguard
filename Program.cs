namespace MiniGuard;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        bool startMinimized = Environment.GetCommandLineArgs()
            .Any(arg => string.Equals(arg, "--tray", StringComparison.OrdinalIgnoreCase));
        Application.Run(new MainForm(startMinimized));
    }
}
