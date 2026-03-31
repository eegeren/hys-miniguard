namespace MiniGuard.Models;

public sealed class ScanResult
{
    public string FileName { get; init; } = string.Empty;
    public string FullPath { get; init; } = string.Empty;
    public string Extension { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long SizeBytes { get; init; }
    public string Source { get; init; } = string.Empty;
    public DateTime DetectedAt { get; init; }
    public string Severity { get; init; } = "Info";
}
