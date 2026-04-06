using System.Text.Json;

namespace ParentalControlService;

/// <summary>
/// Manages the application configuration shared between service and UI.
/// </summary>
public class ConfigManager
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "ParentalControl");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");
    private static readonly string StatsPath = Path.Combine(ConfigDir, "stats.json");

    private readonly ILogger<ConfigManager> _logger;

    public ConfigManager(ILogger<ConfigManager> logger)
    {
        _logger = logger;
        EnsureDirectoryExists();
    }

    private void EnsureDirectoryExists()
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create config directory {Dir}", ConfigDir);
        }
    }

    public AppConfig LoadConfig()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load config");
        }

        return new AppConfig();
    }

    public void SaveConfig(AppConfig config)
    {
        try
        {
            EnsureDirectoryExists();
            string json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save config");
        }
    }

    public AppStats LoadStats()
    {
        try
        {
            if (File.Exists(StatsPath))
            {
                string json = File.ReadAllText(StatsPath);
                return JsonSerializer.Deserialize<AppStats>(json) ?? new AppStats();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load stats");
        }

        return new AppStats();
    }

    public void SaveStats(AppStats stats)
    {
        try
        {
            EnsureDirectoryExists();
            string json = JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(StatsPath, json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save stats");
        }
    }
}

public class AppConfig
{
    public bool BlockingEnabled { get; set; } = true;
    public string PasswordHash { get; set; } = "240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9"; // admin123
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}

public class AppStats
{
    public int TotalDomainsBlocked { get; set; }
    public int BlockAttempts { get; set; }
    public DateTime LastBlockTime { get; set; }
    public DateTime ServiceStartTime { get; set; } = DateTime.UtcNow;
}
