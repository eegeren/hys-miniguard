using MiniGuard.Models;
using MiniGuard.Services;
using System.Collections.Concurrent;

namespace MiniGuard;

public partial class MainForm : Form
{
    private readonly HashService _hashService;
    private readonly VirusTotalService _virusTotalService;
    private readonly QuarantineService _quarantineService;
    private readonly LoggingService _loggingService;
    private readonly SettingsService _settingsService;
    private readonly DeviceIdentityService _deviceIdentityService;
    private readonly OfflineQueueService _offlineQueueService;
    private readonly StartupService _startupService;
    private readonly BackendHostService _backendHostService;
    private readonly HysApiService _hysApiService;
    private readonly AppSettings _appSettings;
    private DeviceIdentity _deviceIdentity;
    private readonly ScannerService _scannerService;
    private readonly BackgroundAgentService _backgroundAgentService;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _trayMenu;
    private readonly ToolStripMenuItem _trayStartAgentMenuItem;
    private readonly ToolStripMenuItem _trayStopAgentMenuItem;
    private readonly ConcurrentDictionary<string, DateTime> _reportedEventCache = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _heartbeatCts;
    private Task? _heartbeatTask;
    private bool _isExiting;
    private readonly bool _startMinimized;

    public MainForm(bool startMinimized = false)
    {
        InitializeComponent();
        _startMinimized = startMinimized;

        _hashService = new HashService();
        _loggingService = new LoggingService();
        _virusTotalService = new VirusTotalService(_loggingService);
        _quarantineService = new QuarantineService();
        _settingsService = new SettingsService();
        _deviceIdentityService = new DeviceIdentityService();
        _offlineQueueService = new OfflineQueueService();
        _startupService = new StartupService();
        _backendHostService = new BackendHostService(_loggingService);
        _appSettings = _settingsService.Load();
        _deviceIdentity = _deviceIdentityService.Load(_appSettings);
        SyncSettingsFromIdentity();
        _hysApiService = new HysApiService(_loggingService, _offlineQueueService);
        _scannerService = new ScannerService(_hashService, _virusTotalService, _quarantineService, _loggingService);
        _backgroundAgentService = new BackgroundAgentService(_scannerService, _loggingService, _appSettings);
        _backgroundAgentService.ScanResultProduced += BackgroundAgentService_ScanResultProduced;

        _trayMenu = new ContextMenuStrip();
        _trayMenu.Items.Add("Open MiniGuard", null, (_, _) => RestoreFromTray());
        _trayStartAgentMenuItem = new ToolStripMenuItem("Start Agent", null, (_, _) => StartAgent());
        _trayStopAgentMenuItem = new ToolStripMenuItem("Stop Agent", null, (_, _) => StopAgent());
        _trayMenu.Items.Add(_trayStartAgentMenuItem);
        _trayMenu.Items.Add(_trayStopAgentMenuItem);
        _trayMenu.Items.Add(new ToolStripSeparator());
        _trayMenu.Items.Add("Exit", null, (_, _) => ExitApplication());

        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Shield,
            Text = "MiniGuard",
            Visible = true,
            ContextMenuStrip = _trayMenu
        };
        _notifyIcon.DoubleClick += (_, _) => RestoreFromTray();

        Text = $"MiniGuard {HysApiService.GetAppVersion()}";
        chkAutoQuarantine.Checked = _appSettings.AutoQuarantineMalicious;
        chkStartWithWindows.Checked = _appSettings.StartWithWindows;
        chkStartAgentOnLaunch.Checked = _appSettings.StartAgentOnLaunch;

        PopulateWatchedFolders();
        ApplyStartupSetting();
        UpdateAgentStatus();
        UpdateStatus($"Ready - Version {HysApiService.GetAppVersion()}");
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        await _backendHostService.EnsureRunningAsync(_appSettings.BackendBaseUrl);
        await EnsureDeviceRegisteredAsync();
        StartHeartbeatLoop();

        if (_appSettings.StartAgentOnLaunch)
        {
            StartAgent();
        }

        if (_startMinimized)
        {
            HideToTray();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        if (WindowState == FormWindowState.Minimized && !_isExiting)
        {
            HideToTray();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        SaveSettings();
        StopHeartbeatLoop();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _trayMenu.Dispose();
        _backgroundAgentService.ScanResultProduced -= BackgroundAgentService_ScanResultProduced;
        _backgroundAgentService.Dispose();

        base.OnFormClosing(e);
    }

    private void btnBrowse_Click(object? sender, EventArgs e)
    {
        try
        {
            if (Directory.Exists(txtFolderPath.Text))
            {
                folderBrowserDialog.SelectedPath = txtFolderPath.Text;
            }

            if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
            {
                txtFolderPath.Text = folderBrowserDialog.SelectedPath;
                UpdateStatus($"Selected folder: {folderBrowserDialog.SelectedPath}");
            }
        }
        catch (Exception ex)
        {
            ShowError($"Browse failed: {ex.Message}");
        }
    }

    private async void btnScan_Click(object? sender, EventArgs e)
    {
        string directoryPath = txtFolderPath.Text.Trim();
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            ShowError("Please select a valid folder.");
            return;
        }

        SetManualControlsEnabled(false);
        UpdateStatus("Scanning...");
        lvResults.Items.Clear();

        try
        {
            List<ScanResult> results = await _scannerService.ScanDirectoryAsync(
                directoryPath,
                chkRecursive.Checked,
                source: "Manual",
                autoQuarantineMalicious: _appSettings.AutoQuarantineMalicious);

            PopulateResults(results, append: false);

            foreach (ScanResult result in results)
            {
                string eventType = result.Status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase) ? "ThreatDetected" : "ManualScan";
                string details = result.Status switch
                {
                    "Clean" => "Manual scan completed successfully.",
                    "Unreadable" => "File could not be read during manual scan.",
                    "RateLimited" => "VirusTotal rate limit reached during manual scan.",
                    _ when result.Status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase) => "Threat found during manual scan.",
                    _ => "Manual scan completed with an uncertain result."
                };

                _ = ReportSecurityEventSafeAsync(eventType, result, details);
            }

            UpdateStatus($"Scan complete. {results.Count} suspicious file(s) processed.");
        }
        catch (OperationCanceledException)
        {
            UpdateStatus("Scan canceled.");
        }
        catch (Exception ex)
        {
            ScanResult errorResult = CreateErrorResult(directoryPath, "Manual", "Manual scan failed.");
            _ = ReportSecurityEventSafeAsync("ScanError", errorResult, "Manual scan failed.");
            await _loggingService.LogErrorAsync("Scanner", "ManualScanError", directoryPath, ex.Message);
            ShowError($"Scan failed: {ex.Message}");
        }
        finally
        {
            SetManualControlsEnabled(true);
        }
    }

    private async void btnQuarantine_Click(object? sender, EventArgs e)
    {
        if (lvResults.SelectedItems.Count == 0)
        {
            ShowError("Please select at least one file to quarantine.");
            return;
        }

        try
        {
            List<ListViewItem> selectedItems = lvResults.SelectedItems.Cast<ListViewItem>().ToList();
            int quarantinedCount = 0;

            foreach (ListViewItem item in selectedItems)
            {
                if (item.Tag is not ScanResult result)
                {
                    continue;
                }

                string originalPath = result.FullPath;
                string quarantinePath = _quarantineService.QuarantineFile(originalPath);
                ScanResult updatedResult = new()
                {
                    FileName = Path.GetFileName(quarantinePath),
                    FullPath = quarantinePath,
                    Extension = Path.GetExtension(quarantinePath),
                    Sha256 = result.Sha256,
                    Status = result.Status.Contains("VIRUS", StringComparison.OrdinalIgnoreCase) ? "VIRUS - Quarantined" : "Quarantined",
                    SizeBytes = result.SizeBytes,
                    Source = result.Source,
                    DetectedAt = DateTime.Now,
                    Severity = "Critical"
                };

                UpdateListViewItem(item, updatedResult);
                await _loggingService.LogQuarantineAsync(result.Source, originalPath, quarantinePath, result.Sha256);
                _ = ReportSecurityEventSafeAsync("FileQuarantined", updatedResult, "File moved to quarantine.");
                quarantinedCount++;
            }

            if (quarantinedCount > 0)
            {
                ShowTrayNotification("MiniGuard", $"{quarantinedCount} file quarantined.");
            }

            UpdateStatus($"{quarantinedCount} file(s) moved to quarantine: {_quarantineService.QuarantineDirectory}");
        }
        catch (Exception ex)
        {
            ScanResult errorResult = CreateErrorResult("SelectedItems", "Manual", "Quarantine operation failed.");
            _ = ReportSecurityEventSafeAsync("ScanError", errorResult, "Quarantine operation failed.");
            await _loggingService.LogErrorAsync("Quarantine", "ManualQuarantineError", "SelectedItems", ex.Message);
            ShowError($"Quarantine failed: {ex.Message}");
        }
    }

    private void btnStartAgent_Click(object? sender, EventArgs e)
    {
        StartAgent();
    }

    private void btnStopAgent_Click(object? sender, EventArgs e)
    {
        StopAgent();
    }

    private void chkAutoQuarantine_CheckedChanged(object? sender, EventArgs e)
    {
        _appSettings.AutoQuarantineMalicious = chkAutoQuarantine.Checked;
        SaveSettings();
        UpdateStatus(_appSettings.AutoQuarantineMalicious
            ? "Auto quarantine enabled."
            : "Auto quarantine disabled.");
    }

    private void chkStartWithWindows_CheckedChanged(object? sender, EventArgs e)
    {
        _appSettings.StartWithWindows = chkStartWithWindows.Checked;
        ApplyStartupSetting();
        SaveSettings();
        UpdateStatus(_appSettings.StartWithWindows
            ? "Start with Windows enabled."
            : "Start with Windows disabled.");
    }

    private void chkStartAgentOnLaunch_CheckedChanged(object? sender, EventArgs e)
    {
        _appSettings.StartAgentOnLaunch = chkStartAgentOnLaunch.Checked;
        SaveSettings();
        UpdateStatus(_appSettings.StartAgentOnLaunch
            ? "Start agent on launch enabled."
            : "Start agent on launch disabled.");
    }

    private void BackgroundAgentService_ScanResultProduced(object? sender, ScanResult result)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => HandleAgentResult(result)));
            return;
        }

        HandleAgentResult(result);
    }

    private void HandleAgentResult(ScanResult result)
    {
        AppendScanResult(result);

        string eventType = result.Status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase)
            ? "ThreatDetected"
            : "AgentDetection";
        string details = result.Status switch
        {
            "Clean" => "Background agent processed the file.",
            "Unreadable" => "Background agent could not read the file.",
            "RateLimited" => "VirusTotal rate limit reached during agent scan.",
            _ when result.Status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase) => "Background agent detected a threat.",
            _ => "Background agent reported an uncertain result."
        };

        _ = ReportSecurityEventSafeAsync(eventType, result, details);

        if (result.Status.StartsWith("VIRUS", StringComparison.OrdinalIgnoreCase))
        {
            string message = result.Status.Contains("Quarantined", StringComparison.OrdinalIgnoreCase)
                ? $"Threat quarantined: {result.FileName}"
                : $"Threat detected: {result.FileName}";
            ShowTrayNotification("MiniGuard Alert", message);
        }
    }

    private void AppendScanResult(ScanResult result)
    {
        PopulateResults(new[] { result }, append: true);
        UpdateStatus($"Agent detected: {result.Status} - {result.FileName}");
    }

    private void PopulateResults(IEnumerable<ScanResult> results, bool append)
    {
        if (!append)
        {
            lvResults.Items.Clear();
        }

        lvResults.BeginUpdate();

        try
        {
            foreach (ScanResult result in results.OrderByDescending(x => x.DetectedAt))
            {
                var item = new ListViewItem(result.FileName);
                item.SubItems.Add(result.Extension);
                item.SubItems.Add(result.Status);
                item.SubItems.Add(result.SizeBytes.ToString("N0"));
                item.SubItems.Add(result.Sha256);
                item.SubItems.Add(result.FullPath);
                item.Tag = result;
                lvResults.Items.Insert(0, item);
            }
        }
        finally
        {
            lvResults.EndUpdate();
        }
    }

    private void UpdateListViewItem(ListViewItem item, ScanResult result)
    {
        item.Text = result.FileName;
        item.SubItems[1].Text = result.Extension;
        item.SubItems[2].Text = result.Status;
        item.SubItems[3].Text = result.SizeBytes.ToString("N0");
        item.SubItems[4].Text = result.Sha256;
        item.SubItems[5].Text = result.FullPath;
        item.Tag = result;
    }

    private void PopulateWatchedFolders()
    {
        lstWatchedFolders.Items.Clear();

        IEnumerable<string> folders = _backgroundAgentService.IsRunning
            ? _backgroundAgentService.WatchedFolders
            : _appSettings.WatchedFolders.Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (string folder in folders)
        {
            lstWatchedFolders.Items.Add(folder);
        }
    }

    private void StartAgent()
    {
        _backgroundAgentService.Start();
        PopulateWatchedFolders();
        UpdateAgentStatus();

        if (_backgroundAgentService.IsRunning)
        {
            UpdateStatus("Background agent started.");
            ShowTrayNotification("MiniGuard", "Agent started.");
        }
        else
        {
            UpdateStatus("Background agent could not start.");
        }
    }

    private void StopAgent()
    {
        _backgroundAgentService.Stop();
        PopulateWatchedFolders();
        UpdateAgentStatus();
        UpdateStatus("Background agent stopped.");
        ShowTrayNotification("MiniGuard", "Agent stopped.");
    }

    private void UpdateAgentStatus()
    {
        bool isRunning = _backgroundAgentService.IsRunning;
        lblAgentStatus.Text = isRunning ? "Agent: Running" : "Agent: Stopped";
        btnStartAgent.Enabled = !isRunning;
        btnStopAgent.Enabled = isRunning;
        _trayStartAgentMenuItem.Enabled = !isRunning;
        _trayStopAgentMenuItem.Enabled = isRunning;
    }

    private void SetManualControlsEnabled(bool enabled)
    {
        btnBrowse.Enabled = enabled;
        btnScan.Enabled = enabled;
        btnQuarantine.Enabled = enabled;
        chkRecursive.Enabled = enabled;
        txtFolderPath.Enabled = enabled;
    }

    private void ApplyStartupSetting()
    {
        try
        {
            _startupService.SetStartupEnabled(_appSettings.StartWithWindows);
        }
        catch (Exception ex)
        {
            _ = _loggingService.LogErrorAsync("Settings", "StartupRegistrationError", "Registry", ex.Message);
            UpdateStatus("Startup registration could not be updated.");
        }
    }

    private async Task EnsureDeviceRegisteredAsync()
    {
        await _backendHostService.EnsureRunningAsync(_appSettings.BackendBaseUrl);

        if (!string.IsNullOrWhiteSpace(_deviceIdentity.DeviceId) && !string.IsNullOrWhiteSpace(_deviceIdentity.DeviceKey))
        {
            return;
        }

        DeviceIdentity? registered = await _hysApiService.RegisterDeviceAsync(_appSettings);
        if (registered is null)
        {
            SafeUpdateStatus("MiniGuard running without HYS backend connectivity.");
            return;
        }

        _deviceIdentity = registered;
        SyncIdentityToSettings();
        SaveSettings();
        _deviceIdentityService.Save(_deviceIdentity);
        ScanResult registrationResult = new()
        {
            FileName = _deviceIdentity.DeviceName,
            FullPath = _appSettings.BackendBaseUrl,
            Extension = string.Empty,
            Sha256 = string.Empty,
            Status = "Registered",
            SizeBytes = 0,
            Source = "System",
            DetectedAt = DateTime.Now,
            Severity = "Info"
        };
        _ = ReportSecurityEventSafeAsync("DeviceRegistered", registrationResult, "Device successfully registered with HYS backend.");
        SafeUpdateStatus("Device registered with HYS backend.");
    }

    private void StartHeartbeatLoop()
    {
        if (_heartbeatCts is not null)
        {
            return;
        }

        _heartbeatCts = new CancellationTokenSource();
        _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(_heartbeatCts.Token));
    }

    private void StopHeartbeatLoop()
    {
        if (_heartbeatCts is null)
        {
            return;
        }

        _heartbeatCts.Cancel();
        _heartbeatCts.Dispose();
        _heartbeatCts = null;
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await _backendHostService.EnsureRunningAsync(_appSettings.BackendBaseUrl, cancellationToken);
                await EnsureDeviceRegisteredAsync();

                if (!string.IsNullOrWhiteSpace(_deviceIdentity.DeviceId))
                {
                    bool success = await _hysApiService.SendHeartbeatAsync(_deviceIdentity, _appSettings, cancellationToken);
                    if (success)
                    {
                        _appSettings.LastSuccessfulHeartbeatAt = DateTime.UtcNow;
                        SaveSettings();
                    }
                    else
                    {
                        await _loggingService.LogAsync("API", "BackendSyncFailed", new { type = "Heartbeat", backend = _appSettings.BackendBaseUrl }, cancellationToken);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("API", "HeartbeatLoopError", _appSettings.BackendBaseUrl, ex.Message, cancellationToken);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(60), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ReportSecurityEventSafeAsync(string eventType, ScanResult result, string details)
    {
        if (!ShouldReportEvent(eventType, result))
        {
            return;
        }

        try
        {
            await _backendHostService.EnsureRunningAsync(_appSettings.BackendBaseUrl);
            await EnsureDeviceRegisteredAsync();
            if (string.IsNullOrWhiteSpace(_deviceIdentity.DeviceId))
            {
                return;
            }

            await _hysApiService.SendSecurityEventAsync(_deviceIdentity, _appSettings, eventType, result, details);
        }
        catch (Exception ex)
        {
            await _loggingService.LogErrorAsync("API", "HysEventDispatchError", result.FullPath, ex.Message);
        }
    }

    private bool ShouldReportEvent(string eventType, ScanResult result)
    {
        string key = $"{eventType}|{result.FullPath}|{result.Sha256}|{result.Status}";
        DateTime now = DateTime.UtcNow;

        if (_reportedEventCache.TryGetValue(key, out DateTime lastSeen) &&
            now - lastSeen < TimeSpan.FromMinutes(1))
        {
            return false;
        }

        _reportedEventCache[key] = now;
        return true;
    }

    private void SyncSettingsFromIdentity()
    {
        if (!string.IsNullOrWhiteSpace(_deviceIdentity.DeviceId))
        {
            _appSettings.DeviceId = _deviceIdentity.DeviceId;
        }

        if (!string.IsNullOrWhiteSpace(_deviceIdentity.DeviceKey))
        {
            _appSettings.DeviceKey = _deviceIdentity.DeviceKey;
        }

        _appSettings.StoreName = _deviceIdentity.StoreName;
        _appSettings.Location = _deviceIdentity.Location;
        _appSettings.BackendBaseUrl = _deviceIdentity.BackendBaseUrl;
    }

    private void SyncIdentityToSettings()
    {
        _appSettings.DeviceId = _deviceIdentity.DeviceId;
        _appSettings.DeviceKey = _deviceIdentity.DeviceKey;
        _appSettings.StoreName = _deviceIdentity.StoreName;
        _appSettings.Location = _deviceIdentity.Location;
        _appSettings.BackendBaseUrl = _deviceIdentity.BackendBaseUrl;
    }

    private void SaveSettings()
    {
        try
        {
            _settingsService.Save(_appSettings);
            _deviceIdentityService.Save(_deviceIdentity);
        }
        catch (Exception ex)
        {
            _ = _loggingService.LogErrorAsync("Settings", "SettingsSaveError", "Config", ex.Message);
        }
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        WindowState = FormWindowState.Minimized;
    }

    private void RestoreFromTray()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = FormWindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
    }

    private void ShowTrayNotification(string title, string message)
    {
        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = message;
        _notifyIcon.BalloonTipIcon = ToolTipIcon.Info;
        _notifyIcon.ShowBalloonTip(3000);
    }

    private void UpdateStatus(string message)
    {
        lblStatus.Text = message;
    }

    private void SafeUpdateStatus(string message)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(new Action(() => UpdateStatus(message)));
            return;
        }

        UpdateStatus(message);
    }

    private void ShowError(string message)
    {
        UpdateStatus(message);
        MessageBox.Show(this, message, "MiniGuard", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private static ScanResult CreateErrorResult(string filePath, string source, string details)
    {
        return new ScanResult
        {
            FileName = Path.GetFileName(filePath),
            FullPath = filePath,
            Extension = Path.GetExtension(filePath),
            Sha256 = string.Empty,
            Status = "Unknown",
            SizeBytes = 0,
            Source = source,
            DetectedAt = DateTime.Now,
            Severity = "Warning"
        };
    }
}
