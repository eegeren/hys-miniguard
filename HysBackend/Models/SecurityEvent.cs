namespace HysBackend.Models;

public sealed class SecurityEvent
{
    public string Id { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public string ResultStatus { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Severity { get; set; } = "Info";
    public DateTime DetectedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
