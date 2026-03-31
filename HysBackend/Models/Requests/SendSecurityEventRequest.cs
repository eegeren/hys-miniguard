using System.ComponentModel.DataAnnotations;

namespace HysBackend.Models.Requests;

public sealed class SendSecurityEventRequest
{
    [Required]
    public string DeviceId { get; set; } = string.Empty;

    [Required]
    public string EventType { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string FullPath { get; set; } = string.Empty;

    public string Sha256 { get; set; } = string.Empty;

    [Required]
    public string ResultStatus { get; set; } = string.Empty;

    public string Source { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public string Severity { get; set; } = "Info";

    public DateTime DetectedAt { get; set; }
}
