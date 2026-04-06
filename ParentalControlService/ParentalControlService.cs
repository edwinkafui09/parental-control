using System;
using System.ServiceProcess;
using System.IO;
using System.Runtime.Versioning;

[SupportedOSPlatform("windows")]
public class ParentalControlService : ServiceBase
{
    private System.Timers.Timer? _timer;
    private readonly HostsFileManager _hostsManager;
    private readonly BlocklistManager _blocklistManager;
    private readonly ContentAnalyzer _contentAnalyzer;
    private readonly BlockingReport _blockingReport;
    private readonly string _logPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "ParentalControl", "logs.txt");

    public ParentalControlService()
    {
        ServiceName = "ParentalControlService";
        CanStop = true;
        CanPauseAndContinue = false;
        AutoLog = false;

        _hostsManager = new HostsFileManager();
        _blocklistManager = new BlocklistManager();
        _contentAnalyzer = new ContentAnalyzer();
        _blockingReport = new BlockingReport();
    }

    protected override void OnStart(string[] args)
    {
        try
        {
            WriteLog("Service starting...");
            _blocklistManager.Load();

            _timer = new System.Timers.Timer(60000);
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
            _timer.Start();

            WriteLog("Service started successfully.");
        }
        catch (Exception ex)
        {
            WriteLog($"Error starting service: {ex.Message}");
            throw;
        }
    }

    protected override void OnStop()
    {
        try
        {
            WriteLog("Service stopping...");
            _timer?.Stop();
            _timer?.Dispose();
            WriteLog("Service stopped.");
        }
        catch (Exception ex)
        {
            WriteLog($"Error stopping service: {ex.Message}");
        }
    }

    private void OnTimerElapsed(object? sender, System.Timers.ElapsedEventArgs e)
    {
        try
        {
            var domains = _blocklistManager.GetBlockedDomains();
            foreach (var domain in domains)
            {
                if (_contentAnalyzer.ShouldBlock(domain))
                {
                    _hostsManager.BlockDomain(domain);
                    _blockingReport.LogBlocked(domain);
                }
            }
        }
        catch (Exception ex)
        {
            WriteLog($"Error in timer: {ex.Message}");
        }
    }

    private void WriteLog(string message)
    {
        try
        {
            var logDir = Path.GetDirectoryName(_logPath);
            if (logDir != null && !Directory.Exists(logDir))
                Directory.CreateDirectory(logDir);

            File.AppendAllText(_logPath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
        }
        catch
        {
            // Ignore logging errors
        }
    }

    [SupportedOSPlatform("windows")]
    public static void RunAsService()
    {
        ServiceBase.Run(new ParentalControlService());
    }
}
