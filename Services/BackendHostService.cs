using MiniGuard.Utils;
using System.Diagnostics;
using System.Net.Sockets;

namespace MiniGuard.Services;

public sealed class BackendHostService
{
    private readonly LoggingService _loggingService;
    private readonly SemaphoreSlim _startGate = new(1, 1);

    public BackendHostService(LoggingService loggingService)
    {
        _loggingService = loggingService;
    }

    public async Task EnsureRunningAsync(string backendBaseUrl, CancellationToken cancellationToken = default)
    {
        if (!IsLocalhostUrl(backendBaseUrl))
        {
            return;
        }

        if (await IsReachableAsync(backendBaseUrl, cancellationToken))
        {
            return;
        }

        await _startGate.WaitAsync(cancellationToken);
        try
        {
            if (await IsReachableAsync(backendBaseUrl, cancellationToken))
            {
                return;
            }

            string? backendExecutable = ResolveBackendExecutablePath();
            if (string.IsNullOrWhiteSpace(backendExecutable) || !File.Exists(backendExecutable))
            {
                await _loggingService.LogErrorAsync("Backend", "BackendExecutableMissing", backendBaseUrl, "HysBackend executable could not be found.", cancellationToken);
                return;
            }

            string backendDataDirectory = AppPaths.BackendDirectory;

            var startInfo = new ProcessStartInfo
            {
                FileName = backendExecutable,
                Arguments = $"--urls \"{backendBaseUrl}\"",
                WorkingDirectory = Path.GetDirectoryName(backendExecutable) ?? AppContext.BaseDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            startInfo.Environment["MINIGUARD_BACKEND_DATA_DIR"] = backendDataDirectory;

            Process.Start(startInfo);

            for (int attempt = 0; attempt < 10; attempt++)
            {
                await Task.Delay(500, cancellationToken);
                if (await IsReachableAsync(backendBaseUrl, cancellationToken))
                {
                    await _loggingService.LogAsync("Backend", "BackendStarted", new { backendBaseUrl, backendExecutable }, cancellationToken);
                    return;
                }
            }

            await _loggingService.LogErrorAsync("Backend", "BackendStartupTimeout", backendBaseUrl, "Backend process started but did not become reachable in time.", cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await _loggingService.LogErrorAsync("Backend", "BackendStartupError", backendBaseUrl, ex.Message, cancellationToken);
        }
        finally
        {
            _startGate.Release();
        }
    }

    private static async Task<bool> IsReachableAsync(string backendBaseUrl, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(backendBaseUrl, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        try
        {
            using var tcpClient = new TcpClient();
            await tcpClient.ConnectAsync(uri.Host, uri.Port, cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsLocalhostUrl(string backendBaseUrl)
    {
        if (!Uri.TryCreate(backendBaseUrl, UriKind.Absolute, out Uri? uri))
        {
            return false;
        }

        return uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
               uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
               uri.Host.Equals("::1", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ResolveBackendExecutablePath()
    {
        string deployedBackend = Path.Combine(AppContext.BaseDirectory, "Backend", "HysBackend.exe");
        if (File.Exists(deployedBackend))
        {
            return deployedBackend;
        }

        string developmentBackend = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "HysBackend", "bin", "Debug", "net8.0", "HysBackend.exe"));
        if (File.Exists(developmentBackend))
        {
            return developmentBackend;
        }

        return null;
    }
}
