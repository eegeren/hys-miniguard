using MiniGuard.Utils;

namespace MiniGuard.Services;

public sealed class QuarantineService
{
    private readonly string _quarantineDirectory;

    public QuarantineService()
    {
        _quarantineDirectory = AppPaths.QuarantineDirectory;
        Directory.CreateDirectory(_quarantineDirectory);
    }

    public string QuarantineFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path is required.", nameof(filePath));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("File not found.", filePath);
        }

        string fileName = Path.GetFileNameWithoutExtension(filePath);
        string extension = Path.GetExtension(filePath);
        string safeName = $"{DateTime.Now:yyyyMMdd_HHmmssfff}_{fileName}{extension}";
        string destinationPath = Path.Combine(_quarantineDirectory, safeName);

        File.Move(filePath, destinationPath);
        return destinationPath;
    }

    public string QuarantineDirectory => _quarantineDirectory;
}
