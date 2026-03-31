using MiniGuard.Models;
using MiniGuard.Utils;
using System.Collections.Concurrent;

namespace MiniGuard.Services;

public sealed class ScannerService
{
    private readonly HashService _hashService;
    private readonly VirusTotalService _virusTotalService;
    private readonly QuarantineService _quarantineService;
    private readonly LoggingService _loggingService;
    private readonly ConcurrentDictionary<string, CachedScanResult> _recentScanCache = new(StringComparer.OrdinalIgnoreCase);

    public ScannerService(
        HashService hashService,
        VirusTotalService virusTotalService,
        QuarantineService quarantineService,
        LoggingService loggingService)
    {
        _hashService = hashService;
        _virusTotalService = virusTotalService;
        _quarantineService = quarantineService;
        _loggingService = loggingService;
    }

    public async Task<List<ScanResult>> ScanDirectoryAsync(
        string directoryPath,
        bool recursive,
        string source = "Manual",
        bool autoQuarantineMalicious = false,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ScanResult>();

        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            return results;
        }

        foreach (string filePath in EnumerateFilesSafe(directoryPath, recursive))
        {
            cancellationToken.ThrowIfCancellationRequested();

            ScanResult? result = await ScanSingleFileAsync(
                filePath,
                source,
                autoQuarantineMalicious,
                delayBeforeRead: source == "Agent",
                cancellationToken: cancellationToken);

            if (result is not null)
            {
                results.Add(result);
            }
        }

        return results;
    }

    public async Task<ScanResult?> ScanSingleFileAsync(
        string filePath,
        string source,
        bool autoQuarantineMalicious,
        bool delayBeforeRead = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return null;
        }

        string extension = Path.GetExtension(filePath);
        if (!FileRules.SuspiciousExtensions.Contains(extension))
        {
            return null;
        }

        if (delayBeforeRead)
        {
            await Task.Delay(900, cancellationToken);
        }

        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            FileInfo fileInfo = new(filePath);
            string cacheKey = CreateScanCacheKey(fileInfo);

            if (_recentScanCache.TryGetValue(cacheKey, out CachedScanResult? cached) &&
                DateTime.UtcNow - cached.CachedAtUtc < TimeSpan.FromMinutes(2))
            {
                return CloneResult(cached.Result, source);
            }

            if (!await WaitUntilReadableAsync(filePath, cancellationToken))
            {
                ScanResult unreadableResult = CreateResult(fileInfo, extension, string.Empty, "Unreadable", source, filePath);
                await _loggingService.LogScanResultAsync("ScanError", unreadableResult, cancellationToken);
                return unreadableResult;
            }

            string sha256 = _hashService.ComputeSha256(filePath);
            string status = await _virusTotalService.GetFileStatusAsync(sha256, cancellationToken);
            ScanResult result = CreateResult(fileInfo, extension, sha256, status, source, filePath);

            if (autoQuarantineMalicious && status == "VIRUS")
            {
                string quarantinePath = _quarantineService.QuarantineFile(filePath);
                result = result.WithQuarantine(quarantinePath, "VIRUS - Quarantined");
                await _loggingService.LogQuarantineAsync(source, filePath, quarantinePath, sha256, cancellationToken);
            }

            _recentScanCache[cacheKey] = new CachedScanResult(result, DateTime.UtcNow);
            await _loggingService.LogScanResultAsync("Scan", result, cancellationToken);
            return result;
        }
        catch (UnauthorizedAccessException ex)
        {
            await _loggingService.LogErrorAsync("Scanner", "ScanError", filePath, ex.Message, cancellationToken);
            return CreateErrorResult(filePath, extension, "Unreadable", source);
        }
        catch (IOException ex)
        {
            await _loggingService.LogErrorAsync("Scanner", "ScanError", filePath, ex.Message, cancellationToken);
            return CreateErrorResult(filePath, extension, "Unreadable", source);
        }
        catch (Exception ex)
        {
            await _loggingService.LogErrorAsync("Scanner", "ScanError", filePath, ex.Message, cancellationToken);
            return CreateErrorResult(filePath, extension, "Unknown", source);
        }
    }

    private static ScanResult CreateResult(FileInfo fileInfo, string extension, string sha256, string status, string source, string filePath)
    {
        return new ScanResult
        {
            FileName = fileInfo.Name,
            FullPath = filePath,
            Extension = extension,
            Sha256 = sha256,
            Status = status,
            SizeBytes = fileInfo.Exists ? fileInfo.Length : 0,
            Source = source,
            DetectedAt = DateTime.Now,
            Severity = DetermineSeverity(status)
        };
    }

    private static ScanResult CreateErrorResult(string filePath, string extension, string status, string source)
    {
        return new ScanResult
        {
            FileName = Path.GetFileName(filePath),
            FullPath = filePath,
            Extension = extension,
            Sha256 = string.Empty,
            Status = status,
            SizeBytes = 0,
            Source = source,
            DetectedAt = DateTime.Now,
            Severity = DetermineSeverity(status)
        };
    }

    private static async Task<bool> WaitUntilReadableAsync(string filePath, CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 8; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                if (stream.Length >= 0)
                {
                    return true;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }

            await Task.Delay(300, cancellationToken);
        }

        return false;
    }

    private static IEnumerable<string> EnumerateFilesSafe(string directoryPath, bool recursive)
    {
        var pending = new Stack<string>();
        pending.Push(directoryPath);

        while (pending.Count > 0)
        {
            string currentDirectory = pending.Pop();

            IEnumerable<string> filesInDirectory = Array.Empty<string>();
            try
            {
                filesInDirectory = Directory.EnumerateFiles(currentDirectory);
            }
            catch
            {
            }

            foreach (string filePath in filesInDirectory)
            {
                yield return filePath;
            }

            if (!recursive)
            {
                continue;
            }

            IEnumerable<string> childDirectories = Array.Empty<string>();
            try
            {
                childDirectories = Directory.EnumerateDirectories(currentDirectory);
            }
            catch
            {
            }

            foreach (string childDirectory in childDirectories)
            {
                pending.Push(childDirectory);
            }
        }
    }

    private static string CreateScanCacheKey(FileInfo fileInfo)
    {
        return $"{fileInfo.FullName}|{fileInfo.Length}|{fileInfo.LastWriteTimeUtc.Ticks}";
    }

    private static ScanResult CloneResult(ScanResult result, string source)
    {
        return new ScanResult
        {
            FileName = result.FileName,
            FullPath = result.FullPath,
            Extension = result.Extension,
            Sha256 = result.Sha256,
            Status = result.Status,
            SizeBytes = result.SizeBytes,
            Source = source,
            DetectedAt = DateTime.Now,
            Severity = result.Severity
        };
    }

    private static string DetermineSeverity(string status)
    {
        return status switch
        {
            "Clean" => "Info",
            "Unknown" => "Warning",
            "Unreadable" => "Warning",
            "RateLimited" => "Warning",
            _ when status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase) => "Critical",
            _ when status.Contains("Quarantined", StringComparison.OrdinalIgnoreCase) => "Critical",
            _ => "Info"
        };
    }

    private sealed record CachedScanResult(ScanResult Result, DateTime CachedAtUtc);
}

file static class ScanResultExtensions
{
    public static ScanResult WithQuarantine(this ScanResult result, string quarantinePath, string status)
    {
        return new ScanResult
        {
            FileName = Path.GetFileName(quarantinePath),
            FullPath = quarantinePath,
            Extension = Path.GetExtension(quarantinePath),
            Sha256 = result.Sha256,
            Status = status,
            SizeBytes = result.SizeBytes,
            Source = result.Source,
            DetectedAt = result.DetectedAt,
            Severity = "Critical"
        };
    }
}
