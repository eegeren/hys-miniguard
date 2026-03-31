namespace HysBackend.Models;

public sealed class DataStore
{
    public List<Device> Devices { get; set; } = new();
    public List<SecurityEvent> SecurityEvents { get; set; } = new();
}
