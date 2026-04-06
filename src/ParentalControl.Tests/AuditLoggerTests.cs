using ParentalControlCore;
using ParentalControlCore.Models;

namespace ParentalControl.Tests;

public class AuditLoggerTests
{
    [Fact]
    public void Log_FilterResult_CreatesLogEntry()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var logger = new AuditLogger(logDirectory: tmpDir, useEventLog: false);
            var result = FilterResult.Blocked("example.com", "Static blocklist", layer: 1);

            logger.Log(result);

            var entries = logger.GetRecentEntries(10);
            Assert.Single(entries);
            Assert.Equal("example.com", entries[0].Domain);
            Assert.True(entries[0].Blocked);
            Assert.Equal(1, entries[0].Layer);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, recursive: true);
        }
    }

    [Fact]
    public void GetRecentEntries_ReturnsAllLogged()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        try
        {
            var logger = new AuditLogger(logDirectory: tmpDir, useEventLog: false);
            logger.Log(FilterResult.Blocked("bad.com", "test", layer: 1));
            logger.Log(FilterResult.Allowed("good.com"));

            var entries = logger.GetRecentEntries(10);
            Assert.Equal(2, entries.Count);
        }
        finally
        {
            if (Directory.Exists(tmpDir)) Directory.Delete(tmpDir, recursive: true);
        }
    }
}
