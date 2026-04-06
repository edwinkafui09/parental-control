using ParentalControlCore;

namespace ParentalControlService;

/// <summary>
/// Background worker that:
///   1. Applies the blocklist to the hosts file on startup.
///   2. Periodically refreshes the hosts file (every 5 minutes).
///   3. Scans for circumvention attempts every 60 seconds.
/// </summary>
public class Worker : BackgroundService
{
    private static readonly TimeSpan HostsRefreshInterval       = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CircumventionScanInterval  = TimeSpan.FromSeconds(60);

    private readonly ILogger<Worker>        _logger;
    private readonly BlocklistManager       _blocklist;
    private readonly HostsFileManager       _hostsManager;
    private readonly CircumventionDetector  _circumventionDetector;

    private DateTime _lastHostsRefresh      = DateTime.MinValue;
    private DateTime _lastCircumventionScan = DateTime.MinValue;

    public Worker(
        ILogger<Worker>        logger,
        BlocklistManager       blocklist,
        HostsFileManager       hostsManager,
        CircumventionDetector  circumventionDetector)
    {
        _logger                = logger;
        _blocklist             = blocklist;
        _hostsManager          = hostsManager;
        _circumventionDetector = circumventionDetector;

        _circumventionDetector.CircumventionDetected += OnCircumventionDetected;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ParentalControl Service starting.");
        ApplyHostsFile();

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;

            if (now - _lastHostsRefresh >= HostsRefreshInterval)
            {
                ApplyHostsFile();
                _lastHostsRefresh = now;
            }

            if (OperatingSystem.IsWindows() && now - _lastCircumventionScan >= CircumventionScanInterval)
            {
                RunCircumventionScan();
                _lastCircumventionScan = now;
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }

        _logger.LogInformation("ParentalControl Service stopping.");
    }

    private void ApplyHostsFile()
    {
        try
        {
            var domains = _blocklist.GetAll().Select(s => s.Domain);
            _hostsManager.ApplyBlocklist(domains);
            _logger.LogInformation("Hosts file refreshed.");
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Cannot update hosts file – service must run as Administrator.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing hosts file.");
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void RunCircumventionScan()
    {
        try
        {
            var issues = _circumventionDetector.Scan();
            if (issues.Count > 0)
            {
                _logger.LogWarning("Circumvention scan found {Count} issue(s).", issues.Count);
                // Re-apply hosts file to counter any changes the user may have made.
                ApplyHostsFile();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Circumvention scan error.");
        }
    }

    private void OnCircumventionDetected(object? sender, string issue)
    {
        _logger.LogWarning("CIRCUMVENTION ATTEMPT: {Issue}", issue);
        ApplyHostsFile();
    }

    public override void Dispose()
    {
        _circumventionDetector.CircumventionDetected -= OnCircumventionDetected;
        base.Dispose();
    }
}

