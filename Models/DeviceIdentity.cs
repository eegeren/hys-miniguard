namespace MiniGuard.Models;

public sealed class DeviceIdentity
{
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceKey { get; set; } = string.Empty;
    public string DeviceName { get; set; } = Environment.MachineName;
    public string StoreName { get; set; } = "HYS Main Store";
    public string Location { get; set; } = Environment.MachineName;
    public string BackendBaseUrl { get; set; } = "http://localhost:5055";
    public DateTime RegisteredAt { get; set; }
}
