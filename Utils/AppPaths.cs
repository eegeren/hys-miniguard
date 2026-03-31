namespace MiniGuard.Utils;

public static class AppPaths
{
    private static readonly string RootDirectory = EnsureDirectory(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiniGuard"));

    public static string ConfigDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Config"));

    public static string LogsDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Logs"));

    public static string QuarantineDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Quarantine"));

    public static string BackendDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Backend"));

    public static string EnsureDirectory(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
