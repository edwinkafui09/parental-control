using System.Security.Cryptography;
using System.Text;
using System.Windows;
using Microsoft.Extensions.Logging.Abstractions;
using ParentalControlService;

namespace ParentalControlUI;

public partial class MainWindow : Window
{
    private readonly ServiceManager _serviceManager;
    private readonly ConfigManager _configManager;

    public MainWindow()
    {
        InitializeComponent();

        _serviceManager = new ServiceManager();
        _configManager = new ConfigManager(NullLogger<ConfigManager>.Instance);

        Loaded += (_, _) => RefreshAll();
    }

    private void RefreshAll()
    {
        RefreshServiceStatus();
        RefreshStats();
    }

    private void RefreshServiceStatus()
    {
        var status = _serviceManager.GetServiceStatus();
        bool isRunning = status == ServiceStatus.Running;
        bool isStopped = status == ServiceStatus.Stopped || status == ServiceStatus.NotInstalled;

        ServiceStatusText.Text = $"Service: {status}";
        ServiceStatusText.Foreground = isRunning
            ? System.Windows.Media.Brushes.Green
            : System.Windows.Media.Brushes.Red;

        var config = _configManager.LoadConfig();
        BlockingStatusText.Text = config.BlockingEnabled
            ? "Content blocking is ACTIVE"
            : "Content blocking is INACTIVE";
        BlockingStatusText.Foreground = config.BlockingEnabled
            ? System.Windows.Media.Brushes.Green
            : System.Windows.Media.Brushes.OrangeRed;

        StartServiceButton.IsEnabled = isStopped;
        StopServiceButton.IsEnabled = isRunning;
        EnableButton.IsEnabled = isRunning && !config.BlockingEnabled;
        DisableButton.IsEnabled = isRunning && config.BlockingEnabled;
    }

    private void RefreshStats()
    {
        var stats = _configManager.LoadStats();
        DomainsBlockedText.Text = stats.TotalDomainsBlocked.ToString("N0");
        BlockAttemptsText.Text = stats.BlockAttempts.ToString("N0");
        LastBlockTimeText.Text = stats.LastBlockTime == default
            ? "Never"
            : stats.LastBlockTime.ToLocalTime().ToString("g");

        var uptime = stats.ServiceStartTime == default
            ? TimeSpan.Zero
            : DateTime.UtcNow - stats.ServiceStartTime;
        UptimeText.Text = uptime.TotalSeconds < 1 ? "—" : FormatUptime(uptime);
    }

    private static string FormatUptime(TimeSpan uptime)
    {
        if (uptime.TotalDays >= 1)
            return $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m";
        if (uptime.TotalHours >= 1)
            return $"{uptime.Hours}h {uptime.Minutes}m";
        return $"{uptime.Minutes}m {uptime.Seconds}s";
    }

    private void StartService_Click(object sender, RoutedEventArgs e)
    {
        SetStatus("Starting service...", false);
        bool success = _serviceManager.StartService();
        SetStatus(success ? "Service started successfully." : "Failed to start service. Run as Administrator.", !success);
        RefreshAll();
    }

    private void StopService_Click(object sender, RoutedEventArgs e)
    {
        SetStatus("Stopping service...", false);
        bool success = _serviceManager.StopService();
        SetStatus(success ? "Service stopped." : "Failed to stop service. Run as Administrator.", !success);
        RefreshAll();
    }

    private void EnableBlocking_Click(object sender, RoutedEventArgs e)
    {
        var config = _configManager.LoadConfig();
        config.BlockingEnabled = true;
        config.LastUpdated = DateTime.UtcNow;
        _configManager.SaveConfig(config);
        SetStatus("Content blocking enabled. Changes will apply within 30 seconds.", false);
        RefreshAll();
    }

    private void DisableBlocking_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Are you sure you want to disable adult content blocking?",
            "Confirm Disable",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        var config = _configManager.LoadConfig();
        config.BlockingEnabled = false;
        config.LastUpdated = DateTime.UtcNow;
        _configManager.SaveConfig(config);
        SetStatus("Content blocking disabled. Changes will apply within 30 seconds.", false);
        RefreshAll();
    }

    private void UpdatePassword_Click(object sender, RoutedEventArgs e)
    {
        string newPassword = NewPasswordBox.Password;
        string confirmPassword = ConfirmPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            SetStatus("New password cannot be empty.", true);
            return;
        }

        if (newPassword.Length < 6)
        {
            SetStatus("Password must be at least 6 characters.", true);
            return;
        }

        if (newPassword != confirmPassword)
        {
            SetStatus("Passwords do not match.", true);
            return;
        }

        var config = _configManager.LoadConfig();
        config.PasswordHash = HashPassword(newPassword);
        config.LastUpdated = DateTime.UtcNow;
        _configManager.SaveConfig(config);

        NewPasswordBox.Clear();
        ConfirmPasswordBox.Clear();
        SetStatus("Password updated successfully.", false);
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshAll();
        SetStatus("Statistics refreshed.", false);
    }

    private void SetStatus(string message, bool isError)
    {
        StatusMessageText.Text = message;
        StatusMessageText.Foreground = isError
            ? System.Windows.Media.Brushes.Red
            : System.Windows.Media.Brushes.Green;
    }

    private static string HashPassword(string password)
    {
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
