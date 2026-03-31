namespace HysBackend.Models.Responses;

public sealed class RegisterDeviceResponse
{
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceKey { get; set; } = string.Empty;
}
