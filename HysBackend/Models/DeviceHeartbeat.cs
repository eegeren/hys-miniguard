namespace HysBackend.Models;

public sealed class DeviceHeartbeat
{
    public string Id { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public double? CpuUsage { get; set; }
    public double? MemoryUsage { get; set; }
    public int WatchedFolderCount { get; set; }
    public DateTime LastHeartbeatAt { get; set; }
}
