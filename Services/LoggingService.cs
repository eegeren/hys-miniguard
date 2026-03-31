using MiniGuard.Models;
using MiniGuard.Utils;
using System.Text;
using System.Text.Json;

namespace MiniGuard.Services;

public sealed class LoggingService
{
    private readonly string _logsDirectory;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public LoggingService()
    {
        _logsDirectory = AppPaths.LogsDirectory;
        Directory.CreateDirectory(_logsDirectory);
    }

    public Task LogScanResultAsync(string eventType, ScanResult result, CancellationToken cancellationToken = default)
    {
        return LogAsync("Scanner", eventType, new
        {
            result.Source,
            result.Status,
            result.Severity,
            result.FullPath,
            result.Sha256,
            result.DetectedAt
        }, cancellationToken);
    }

    public Task LogQuarantineAsync(string source, string originalPath, string quarantinePath, string hash, CancellationToken cancellationToken = default)
    {
        return LogAsync("Quarantine", "FileQuarantined", new
        {
            source,
            originalPath,
            quarantinePath,
            hash
        }, cancellationToken);
    }

    public Task LogErrorAsync(string category, string eventType, string filePath, string message, CancellationToken cancellationToken = default)
    {
        return LogAsync(category, eventType, new
        {
            filePath,
            message
        }, cancellationToken);
    }

    public Task LogErrorAsync(string eventType, string filePath, string message, CancellationToken cancellationToken = default)
    {
        return LogErrorAsync("General", eventType, filePath, message, cancellationToken);
    }

    public async Task LogAsync(string category, string eventType, object payload, CancellationToken cancellationToken = default)
    {
        string filePath = Path.Combine(_logsDirectory, $"{DateTime.Now:yyyy-MM-dd}.log");
        string line = JsonSerializer.Serialize(new
        {
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            category,
            eventType,
            payload
        }, JsonOptions) + Environment.NewLine;

        await _writeLock.WaitAsync(cancellationToken);

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(line);
            await using var stream = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite, 4096, useAsync: true);
            await stream.WriteAsync(bytes, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }
}
