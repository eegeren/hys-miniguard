using HysBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace HysBackend.Controllers;

public sealed class AdminController : Controller
{
    private readonly MiniGuardAdminService _adminService;

    public AdminController(MiniGuardAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("/admin/miniguard")]
    public async Task<IActionResult> Index(string? q, string? status, string? recent = "All", string? result = "All")
    {
        var viewModel = await _adminService.BuildMonitorViewModelAsync(q, status, recent, result);
        return View(viewModel);
    }

    [HttpGet("/admin/miniguard/device/{id}")]
    public async Task<IActionResult> Device(string id)
    {
        var viewModel = await _adminService.BuildDeviceDetailsViewModelAsync(id);
        if (viewModel is null)
        {
            return NotFound();
        }

        return View(viewModel);
    }
}
