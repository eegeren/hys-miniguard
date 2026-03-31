using HysBackend.Models;
using HysBackend.Models.ViewModels;

namespace HysBackend.Services;

public sealed class MiniGuardAdminService
{
    private readonly MiniGuardStoreService _storeService;

    public MiniGuardAdminService(MiniGuardStoreService storeService)
    {
        _storeService = storeService;
    }

    public async Task<DeviceMonitorViewModel> BuildMonitorViewModelAsync(string? search, string? status, string? recentFilter, string? eventResult)
    {
        List<Device> devices = await _storeService.GetDevicesAsync();
        List<SecurityEvent> events = await _storeService.GetRecentEventsAsync();
        DateTime today = DateTime.UtcNow.Date;
        DateTime? threshold = recentFilter switch
        {
            "24h" => DateTime.UtcNow.AddHours(-24),
            "7d" => DateTime.UtcNow.AddDays(-7),
            _ => null
        };

        IEnumerable<Device> filteredDevices = devices;
        if (!string.IsNullOrWhiteSpace(search))
        {
            filteredDevices = filteredDevices.Where(x =>
                x.DeviceName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.Hostname.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.StoreName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.Location.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            filteredDevices = filteredDevices.Where(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase));
        }

        if (threshold.HasValue)
        {
            filteredDevices = filteredDevices.Where(x => x.LastSeenAt.HasValue && x.LastSeenAt.Value.ToUniversalTime() >= threshold.Value);
            events = events.Where(x => x.DetectedAt.ToUniversalTime() >= threshold.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(eventResult) && !string.Equals(eventResult, "All", StringComparison.OrdinalIgnoreCase))
        {
            HashSet<string> matchingDeviceIds = events
                .Where(x => string.Equals(x.ResultStatus, eventResult, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.DeviceId)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            filteredDevices = filteredDevices.Where(x => matchingDeviceIds.Contains(x.Id));
        }

        return new DeviceMonitorViewModel
        {
            TotalDevices = devices.Count,
            OnlineDevices = devices.Count(x => x.Status == "Online"),
            OfflineDevices = devices.Count(x => x.Status == "Offline"),
            TotalThreatEventsToday = events.Count(x => x.DetectedAt.ToUniversalTime() >= today && x.ResultStatus.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase)),
            QuarantinedFilesToday = events.Count(x => x.DetectedAt.ToUniversalTime() >= today && x.ResultStatus.Contains("Quarantined", StringComparison.OrdinalIgnoreCase)),
            Search = search ?? string.Empty,
            StatusFilter = string.IsNullOrWhiteSpace(status) ? "All" : status,
            RecentFilter = string.IsNullOrWhiteSpace(recentFilter) ? "All" : recentFilter,
            EventResultFilter = string.IsNullOrWhiteSpace(eventResult) ? "All" : eventResult,
            Devices = filteredDevices.ToList()
        };
    }

    public async Task<DeviceDetailsViewModel?> BuildDeviceDetailsViewModelAsync(string deviceId)
    {
        Device? device = await _storeService.GetDeviceAsync(deviceId);
        if (device is null)
        {
            return null;
        }

        List<SecurityEvent> events = await _storeService.GetEventsByDeviceAsync(deviceId);
        return new DeviceDetailsViewModel
        {
            Device = device,
            RecentEvents = events.Take(20).ToList(),
            LastCriticalEvent = events.FirstOrDefault(x => x.Severity == "Critical"),
            QuarantineCount = events.Count(x => x.ResultStatus.Contains("Quarantined", StringComparison.OrdinalIgnoreCase)),
            ThreatCountToday = events.Count(x => x.DetectedAt.ToUniversalTime() >= DateTime.UtcNow.Date && x.ResultStatus.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase))
        };
    }
}
