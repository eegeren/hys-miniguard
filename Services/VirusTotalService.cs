using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Collections.Concurrent;

namespace MiniGuard.Services;

public sealed class VirusTotalService
{
    private const string ApiKey = "c41a046d04768feeddce3e625c80dc9973a8f00705db461aece8adfb849d0d7c";
    private const string BaseUrl = "https://www.virustotal.com/api/v3/files/";
    private static readonly HttpClient HttpClient = CreateHttpClient();
    private static readonly SemaphoreSlim RequestLock = new(1, 1);
    private static readonly ConcurrentDictionary<string, CachedLookup> LookupCache = new(StringComparer.OrdinalIgnoreCase);
    private static DateTime _lastRequestUtc = DateTime.MinValue;
    private readonly LoggingService? _loggingService;

    public VirusTotalService(LoggingService? loggingService = null)
    {
        _loggingService = loggingService;
    }

    public async Task<string> GetFileStatusAsync(string sha256, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sha256) || string.IsNullOrWhiteSpace(ApiKey))
        {
            return "Unknown";
        }

        if (LookupCache.TryGetValue(sha256, out CachedLookup? cached) &&
            DateTime.UtcNow - cached.CachedAtUtc < TimeSpan.FromMinutes(10))
        {
            return cached.Status;
        }

        await RequestLock.WaitAsync(cancellationToken);

        try
        {
            await WaitForRateLimitAsync(cancellationToken);
            using HttpRequestMessage request = CreateRequest(sha256);
            using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);

            string status;
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                status = "RateLimited";
                if (_loggingService is not null)
                {
                    await _loggingService.LogAsync("API", "VirusTotalRateLimited", new { sha256 }, cancellationToken);
                }
            }
            else
            {
                status = await ParseStatusAsync(response, cancellationToken);
            }

            _lastRequestUtc = DateTime.UtcNow;
            LookupCache[sha256] = new CachedLookup(status, DateTime.UtcNow);
            return status;
        }
        catch (Exception ex)
        {
            if (_loggingService is not null)
            {
                await _loggingService.LogErrorAsync("API", "VirusTotalLookupError", sha256, ex.Message, cancellationToken);
            }

            return "Unknown";
        }
        finally
        {
            RequestLock.Release();
        }
    }

    private static async Task WaitForRateLimitAsync(CancellationToken cancellationToken)
    {
        TimeSpan elapsed = DateTime.UtcNow - _lastRequestUtc;
        TimeSpan minimumInterval = TimeSpan.FromSeconds(16);

        if (elapsed < minimumInterval)
        {
            await Task.Delay(minimumInterval - elapsed, cancellationToken);
        }
    }

    private static async Task<string> ParseStatusAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (!response.IsSuccessStatusCode)
        {
            return "Unknown";
        }

        await using Stream contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using JsonDocument document = await JsonDocument.ParseAsync(contentStream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("data", out JsonElement dataElement) ||
            !dataElement.TryGetProperty("attributes", out JsonElement attributesElement) ||
            !attributesElement.TryGetProperty("last_analysis_stats", out JsonElement statsElement) ||
            !statsElement.TryGetProperty("malicious", out JsonElement maliciousElement) ||
            maliciousElement.ValueKind != JsonValueKind.Number)
        {
            return "Unknown";
        }

        int maliciousCount = maliciousElement.GetInt32();
        return maliciousCount > 0 ? "VIRUS" : "Clean";
    }

    private static HttpRequestMessage CreateRequest(string sha256)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}{sha256}");
        request.Headers.Add("x-apikey", ApiKey);
        return request;
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.Timeout = TimeSpan.FromSeconds(30);
        return client;
    }

    private sealed record CachedLookup(string Status, DateTime CachedAtUtc);
}
