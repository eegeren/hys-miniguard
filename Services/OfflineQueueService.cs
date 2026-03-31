using MiniGuard.Models;
using MiniGuard.Utils;
using System.Text.Json;

namespace MiniGuard.Services;

public sealed class OfflineQueueService
{
    private readonly string _configDirectory;
    private readonly string _queueFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public OfflineQueueService()
    {
        _configDirectory = AppPaths.ConfigDirectory;
        _queueFilePath = Path.Combine(_configDirectory, "offline-events.json");
        Directory.CreateDirectory(_configDirectory);
    }

    public async Task EnqueueAsync(PendingSecurityEvent item, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            List<PendingSecurityEvent> items = await LoadInternalAsync(cancellationToken);
            items.Add(item);
            await SaveInternalAsync(items, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<PendingSecurityEvent>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await LoadInternalAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ReplaceAsync(List<PendingSecurityEvent> items, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await SaveInternalAsync(items, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<PendingSecurityEvent>> LoadInternalAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_queueFilePath))
        {
            return new List<PendingSecurityEvent>();
        }

        string json = await File.ReadAllTextAsync(_queueFilePath, cancellationToken);
        return JsonSerializer.Deserialize<List<PendingSecurityEvent>>(json, JsonOptions) ?? new List<PendingSecurityEvent>();
    }

    private async Task SaveInternalAsync(List<PendingSecurityEvent> items, CancellationToken cancellationToken)
    {
        string json = JsonSerializer.Serialize(items, JsonOptions);
        await File.WriteAllTextAsync(_queueFilePath, json, cancellationToken);
    }
}
