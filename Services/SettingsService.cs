using MiniGuard.Models;
using MiniGuard.Utils;
using System.Text.Json;

namespace MiniGuard.Services;

public sealed class SettingsService
{
    private readonly string _configDirectory;
    private readonly string _settingsFilePath;
    private readonly string _defaultsFilePath;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public SettingsService()
    {
        _configDirectory = AppPaths.ConfigDirectory;
        _settingsFilePath = Path.Combine(_configDirectory, "settings.json");
        _defaultsFilePath = Path.Combine(AppContext.BaseDirectory, "Config", "settings.defaults.json");
        Directory.CreateDirectory(_configDirectory);
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsFilePath))
            {
                AppSettings defaults = LoadInstallDefaults() ?? CreateDefaultSettings();
                Save(defaults);
                return defaults;
            }

            string json = File.ReadAllText(_settingsFilePath);
            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);

            if (settings is null)
            {
                settings = CreateDefaultSettings();
            }

            Normalize(settings);
            Save(settings);
            return settings;
        }
        catch
        {
            AppSettings defaults = LoadInstallDefaults() ?? CreateDefaultSettings();
            Save(defaults);
            return defaults;
        }
    }

    public void Save(AppSettings settings)
    {
        Normalize(settings);
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_settingsFilePath, json);
    }

    private static AppSettings CreateDefaultSettings()
    {
        var settings = new AppSettings
        {
            AutoQuarantineMalicious = true,
            StartWithWindows = true,
            StartAgentOnLaunch = true
        };

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        if (!string.IsNullOrWhiteSpace(desktop))
        {
            settings.WatchedFolders.Add(desktop);
        }

        if (!string.IsNullOrWhiteSpace(downloads))
        {
            settings.WatchedFolders.Add(downloads);
        }

        if (!string.IsNullOrWhiteSpace(documents))
        {
            settings.WatchedFolders.Add(documents);
        }

        return settings;
    }

    private AppSettings? LoadInstallDefaults()
    {
        try
        {
            if (!File.Exists(_defaultsFilePath))
            {
                return null;
            }

            string json = File.ReadAllText(_defaultsFilePath);
            AppSettings? defaults = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (defaults is null)
            {
                return null;
            }

            Normalize(defaults);
            return defaults;
        }
        catch
        {
            return null;
        }
    }

    private static void Normalize(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BackendBaseUrl))
        {
            settings.BackendBaseUrl = "http://localhost:5055";
        }

        if (string.IsNullOrWhiteSpace(settings.StoreName))
        {
            settings.StoreName = "HYS Main Store";
        }

        if (string.IsNullOrWhiteSpace(settings.Location))
        {
            settings.Location = Environment.MachineName;
        }

        settings.WatchedFolders = settings.WatchedFolders
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (settings.WatchedFolders.Count == 0)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            if (!string.IsNullOrWhiteSpace(desktop))
            {
                settings.WatchedFolders.Add(desktop);
            }

            if (!string.IsNullOrWhiteSpace(downloads))
            {
                settings.WatchedFolders.Add(downloads);
            }

            if (!string.IsNullOrWhiteSpace(documents))
            {
                settings.WatchedFolders.Add(documents);
            }
        }
    }
}
