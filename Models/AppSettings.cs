namespace MiniGuard.Models;

public sealed class AppSettings
{
    public bool AutoQuarantineMalicious { get; set; }

    public bool StartWithWindows { get; set; }

    public bool StartAgentOnLaunch { get; set; } = true;

    public List<string> WatchedFolders { get; set; } = new();

    public string BackendBaseUrl { get; set; } = "http://localhost:5055";

    public string StoreName { get; set; } = "HYS Main Store";

    public string Location { get; set; } = Environment.MachineName;

    public string DeviceId { get; set; } = string.Empty;

    public string DeviceKey { get; set; } = string.Empty;

    public DateTime? LastSuccessfulHeartbeatAt { get; set; }
}
