using System.IO;
using System.Windows;
using Microsoft.Win32;
using ParentalControlCore;
using ParentalControlCore.Models;

namespace ParentalControlUI;

/// <summary>
/// Code-behind for the main dashboard window.
/// Instantiates the core services directly (no DI host) for the UI process.
/// </summary>
public partial class MainWindow : Window
{
    private readonly BlocklistManager      _blocklist;
    private readonly ContentAnalyzer       _analyzer;
    private readonly AuditLogger           _auditLogger;
    private readonly HostsFileManager      _hostsManager;
    private readonly BlockingReport        _report;
    private readonly ContentFilterService  _filterService;
    private readonly CircumventionDetector _circumventionDetector;

    // Simple view model for the audit grid
    private sealed record AuditRow(
        DateTime Timestamp, string Action, string Domain,
        string Reason, int Layer, double Confidence);

    public MainWindow()
    {
        InitializeComponent();

        _blocklist             = new BlocklistManager();
        _analyzer              = new ContentAnalyzer();
        _auditLogger           = new AuditLogger();
        _hostsManager          = new HostsFileManager();
        _report                = new BlockingReport(_auditLogger);
        _filterService         = new ContentFilterService(_blocklist, _analyzer, _auditLogger);
        _circumventionDetector = new CircumventionDetector();

        LoadBlocklist();
        RefreshDashboard();
        RefreshAuditLog();
    }

    // ── Dashboard ─────────────────────────────────────────────────────────────

    private void RefreshDashboard()
    {
        TotalBlockedText.Text  = _blocklist.GetAll().Count.ToString();
        RecentEventsText.Text  = _auditLogger.GetRecentEntries(50)
                                    .Count(e => e.Blocked).ToString();
    }

    private async void OnCheckDomain(object sender, RoutedEventArgs e)
    {
        var domain = CheckDomainBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(domain))
        {
            CheckResultText.Text       = "Please enter a domain.";
            CheckResultText.Foreground = System.Windows.Media.Brushes.Gray;
            return;
        }

        var result = await _filterService.EvaluateDomainAsync(domain);
        if (result.IsBlocked)
        {
            CheckResultText.Text       = $"🚫 BLOCKED – {result.Reason} (layer {result.Layer})";
            CheckResultText.Foreground = System.Windows.Media.Brushes.Red;
        }
        else
        {
            CheckResultText.Text       = "✅ ALLOWED – No issues detected";
            CheckResultText.Foreground = System.Windows.Media.Brushes.Green;
        }

        RefreshDashboard();
        RefreshAuditLog();
    }

    private void OnRefreshHosts(object sender, RoutedEventArgs e)
    {
        try
        {
            var domains = _blocklist.GetAll().Select(s => s.Domain);
            _hostsManager.ApplyBlocklist(domains);
            MessageBox.Show("Hosts file refreshed successfully.", "Done",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Cannot write hosts file. Run the application as Administrator.",
                "Permission Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnExportReport(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter   = "CSV files (*.csv)|*.csv",
            FileName = $"ParentalControl-Report-{DateTime.Now:yyyy-MM-dd}.csv"
        };
        if (dlg.ShowDialog() != true) return;

        File.WriteAllText(dlg.FileName, _report.ExportCsv());
        MessageBox.Show($"Report saved to {dlg.FileName}", "Exported",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnScanCircumvention(object sender, RoutedEventArgs e)
    {
        if (!OperatingSystem.IsWindows())
        {
            MessageBox.Show("Circumvention scanning is only supported on Windows.");
            return;
        }

        var issues = _circumventionDetector.Scan();
        if (issues.Count == 0)
            MessageBox.Show("✅ No circumvention attempts detected.", "Scan Complete",
                MessageBoxButton.OK, MessageBoxImage.Information);
        else
            MessageBox.Show($"⚠️ Detected {issues.Count} issue(s):\n\n{string.Join('\n', issues)}",
                "Circumvention Detected!", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    // ── Blocklist tab ─────────────────────────────────────────────────────────

    private void LoadBlocklist()
    {
        BlocklistView.Items.Clear();
        foreach (var site in _blocklist.GetAll().OrderBy(s => s.Domain))
            BlocklistView.Items.Add($"{site.Domain}  [{(site.IsUserAdded ? "user" : "default")}]");
    }

    private void OnAddDomain(object sender, RoutedEventArgs e)
    {
        var domain = AddDomainBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(domain)) return;

        _blocklist.AddUserDomain(domain);
        AddDomainBox.Clear();
        LoadBlocklist();
        RefreshDashboard();
    }

    private void OnRemoveDomain(object sender, RoutedEventArgs e)
    {
        if (BlocklistView.SelectedItem is not string selected) return;
        var domain = selected.Split(' ')[0];
        if (!_blocklist.RemoveUserDomain(domain))
        {
            MessageBox.Show("Only user-added domains can be removed.", "Cannot Remove",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        LoadBlocklist();
        RefreshDashboard();
    }

    // ── Audit log tab ─────────────────────────────────────────────────────────

    private void OnRefreshLog(object sender, RoutedEventArgs e) => RefreshAuditLog();

    private void RefreshAuditLog()
    {
        var rows = _auditLogger.GetRecentEntries(200)
            .Select(e => new AuditRow(
                e.Timestamp,
                e.Blocked ? "BLOCKED" : "ALLOWED",
                e.Domain, e.Reason, e.Layer, e.ConfidenceScore))
            .ToList();

        AuditGrid.ItemsSource = rows;
    }

    // ── Settings tab ──────────────────────────────────────────────────────────

    private void OnSaveSettings(object sender, RoutedEventArgs e)
    {
        // Persist settings (simplified – in production use ProtectedData)
        var key = GoogleApiKeyBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(key))
        {
            var settingsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "ParentalControl");
            Directory.CreateDirectory(settingsDir);
            File.WriteAllText(Path.Combine(settingsDir, "settings.cfg"), key);
        }

        MessageBox.Show("Settings saved.", "Saved",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
