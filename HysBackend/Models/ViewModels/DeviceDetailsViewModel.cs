using HysBackend.Models;

namespace HysBackend.Models.ViewModels;

public sealed class DeviceDetailsViewModel
{
    public Device Device { get; set; } = new();
    public List<SecurityEvent> RecentEvents { get; set; } = new();
    public SecurityEvent? LastCriticalEvent { get; set; }
    public int QuarantineCount { get; set; }
    public int ThreatCountToday { get; set; }
}
