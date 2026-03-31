using HysBackend.Models;

namespace HysBackend.Services;

public sealed class NetworkStatusService
{
    public object CreateHeartbeatResponse() => new
    {
        ok = true,
        serverTime = DateTime.UtcNow
    };

    public object CreateDeviceListResponse(IEnumerable<Device> devices) => devices.Select(device => new
    {
        id = device.Id,
        deviceKey = device.DeviceKey,
        deviceName = device.DeviceName,
        hostname = device.Hostname,
        storeName = device.StoreName,
        location = device.Location,
        ipAddress = device.IpAddress,
        operatingSystem = device.OperatingSystem,
        appVersion = device.AppVersion,
        lastSeenAt = device.LastSeenAt,
        status = device.Status,
        autoQuarantineEnabled = device.AutoQuarantineEnabled,
        createdAt = device.CreatedAt,
        updatedAt = device.UpdatedAt,
        watchedFolderCount = device.WatchedFolderCount,
        lastHeartbeatAt = device.LastHeartbeatAt
    });
}
