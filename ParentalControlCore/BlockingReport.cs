using System;
using System.IO;

public class BlockingReport
{
    private readonly string _reportPath;

    public BlockingReport()
    {
        _reportPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ParentalControl", "blocking-report.csv");
    }

    public void LogBlocked(string domain)
    {
        try
        {
            var dir = Path.GetDirectoryName(_reportPath);
            if (dir != null && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            if (!File.Exists(_reportPath))
                File.AppendAllText(_reportPath, "Timestamp,Domain" + Environment.NewLine);

            File.AppendAllText(_reportPath,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss},{domain}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // Ignore errors
        }
    }
}
