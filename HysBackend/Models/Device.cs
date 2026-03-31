namespace HysBackend.Models;

public sealed class Device
{
    public string Id { get; set; } = string.Empty;
    public string DeviceKey { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string OperatingSystem { get; set; } = string.Empty;
    public string AppVersion { get; set; } = string.Empty;
    public DateTime? LastSeenAt { get; set; }
    public string Status { get; set; } = "Offline";
    public string LatestHeartbeatStatus { get; set; } = "Offline";
    public bool AutoQuarantineEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? LastHeartbeatAt { get; set; }
    public int WatchedFolderCount { get; set; }
}
