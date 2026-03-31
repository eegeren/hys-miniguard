using HysBackend.Models;
using HysBackend.Models.Requests;
using HysBackend.Models.Responses;
using System.Text.Json;

namespace HysBackend.Services;

public sealed class MiniGuardStoreService
{
    private readonly string _dataDirectory;
    private readonly string _dataFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public MiniGuardStoreService()
    {
        _dataDirectory = Path.Combine(BackendPaths.DataDirectory, "App_Data");
        _dataFilePath = Path.Combine(_dataDirectory, "miniguard-data.json");
        Directory.CreateDirectory(_dataDirectory);
    }

    public async Task<RegisterDeviceResponse> RegisterDeviceAsync(RegisterDeviceRequest request)
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            Device? existing = store.Devices.FirstOrDefault(x =>
                string.Equals(x.Hostname, request.Hostname, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.DeviceName, request.DeviceName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(x.StoreName, request.StoreName, StringComparison.OrdinalIgnoreCase));

            DateTime now = DateTime.UtcNow;

            if (existing is null)
            {
                existing = new Device
                {
                    Id = Guid.NewGuid().ToString("N"),
                    DeviceKey = Guid.NewGuid().ToString("N"),
                    DeviceName = request.DeviceName,
                    Hostname = request.Hostname,
                    StoreName = request.StoreName,
                    Location = request.Location,
                    OperatingSystem = request.OperatingSystem,
                    AppVersion = request.AppVersion,
                    AutoQuarantineEnabled = request.AutoQuarantineEnabled,
                    CreatedAt = now,
                    UpdatedAt = now,
                    LastSeenAt = now,
                    LastHeartbeatAt = now,
                    Status = "Online",
                    LatestHeartbeatStatus = "Online"
                };

                store.Devices.Add(existing);
            }
            else
            {
                existing.Location = request.Location;
                existing.OperatingSystem = request.OperatingSystem;
                existing.AppVersion = request.AppVersion;
                existing.AutoQuarantineEnabled = request.AutoQuarantineEnabled;
                existing.UpdatedAt = now;
                existing.LastSeenAt = now;
                existing.LastHeartbeatAt = now;
                existing.Status = "Online";
                existing.LatestHeartbeatStatus = "Online";
            }

            await SaveInternalAsync(store);

            return new RegisterDeviceResponse
            {
                DeviceId = existing.Id,
                DeviceKey = existing.DeviceKey
            };
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> ProcessHeartbeatAsync(string deviceKey, HeartbeatRequest request)
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            Device? device = store.Devices.FirstOrDefault(x => x.Id == request.DeviceId && x.DeviceKey == deviceKey);
            if (device is null)
            {
                return false;
            }

            DateTime heartbeatAt = request.Timestamp == default ? DateTime.UtcNow : request.Timestamp.ToUniversalTime();
            device.DeviceName = request.DeviceName;
            device.IpAddress = request.IpAddress;
            device.AppVersion = request.AppVersion;
            device.WatchedFolderCount = request.WatchedFolderCount;
            device.AutoQuarantineEnabled = request.AutoQuarantineEnabled;
            device.LastHeartbeatAt = heartbeatAt;
            device.LastSeenAt = heartbeatAt;
            device.Status = ComputeStatus(heartbeatAt, heartbeatAt);
            device.LatestHeartbeatStatus = device.Status;
            device.UpdatedAt = DateTime.UtcNow;

            await SaveInternalAsync(store);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> AddSecurityEventAsync(string deviceKey, SendSecurityEventRequest request)
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            Device? device = store.Devices.FirstOrDefault(x => x.Id == request.DeviceId && x.DeviceKey == deviceKey);
            if (device is null)
            {
                return false;
            }

            DateTime now = DateTime.UtcNow;
            store.SecurityEvents.Add(new SecurityEvent
            {
                Id = Guid.NewGuid().ToString("N"),
                DeviceId = request.DeviceId,
                EventType = request.EventType,
                FileName = request.FileName,
                FullPath = request.FullPath,
                Sha256 = request.Sha256,
                ResultStatus = request.ResultStatus,
                Source = request.Source,
                Details = request.Details,
                Severity = string.IsNullOrWhiteSpace(request.Severity) ? "Info" : request.Severity,
                DetectedAt = request.DetectedAt == default ? now : request.DetectedAt.ToUniversalTime(),
                CreatedAt = now
            });

            device.LastSeenAt = now;
            device.Status = ComputeStatus(device.LastSeenAt, device.LastHeartbeatAt);
            device.LatestHeartbeatStatus = device.Status;
            device.UpdatedAt = now;

            await SaveInternalAsync(store);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<Device>> GetDevicesAsync()
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            return store.Devices
                .Select(CloneAndApplyStatus)
                .OrderBy(x => x.StoreName)
                .ThenBy(x => x.DeviceName)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Device?> GetDeviceAsync(string deviceId)
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            Device? device = store.Devices.FirstOrDefault(x => x.Id == deviceId);
            return device is null ? null : CloneAndApplyStatus(device);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<SecurityEvent>> GetEventsByDeviceAsync(string deviceId)
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            return store.SecurityEvents
                .Where(x => x.DeviceId == deviceId)
                .OrderByDescending(x => x.DetectedAt)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<SecurityEvent>> GetRecentEventsAsync()
    {
        await _gate.WaitAsync();
        try
        {
            DataStore store = await LoadInternalAsync();
            return store.SecurityEvents
                .OrderByDescending(x => x.DetectedAt)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<DataStore> LoadInternalAsync()
    {
        if (!File.Exists(_dataFilePath))
        {
            var emptyStore = new DataStore();
            await SaveInternalAsync(emptyStore);
            return emptyStore;
        }

        string json = await File.ReadAllTextAsync(_dataFilePath);
        return JsonSerializer.Deserialize<DataStore>(json, JsonOptions) ?? new DataStore();
    }

    private async Task SaveInternalAsync(DataStore store)
    {
        string json = JsonSerializer.Serialize(store, JsonOptions);
        await File.WriteAllTextAsync(_dataFilePath, json);
    }

    private static Device CloneAndApplyStatus(Device source)
    {
        string status = ComputeStatus(source.LastSeenAt, source.LastHeartbeatAt);

        return new Device
        {
            Id = source.Id,
            DeviceKey = source.DeviceKey,
            DeviceName = source.DeviceName,
            Hostname = source.Hostname,
            StoreName = source.StoreName,
            Location = source.Location,
            IpAddress = source.IpAddress,
            OperatingSystem = source.OperatingSystem,
            AppVersion = source.AppVersion,
            LastSeenAt = source.LastSeenAt,
            Status = status,
            LatestHeartbeatStatus = status,
            AutoQuarantineEnabled = source.AutoQuarantineEnabled,
            CreatedAt = source.CreatedAt,
            UpdatedAt = source.UpdatedAt,
            LastHeartbeatAt = source.LastHeartbeatAt,
            WatchedFolderCount = source.WatchedFolderCount
        };
    }

    private static string ComputeStatus(DateTime? lastSeenAt, DateTime? lastHeartbeatAt)
    {
        DateTime now = DateTime.UtcNow;
        DateTime? lastSeen = lastSeenAt?.ToUniversalTime();
        DateTime? lastHeartbeat = lastHeartbeatAt?.ToUniversalTime();
        DateTime? reference = lastHeartbeat ?? lastSeen;

        if (!reference.HasValue)
        {
            return "Offline";
        }

        TimeSpan elapsed = now - reference.Value;
        if (elapsed <= TimeSpan.FromMinutes(2))
        {
            return "Online";
        }

        if (elapsed <= TimeSpan.FromMinutes(5))
        {
            return "Stale";
        }

        return "Offline";
    }
}
