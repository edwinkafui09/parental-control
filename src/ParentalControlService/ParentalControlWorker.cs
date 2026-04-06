using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ParentalControl.Core.Services;

namespace ParentalControlService;

/// <summary>
/// Background worker that keeps the hosts file up-to-date and periodically
/// verifies that the parental-control entries are still intact.
/// </summary>
public class ParentalControlWorker : BackgroundService
{
    private readonly ILogger<ParentalControlWorker> _logger;
    private readonly BlocklistManager _blocklistManager;
    private readonly EnhancedHostsFileManager _hostsManager;
    private readonly BlockingReport _report;

    // Check interval – every 60 seconds
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(60);

    public ParentalControlWorker(
        ILogger<ParentalControlWorker> logger,
        BlocklistManager blocklistManager,
        EnhancedHostsFileManager hostsManager,
        BlockingReport report)
    {
        _logger = logger;
        _blocklistManager = blocklistManager;
        _hostsManager = hostsManager;
        _report = report;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Parental Control Service starting.");

        // Initial hosts-file update on startup
        await ApplyBlocklistAsync();

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(CheckInterval, stoppingToken);

            // Verify the hosts file is still intact (it may be edited manually)
            try
            {
                var domains = _blocklistManager.LoadBlocklist();
                _hostsManager.VerifyAndRepairHostsFile(domains);
                _logger.LogDebug("Hosts file verified – {Count} domains enforced.", domains.Count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error during hosts-file verification.");
            }
        }

        _logger.LogInformation("Parental Control Service stopping.");
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Parental Control Service is starting.");
        await base.StartAsync(cancellationToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Parental Control Service is stopping.");
        _report.SaveHistory();
        await base.StopAsync(cancellationToken);
    }

    private async Task ApplyBlocklistAsync()
    {
        try
        {
            var domains = await Task.Run(() => _blocklistManager.LoadBlocklist());
            _logger.LogInformation(
                "Loaded blocklist with {Count} domains. Updating hosts file…", domains.Count);

            await Task.Run(() => _hostsManager.UpdateHostsFile(domains));

            _logger.LogInformation("Hosts file updated successfully.");

            // Log category statistics
            foreach (var (category, count) in _blocklistManager.GetCategoryStats())
                _logger.LogInformation("  Category '{Category}': {Count} domains", category, count);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex,
                "Access denied when updating hosts file. " +
                "Please run the service as Administrator (Windows) or root (Linux).");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply blocklist.");
        }
    }
}
