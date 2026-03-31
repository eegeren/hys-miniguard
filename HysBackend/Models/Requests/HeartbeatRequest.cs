using System.ComponentModel.DataAnnotations;

namespace HysBackend.Models.Requests;

public sealed class HeartbeatRequest
{
    [Required]
    public string DeviceId { get; set; } = string.Empty;

    [Required]
    public string DeviceName { get; set; } = string.Empty;

    public string IpAddress { get; set; } = string.Empty;

    [Required]
    public string AppVersion { get; set; } = string.Empty;

    public int WatchedFolderCount { get; set; }

    public bool AutoQuarantineEnabled { get; set; }

    public DateTime Timestamp { get; set; }
}
