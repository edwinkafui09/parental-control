using System;
using System.IO;
using System.Linq;
using ParentalControl.Core.Services;

namespace ParentalControlUI;

/// <summary>
/// Interactive console management UI for the Parental Control system.
/// Provides menus for managing blocklists, viewing reports, and testing URLs.
/// </summary>
internal class Program
{
    private static BlocklistManager _blocklistManager = null!;
    private static ContentAnalyzer _contentAnalyzer = null!;
    private static BlockingReport _report = null!;

    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        _blocklistManager = new BlocklistManager();
        _contentAnalyzer = new ContentAnalyzer(_blocklistManager);
        _report = new BlockingReport();

        PrintBanner();

        bool running = true;
        while (running)
        {
            PrintMainMenu();
            var choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            running = choice switch
            {
                "1" => ShowStatistics(),
                "2" => ManageDomains(),
                "3" => TestUrl(),
                "4" => ShowBlockedHistory(),
                "5" => ShowReport(),
                "6" => ManageCategories(),
                "7" => ImportBlocklist(),
                "0" => Exit(),
                _ => UnknownOption(),
            };
        }
    }

    // ── Banner & menus ───────────────────────────────────────────────────────

    static void PrintBanner()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(@"
 ╔═══════════════════════════════════════════════╗
 ║      🛡  PARENTAL CONTROL MANAGER  🛡          ║
 ║   Comprehensive Adult Content Blocking        ║
 ╚═══════════════════════════════════════════════╝");
        Console.ResetColor();
    }

    static void PrintMainMenu()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("─────────────────────────────────────────────────");
        Console.WriteLine("  MAIN MENU");
        Console.WriteLine("─────────────────────────────────────────────────");
        Console.ResetColor();
        Console.WriteLine("  1. View statistics");
        Console.WriteLine("  2. Manage domains (add / remove)");
        Console.WriteLine("  3. Test a URL");
        Console.WriteLine("  4. View blocked attempt history");
        Console.WriteLine("  5. Generate full report");
        Console.WriteLine("  6. Manage categories");
        Console.WriteLine("  7. Import external blocklist");
        Console.WriteLine("  0. Exit");
        Console.Write("\nEnter choice: ");
    }

    // ── Menu handlers ────────────────────────────────────────────────────────

    static bool ShowStatistics()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("── Statistics ──────────────────────────────────────");
        Console.ResetColor();

        var total = _blocklistManager.GetTotalBlockedDomainCount();
        Console.WriteLine($"  Total blocked domains : {total:N0}");
        Console.WriteLine($"  Total blocked attempts: {_report.TotalAttempts:N0}");
        Console.WriteLine();

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  Domains per category:");
        Console.ResetColor();
        foreach (var (cat, count) in _blocklistManager.GetCategoryStats().OrderByDescending(kv => kv.Value))
            Console.WriteLine($"    {cat,-35} {count,6:N0}");

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  Top 10 blocked domains (all time):");
        Console.ResetColor();
        foreach (var (domain, count) in _report.GetTopBlockedDomains(10))
            Console.WriteLine($"    {domain,-40} {count,6:N0} attempts");

        PressAnyKey();
        return true;
    }

    static bool ManageDomains()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("── Manage Domains ──────────────────────────────────");
        Console.ResetColor();
        Console.WriteLine("  a. Add domain");
        Console.WriteLine("  r. Remove domain");
        Console.WriteLine("  l. List all blocked domains");
        Console.WriteLine("  b. Back");
        Console.Write("\nEnter choice: ");

        switch (Console.ReadLine()?.Trim().ToLower())
        {
            case "a":
                Console.Write("Domain to add: ");
                var add = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(add))
                {
                    _blocklistManager.AddDomain(add);
                    _contentAnalyzer.Reload();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  ✓ '{add}' added to blocklist.");
                    Console.ResetColor();
                }
                break;

            case "r":
                Console.Write("Domain to remove: ");
                var rem = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(rem))
                {
                    _blocklistManager.RemoveDomain(rem);
                    _contentAnalyzer.Reload();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  ✓ '{rem}' removed from blocklist.");
                    Console.ResetColor();
                }
                break;

            case "l":
                var list = _blocklistManager.LoadBlocklist();
                Console.WriteLine($"\n  {list.Count:N0} blocked domains:\n");
                foreach (var d in list.Take(100))
                    Console.WriteLine($"    {d}");
                if (list.Count > 100)
                    Console.WriteLine($"    … and {list.Count - 100} more.");
                break;
        }

        Console.WriteLine();
        return true;
    }

    static bool TestUrl()
    {
        Console.Write("Enter URL to test: ");
        var url = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(url)) return true;

        var result = _contentAnalyzer.Analyse(url);

        Console.WriteLine();
        if (result.IsBlocked)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  🚫 BLOCKED");
            Console.ResetColor();
            Console.WriteLine($"  Confidence : {result.Confidence}%");
            Console.WriteLine($"  Category   : {result.Category}");
            Console.WriteLine($"  Reason     : {result.Reason}");
            Console.WriteLine($"  Matched    : {result.MatchedDomain}");

            // Also record it in the report
            _report.Record(result.MatchedDomain, result.Category,
                result.Reason, url);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  ✅ ALLOWED – no adult content detected.");
            Console.ResetColor();
        }

        PressAnyKey();
        return true;
    }

    static bool ShowBlockedHistory()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("── Blocked Attempt History (last 50) ───────────────");
        Console.ResetColor();

        var history = _report.GetHistory().Take(50).ToList();
        if (!history.Any())
        {
            Console.WriteLine("  No blocked attempts recorded yet.");
        }
        else
        {
            Console.WriteLine($"  {"Timestamp",-22} {"Domain",-35} {"Category",-20} Reason");
            Console.WriteLine(new string('─', 110));
            foreach (var a in history)
            {
                Console.WriteLine(
                    $"  {a.Timestamp.ToLocalTime():yyyy-MM-dd HH:mm:ss}  " +
                    $"{a.Domain,-35} {a.Category,-20} {a.BlockReason}");
            }
        }

        PressAnyKey();
        return true;
    }

    static bool ShowReport()
    {
        var report = _report.GenerateTextReport();
        Console.WriteLine(report);

        Console.Write("Export report to file? (y/n): ");
        if (Console.ReadLine()?.Trim().ToLower() == "y")
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                $"parental_control_report_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
            File.WriteAllText(path, report);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✓ Report saved to: {path}");
            Console.ResetColor();
        }

        PressAnyKey();
        return true;
    }

    static bool ManageCategories()
    {
        var categories = _blocklistManager.LoadCategories();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("── Categories ───────────────────────────────────────");
        Console.ResetColor();

        for (int i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            var status = c.IsEnabled
                ? "\u001b[32m[ON] \u001b[0m"
                : "\u001b[31m[OFF]\u001b[0m";
            Console.WriteLine($"  {i + 1,3}. {status} {c.Name,-35} ({c.Domains.Count} domains) – {c.Description}");
        }

        Console.WriteLine("\n  Enter category number to toggle, or 0 to go back:");
        Console.Write("  Choice: ");
        if (int.TryParse(Console.ReadLine(), out int sel) && sel >= 1 && sel <= categories.Count)
        {
            categories[sel - 1].IsEnabled = !categories[sel - 1].IsEnabled;
            _blocklistManager.SaveCategories(categories);
            _contentAnalyzer.Reload();
            var state = categories[sel - 1].IsEnabled ? "ENABLED" : "DISABLED";
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✓ Category '{categories[sel - 1].Name}' {state}.");
            Console.ResetColor();
        }

        Console.WriteLine();
        return true;
    }

    static bool ImportBlocklist()
    {
        Console.Write("Path to blocklist file (one domain per line): ");
        var path = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  File not found.");
            Console.ResetColor();
            return true;
        }

        Console.Write("Category name (default: Imported): ");
        var cat = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(cat)) cat = "Imported";

        try
        {
            var added = _blocklistManager.MergeExternalBlocklist(path, cat);
            _contentAnalyzer.Reload();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✓ Imported {added:N0} new domains into category '{cat}'.");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  Error: {ex.Message}");
            Console.ResetColor();
        }

        Console.WriteLine();
        return true;
    }

    static bool Exit()
    {
        _report.SaveHistory();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("  Goodbye! Report saved.");
        Console.ResetColor();
        return false;
    }

    static bool UnknownOption()
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("  Unknown option. Please try again.");
        Console.ResetColor();
        return true;
    }

    static void PressAnyKey()
    {
        Console.Write("\nPress Enter to continue…");
        Console.ReadLine();
        Console.WriteLine();
    }
}
