using HysBackend.Models.Requests;
using HysBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace HysBackend.Controllers;

[ApiController]
[Route("api/miniguard")]
public sealed class MiniGuardApiController : ControllerBase
{
    private readonly MiniGuardStoreService _storeService;
    private readonly NetworkStatusService _networkStatusService;

    public MiniGuardApiController(MiniGuardStoreService storeService, NetworkStatusService networkStatusService)
    {
        _storeService = storeService;
        _networkStatusService = networkStatusService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDeviceRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var response = await _storeService.RegisterDeviceAsync(request);
        return Ok(response);
    }

    [HttpPost("heartbeat")]
    public async Task<IActionResult> Heartbeat([FromHeader(Name = "X-Device-Key")] string? deviceKey, [FromBody] HeartbeatRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(deviceKey))
        {
            return Unauthorized(new { message = "deviceKey is required." });
        }

        bool ok = await _storeService.ProcessHeartbeatAsync(deviceKey, request);
        if (!ok)
        {
            return Unauthorized(new { message = "Invalid device identity." });
        }

        return Ok(_networkStatusService.CreateHeartbeatResponse());
    }

    [HttpPost("event")]
    public async Task<IActionResult> SecurityEvent([FromHeader(Name = "X-Device-Key")] string? deviceKey, [FromBody] SendSecurityEventRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (string.IsNullOrWhiteSpace(deviceKey))
        {
            return Unauthorized(new { message = "deviceKey is required." });
        }

        bool ok = await _storeService.AddSecurityEventAsync(deviceKey, request);
        if (!ok)
        {
            return Unauthorized(new { message = "Invalid device identity." });
        }

        return Ok(new { ok = true });
    }

    [HttpGet("devices")]
    public async Task<IActionResult> Devices()
    {
        var devices = await _storeService.GetDevicesAsync();
        return Ok(_networkStatusService.CreateDeviceListResponse(devices));
    }

    [HttpGet("devices/{id}/events")]
    public async Task<IActionResult> DeviceEvents(string id)
    {
        var events = await _storeService.GetEventsByDeviceAsync(id);
        return Ok(events);
    }

    [HttpPost("settings")]
    public IActionResult Settings()
    {
        return Ok(new { ok = true, message = "Reserved for future remote settings sync." });
    }
}
