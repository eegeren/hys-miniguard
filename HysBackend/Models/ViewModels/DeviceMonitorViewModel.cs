using HysBackend.Models;

namespace HysBackend.Models.ViewModels;

public sealed class DeviceMonitorViewModel
{
    public int TotalDevices { get; set; }
    public int OnlineDevices { get; set; }
    public int OfflineDevices { get; set; }
    public int TotalThreatEventsToday { get; set; }
    public int QuarantinedFilesToday { get; set; }
    public string Search { get; set; } = string.Empty;
    public string StatusFilter { get; set; } = "All";
    public string RecentFilter { get; set; } = "All";
    public string EventResultFilter { get; set; } = "All";
    public List<Device> Devices { get; set; } = new();
}
