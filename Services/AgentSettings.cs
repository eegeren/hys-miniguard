namespace MiniGuard.Services;

public sealed class AgentSettings
{
    public bool AutoQuarantineMalicious { get; set; }

    public List<string> WatchedFolders { get; } = new();
}
