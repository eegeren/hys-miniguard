using System.ComponentModel.DataAnnotations;

namespace HysBackend.Models.Requests;

public sealed class RegisterDeviceRequest
{
    [Required]
    public string DeviceName { get; set; } = string.Empty;

    [Required]
    public string Hostname { get; set; } = string.Empty;

    public string StoreName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    [Required]
    public string OperatingSystem { get; set; } = string.Empty;

    [Required]
    public string AppVersion { get; set; } = string.Empty;

    public bool AutoQuarantineEnabled { get; set; }
}
