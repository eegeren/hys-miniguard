using MiniGuard.Models;
using System.Collections.Concurrent;

namespace MiniGuard.Services;

public sealed class BackgroundAgentService : IDisposable
{
    private readonly ScannerService _scannerService;
    private readonly LoggingService _loggingService;
    private readonly AppSettings _settings;
    private readonly Dictionary<string, FileSystemWatcher> _watchers = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DateTime> _debounceMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DateTime> _recentResultMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _knownRemovableDrives = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _cts;
    private Task? _driveMonitorTask;
    private Task? _startupScanTask;

    public BackgroundAgentService(ScannerService scannerService, LoggingService loggingService, AppSettings settings)
    {
        _scannerService = scannerService;
        _loggingService = loggingService;
        _settings = settings;
    }

    public event EventHandler<ScanResult>? ScanResultProduced;

    public bool IsRunning { get; private set; }

    public IReadOnlyList<string> WatchedFolders => _watchers.Keys.OrderBy(path => path).ToList();

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _debounceMap.Clear();
        _recentResultMap.Clear();
        _knownRemovableDrives.Clear();
        RefreshWatchers();

        CancellationToken cancellationToken = _cts.Token;
        _startupScanTask = Task.Run(() => RunStartupScansAsync(cancellationToken), cancellationToken);
        _driveMonitorTask = Task.Run(() => MonitorRemovableDrivesAsync(cancellationToken), cancellationToken);
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning && _watchers.Count == 0)
        {
            return;
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _driveMonitorTask = null;
        _startupScanTask = null;

        foreach (FileSystemWatcher watcher in _watchers.Values)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Created -= OnCreatedOrChanged;
            watcher.Changed -= OnCreatedOrChanged;
            watcher.Renamed -= OnRenamed;
            watcher.Error -= OnWatcherError;
            watcher.Dispose();
        }

        _watchers.Clear();
        _knownRemovableDrives.Clear();
        _debounceMap.Clear();
        _recentResultMap.Clear();
        IsRunning = false;
    }

    private async Task RunStartupScansAsync(CancellationToken cancellationToken)
    {
        foreach (string folder in _settings.WatchedFolders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            await ScanFolderAsync(folder, "Startup", recursive: true, cancellationToken);
        }
    }

    private async Task MonitorRemovableDrivesAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                RefreshWatchers();

                foreach (string removableDrive in GetReadyRemovableDriveRoots())
                {
                    if (_knownRemovableDrives.Add(removableDrive))
                    {
                        await _loggingService.LogAsync("Agent", "UsbDriveDetected", new { drive = removableDrive }, cancellationToken);
                        _ = Task.Run(() => ScanFolderAsync(removableDrive, "USB", recursive: true, cancellationToken), cancellationToken);
                    }
                }

                _knownRemovableDrives.RemoveWhere(path => !GetReadyRemovableDriveRoots().Contains(path, StringComparer.OrdinalIgnoreCase));
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("Agent", "USBMonitorError", "DrivePoll", ex.Message, cancellationToken);
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }
    }

    private void RefreshWatchers()
    {
        HashSet<string> desiredFolders = GetDesiredWatchRoots();

        foreach ((string path, FileSystemWatcher watcher) in _watchers.ToList())
        {
            if (desiredFolders.Contains(path))
            {
                continue;
            }

            watcher.EnableRaisingEvents = false;
            watcher.Created -= OnCreatedOrChanged;
            watcher.Changed -= OnCreatedOrChanged;
            watcher.Renamed -= OnRenamed;
            watcher.Error -= OnWatcherError;
            watcher.Dispose();
            _watchers.Remove(path);
        }

        foreach (string folder in desiredFolders)
        {
            if (_watchers.ContainsKey(folder) || !Directory.Exists(folder))
            {
                continue;
            }

            try
            {
                var watcher = new FileSystemWatcher(folder)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size,
                    EnableRaisingEvents = true
                };

                watcher.Created += OnCreatedOrChanged;
                watcher.Changed += OnCreatedOrChanged;
                watcher.Renamed += OnRenamed;
                watcher.Error += OnWatcherError;
                _watchers.Add(folder, watcher);
            }
            catch (Exception ex)
            {
                _ = _loggingService.LogErrorAsync("AgentWatcherError", folder, ex.Message);
            }
        }
    }

    private HashSet<string> GetDesiredWatchRoots()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string folder in _settings.WatchedFolders)
        {
            if (!string.IsNullOrWhiteSpace(folder))
            {
                roots.Add(folder);
            }
        }

        foreach (string removableDrive in GetReadyRemovableDriveRoots())
        {
            roots.Add(removableDrive);
        }

        return roots;
    }

    private static List<string> GetReadyRemovableDriveRoots()
    {
        var drives = new List<string>();

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.DriveType == DriveType.Removable && drive.IsReady)
                {
                    drives.Add(drive.RootDirectory.FullName);
                }
            }
            catch
            {
            }
        }

        return drives;
    }

    private void OnCreatedOrChanged(object sender, FileSystemEventArgs e)
    {
        QueueScan(e.FullPath);
    }

    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        QueueScan(e.FullPath);
    }

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        _ = _loggingService.LogErrorAsync("AgentWatcherError", "Watcher", e.GetException().Message);
        RefreshWatchers();
    }

    private void QueueScan(string filePath)
    {
        if (!IsRunning || _cts is null || string.IsNullOrWhiteSpace(filePath) || Directory.Exists(filePath))
        {
            return;
        }

        if (!ShouldProcess(filePath))
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                ScanResult? result = await _scannerService.ScanSingleFileAsync(
                    filePath,
                    "Agent",
                    _settings.AutoQuarantineMalicious,
                    delayBeforeRead: true,
                    cancellationToken: _cts.Token);

                EmitIfNeeded(result);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("AgentScanError", filePath, ex.Message);
            }
        }, _cts.Token);
    }

    private async Task ScanFolderAsync(string folderPath, string source, bool recursive, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(folderPath))
        {
            return;
        }

        try
        {
            List<ScanResult> results = await _scannerService.ScanDirectoryAsync(
                folderPath,
                recursive,
                source,
                _settings.AutoQuarantineMalicious,
                cancellationToken);

            foreach (ScanResult result in results)
            {
                EmitIfNeeded(result);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            await _loggingService.LogErrorAsync("AgentFolderScanError", folderPath, ex.Message, cancellationToken);
        }
    }

    private void EmitIfNeeded(ScanResult? result)
    {
        if (result is null || !ShouldEmitResult(result))
        {
            return;
        }

        ScanResultProduced?.Invoke(this, result);
    }

    private bool ShouldProcess(string filePath)
    {
        string extension = Path.GetExtension(filePath);
        if (string.IsNullOrWhiteSpace(extension))
        {
            return false;
        }

        DateTime now = DateTime.UtcNow;
        if (_debounceMap.TryGetValue(filePath, out DateTime lastSeen) &&
            now - lastSeen < TimeSpan.FromSeconds(5))
        {
            return false;
        }

        _debounceMap[filePath] = now;
        return true;
    }

    private bool ShouldEmitResult(ScanResult result)
    {
        string key = $"{result.FullPath}|{result.Sha256}|{result.Status}";
        DateTime now = DateTime.UtcNow;

        if (_recentResultMap.TryGetValue(key, out DateTime lastSeen) &&
            now - lastSeen < TimeSpan.FromMinutes(1))
        {
            return false;
        }

        _recentResultMap[key] = now;
        return true;
    }

    public void Dispose()
    {
        Stop();
    }
}
