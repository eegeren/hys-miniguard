using MiniGuard.Models;
using MiniGuard.Utils;
using System.Text.Json;

namespace MiniGuard.Services;

public sealed class DeviceIdentityService
{
    private readonly string _configDirectory;
    private readonly string _deviceFilePath;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public DeviceIdentityService()
    {
        _configDirectory = AppPaths.ConfigDirectory;
        _deviceFilePath = Path.Combine(_configDirectory, "device.json");
        Directory.CreateDirectory(_configDirectory);
    }

    public DeviceIdentity Load(AppSettings settings)
    {
        try
        {
            if (!File.Exists(_deviceFilePath))
            {
                DeviceIdentity created = CreateDefault(settings);
                Save(created);
                return created;
            }

            string json = File.ReadAllText(_deviceFilePath);
            DeviceIdentity? identity = JsonSerializer.Deserialize<DeviceIdentity>(json, JsonOptions);
            if (identity is null)
            {
                identity = CreateDefault(settings);
            }

            Normalize(identity, settings);
            Save(identity);
            return identity;
        }
        catch
        {
            DeviceIdentity fallback = CreateDefault(settings);
            Save(fallback);
            return fallback;
        }
    }

    public void Save(DeviceIdentity identity)
    {
        string json = JsonSerializer.Serialize(identity, JsonOptions);
        File.WriteAllText(_deviceFilePath, json);
    }

    private static DeviceIdentity CreateDefault(AppSettings settings)
    {
        return new DeviceIdentity
        {
            DeviceId = settings.DeviceId,
            DeviceKey = settings.DeviceKey,
            DeviceName = Environment.MachineName,
            StoreName = settings.StoreName,
            Location = settings.Location,
            BackendBaseUrl = settings.BackendBaseUrl,
            RegisteredAt = settings.DeviceId.Length > 0 ? DateTime.UtcNow : default
        };
    }

    private static void Normalize(DeviceIdentity identity, AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(identity.DeviceName))
        {
            identity.DeviceName = Environment.MachineName;
        }

        if (string.IsNullOrWhiteSpace(identity.StoreName))
        {
            identity.StoreName = settings.StoreName;
        }

        if (string.IsNullOrWhiteSpace(identity.Location))
        {
            identity.Location = settings.Location;
        }

        if (string.IsNullOrWhiteSpace(identity.BackendBaseUrl))
        {
            identity.BackendBaseUrl = settings.BackendBaseUrl;
        }
    }
}
