using MiniGuard.Models;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace MiniGuard.Services;

public sealed class HysApiService
{
    private static readonly HttpClient HttpClient = CreateClient();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly LoggingService _loggingService;
    private readonly OfflineQueueService _offlineQueueService;

    public HysApiService(LoggingService loggingService, OfflineQueueService offlineQueueService)
    {
        _loggingService = loggingService;
        _offlineQueueService = offlineQueueService;
    }

    public async Task<DeviceIdentity?> RegisterDeviceAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settings.BackendBaseUrl))
        {
            await _loggingService.LogErrorAsync("Settings", "BackendSyncFailed", "BackendBaseUrl", "Backend URL is missing.", cancellationToken);
            return null;
        }

        string url = $"{settings.BackendBaseUrl.TrimEnd('/')}/api/miniguard/register";
        var payload = new
        {
            deviceName = Environment.MachineName,
            hostname = Environment.MachineName,
            storeName = settings.StoreName,
            location = settings.Location,
            operatingSystem = Environment.OSVersion.VersionString,
            appVersion = GetAppVersion(),
            autoQuarantineEnabled = settings.AutoQuarantineMalicious
        };

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = CreateJsonContent(payload)
                };

                using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    await _loggingService.LogErrorAsync("API", "DeviceRegistered", url, $"Attempt {attempt}: HTTP {(int)response.StatusCode}", cancellationToken);
                }
                else
                {
                    await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    RegisterDeviceResponse? result = await JsonSerializer.DeserializeAsync<RegisterDeviceResponse>(stream, JsonOptions, cancellationToken);
                    if (result is not null && !string.IsNullOrWhiteSpace(result.DeviceId) && !string.IsNullOrWhiteSpace(result.DeviceKey))
                    {
                        await _loggingService.LogAsync("API", "DeviceRegistered", new { result.DeviceId, result.DeviceKey }, cancellationToken);
                        return new DeviceIdentity
                        {
                            DeviceId = result.DeviceId,
                            DeviceKey = result.DeviceKey,
                            DeviceName = Environment.MachineName,
                            StoreName = settings.StoreName,
                            Location = settings.Location,
                            BackendBaseUrl = settings.BackendBaseUrl,
                            RegisteredAt = DateTime.UtcNow
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("API", "DeviceRegistered", url, $"Attempt {attempt}: {ex.Message}", cancellationToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
        }

        return null;
    }

    public async Task<bool> SendHeartbeatAsync(DeviceIdentity identity, AppSettings settings, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identity.DeviceId) || string.IsNullOrWhiteSpace(identity.DeviceKey) || string.IsNullOrWhiteSpace(settings.BackendBaseUrl))
        {
            return false;
        }

        string url = $"{settings.BackendBaseUrl.TrimEnd('/')}/api/miniguard/heartbeat";
        var payload = new
        {
            deviceId = identity.DeviceId,
            deviceName = identity.DeviceName,
            ipAddress = GetLocalIpAddress(),
            appVersion = GetAppVersion(),
            watchedFolderCount = settings.WatchedFolders.Count,
            autoQuarantineEnabled = settings.AutoQuarantineMalicious,
            timestamp = DateTime.UtcNow
        };

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = CreateJsonContent(payload)
                };
                request.Headers.Add("X-Device-Key", identity.DeviceKey);

                using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    await FlushOfflineQueueAsync(identity, settings, cancellationToken);
                    return true;
                }

                await _loggingService.LogErrorAsync("API", "Heartbeat", url, $"Attempt {attempt}: HTTP {(int)response.StatusCode}", cancellationToken);
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("API", "Heartbeat", settings.BackendBaseUrl, $"Attempt {attempt}: {ex.Message}", cancellationToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
        }

        return false;
    }

    public async Task<bool> SendSecurityEventAsync(DeviceIdentity identity, AppSettings settings, string eventType, ScanResult result, string details, CancellationToken cancellationToken = default)
    {
        PendingSecurityEvent item = new()
        {
            EventType = eventType,
            FileName = result.FileName,
            FullPath = result.FullPath,
            Sha256 = result.Sha256,
            ResultStatus = result.Status,
            Source = result.Source,
            Details = details,
            DetectedAt = result.DetectedAt,
            Severity = result.Severity,
            QueuedAt = DateTime.UtcNow
        };

        bool success = await SendQueuedEventInternalAsync(identity, settings, item, enqueueOnFailure: true, cancellationToken);
        if (!success)
        {
            await _loggingService.LogAsync("API", "BackendSyncFailed", new
            {
                item.EventType,
                item.FileName,
                item.ResultStatus
            }, cancellationToken);
        }

        return success;
    }

    public async Task FlushOfflineQueueAsync(DeviceIdentity identity, AppSettings settings, CancellationToken cancellationToken = default)
    {
        List<PendingSecurityEvent> pendingItems = await _offlineQueueService.LoadAllAsync(cancellationToken);
        if (pendingItems.Count == 0)
        {
            return;
        }

        var remaining = new List<PendingSecurityEvent>();
        foreach (PendingSecurityEvent item in pendingItems)
        {
            bool sent = await SendQueuedEventInternalAsync(identity, settings, item, enqueueOnFailure: false, cancellationToken);
            if (!sent)
            {
                remaining.Add(item);
            }
        }

        await _offlineQueueService.ReplaceAsync(remaining, cancellationToken);
    }

    public static string GetAppVersion()
    {
        return Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
    }

    public static string GetLocalIpAddress()
    {
        try
        {
            foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (networkInterface.OperationalStatus != OperationalStatus.Up)
                {
                    continue;
                }

                IPInterfaceProperties properties = networkInterface.GetIPProperties();
                foreach (UnicastIPAddressInformation ip in properties.UnicastAddresses)
                {
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork && !ip.Address.ToString().StartsWith("127.", StringComparison.Ordinal))
                    {
                        return ip.Address.ToString();
                    }
                }
            }
        }
        catch
        {
        }

        return string.Empty;
    }

    private async Task<bool> SendQueuedEventInternalAsync(DeviceIdentity identity, AppSettings settings, PendingSecurityEvent item, bool enqueueOnFailure, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(identity.DeviceId) || string.IsNullOrWhiteSpace(identity.DeviceKey) || string.IsNullOrWhiteSpace(settings.BackendBaseUrl))
        {
            if (enqueueOnFailure)
            {
                await _offlineQueueService.EnqueueAsync(item, cancellationToken);
            }

            return false;
        }

        string url = $"{settings.BackendBaseUrl.TrimEnd('/')}/api/miniguard/event";
        var payload = new
        {
            deviceId = identity.DeviceId,
            eventType = item.EventType,
            fileName = item.FileName,
            fullPath = item.FullPath,
            sha256 = item.Sha256,
            resultStatus = item.ResultStatus,
            source = item.Source,
            details = item.Details,
            detectedAt = item.DetectedAt,
            severity = item.Severity
        };

        for (int attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = CreateJsonContent(payload)
                };
                request.Headers.Add("X-Device-Key", identity.DeviceKey);

                using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                await _loggingService.LogErrorAsync("API", "SecurityEvent", url, $"Attempt {attempt}: HTTP {(int)response.StatusCode}", cancellationToken);
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("API", "SecurityEvent", item.FullPath, $"Attempt {attempt}: {ex.Message}", cancellationToken);
            }

            await Task.Delay(TimeSpan.FromSeconds(attempt * 2), cancellationToken);
        }

        if (enqueueOnFailure)
        {
            await _offlineQueueService.EnqueueAsync(item, cancellationToken);
        }

        return false;
    }

    private static StringContent CreateJsonContent<T>(T payload)
    {
        string json = JsonSerializer.Serialize(payload, JsonOptions);
        return new StringContent(json, Encoding.UTF8, "application/json");
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.Timeout = TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    private sealed class RegisterDeviceResponse
    {
        public string DeviceId { get; set; } = string.Empty;
        public string DeviceKey { get; set; } = string.Empty;
    }
}
