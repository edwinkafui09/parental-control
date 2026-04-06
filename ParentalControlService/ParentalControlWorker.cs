namespace ParentalControlService;

/// <summary>
/// Background worker that runs as a Windows Service to block adult content.
/// </summary>
public class ParentalControlWorker : BackgroundService
{
    private readonly ILogger<ParentalControlWorker> _logger;
    private readonly HostsFileManager _hostsManager;
    private readonly BlocklistManager _blocklistManager;
    private readonly ConfigManager _configManager;

    private bool _lastBlockingState = false;
    private AppStats _stats = new();

    // How often to check config for changes (30 seconds)
    private static readonly TimeSpan ConfigCheckInterval = TimeSpan.FromSeconds(30);

    public ParentalControlWorker(
        ILogger<ParentalControlWorker> logger,
        HostsFileManager hostsManager,
        BlocklistManager blocklistManager,
        ConfigManager configManager)
    {
        _logger = logger;
        _hostsManager = hostsManager;
        _blocklistManager = blocklistManager;
        _configManager = configManager;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Parental Control Service starting...");

        // Load the domain blocklist
        _blocklistManager.Load();
        _logger.LogInformation("Loaded {Count} blocked domains", _blocklistManager.Count);

        // Initialize stats
        _stats = _configManager.LoadStats();
        _stats.ServiceStartTime = DateTime.UtcNow;
        _stats.TotalDomainsBlocked = _blocklistManager.Count;
        _configManager.SaveStats(_stats);

        // Apply initial state from config
        var config = _configManager.LoadConfig();
        ApplyBlockingState(config.BlockingEnabled);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Re-check config periodically so the UI can toggle blocking
                config = _configManager.LoadConfig();

                if (config.BlockingEnabled != _lastBlockingState)
                {
                    _logger.LogInformation(
                        "Blocking state changed to: {State}",
                        config.BlockingEnabled ? "enabled" : "disabled");
                    ApplyBlockingState(config.BlockingEnabled);
                }

                await Task.Delay(ConfigCheckInterval, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when stopping
        }

        _logger.LogInformation("Parental Control Service stopping...");
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Parental Control Service stopping - removing hosts file entries");

        try
        {
            _hostsManager.RemoveBlocklist();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing blocklist during shutdown");
        }

        return base.StopAsync(cancellationToken);
    }

    private void ApplyBlockingState(bool enable)
    {
        try
        {
            if (enable)
            {
                _hostsManager.ApplyBlocklist(_blocklistManager.BlockedDomains);
                _stats.BlockAttempts++;
                _stats.LastBlockTime = DateTime.UtcNow;
                _configManager.SaveStats(_stats);
                _logger.LogInformation("Content blocking ENABLED ({Count} domains)", _blocklistManager.Count);
            }
            else
            {
                _hostsManager.RemoveBlocklist();
                _logger.LogInformation("Content blocking DISABLED");
            }

            _lastBlockingState = enable;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply blocking state");
        }
    }
}
