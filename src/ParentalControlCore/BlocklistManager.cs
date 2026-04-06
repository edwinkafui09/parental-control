using System.Text.Json;
using ParentalControlCore.Models;

namespace ParentalControlCore;

/// <summary>
/// Manages the persistent blocklist of domains. Supports the built-in default list
/// as well as user-added entries that survive across restarts.
/// </summary>
public class BlocklistManager
{
    private readonly string _storePath;
    private readonly HashSet<string> _blocked = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<BlockedSite> _entries = new();
    private readonly object _lock = new();

    // Built-in list of known adult/explicit domains and common patterns.
    private static readonly HashSet<string> DefaultBlockedDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "pornhub.com", "xvideos.com", "xnxx.com", "xhamster.com", "redtube.com",
        "youporn.com", "tube8.com", "spankbang.com", "beeg.com", "tnaflix.com",
        "brazzers.com", "naughtyamerica.com", "bangbros.com", "reality kings.com",
        "mofos.com", "vivid.com", "penthouse.com", "hustler.com", "playboy.com",
        "xtube.com", "slutload.com", "hardsextube.com", "keezmovies.com",
        "eporner.com", "gotporn.com", "sunporno.com", "drtuber.com", "madthumbs.com",
        "4tube.com", "pornmd.com", "moviefap.com", "sex.com", "worldsex.com",
        "sexvid.xxx", "hotmovies.com", "adultfriendfinder.com", "fling.com",
        "ashleymadison.com", "fabswingers.com", "snapsex.com", "sexier.com",
        "livejasmin.com", "chaturbate.com", "myfreecams.com", "cam4.com",
        "bongacams.com", "stripchat.com", "camsoda.com", "flirt4free.com",
        "liveprivates.com", "streamate.com", "imlive.com", "jasmin.com",
        "slutroulette.com", "omegle.com",
    };

    // Keyword segments that strongly indicate adult content in a domain name.
    private static readonly string[] AdultKeywordPatterns =
    {
        "xxx", "porn", "porno", "sex", "nude", "naked", "adult", "erotic",
        "fetish", "hentai", "milf", "bbw", "bdsm", "camgirl", "camboy",
        "liveshow", "livecam", "nsfw", "18plus", "18+", "onlyfans",
        "stripper", "escort", "hookup", "swinger", "naughty",
    };

    public BlocklistManager(string? storePath = null)
    {
        _storePath = storePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ParentalControl", "blocklist.json");

        foreach (var domain in DefaultBlockedDomains)
            AddEntry(domain, "Default blocklist", isUserAdded: false);

        LoadFromDisk();
    }

    /// <summary>Returns true if the domain (or any parent domain) is blocked.</summary>
    public bool IsBlocked(string domain)
    {
        domain = NormalizeDomain(domain);
        lock (_lock)
        {
            if (_blocked.Contains(domain))
                return true;

            // Check parent domains: sub.example.com → example.com
            var parts = domain.Split('.');
            for (int i = 1; i < parts.Length - 1; i++)
            {
                var parent = string.Join('.', parts[i..]);
                if (_blocked.Contains(parent))
                    return true;
            }
        }
        return false;
    }

    /// <summary>Heuristic check: does the domain name contain adult keyword patterns?</summary>
    public bool MatchesAdultPattern(string domain)
    {
        domain = NormalizeDomain(domain);
        foreach (var kw in AdultKeywordPatterns)
        {
            if (domain.Contains(kw, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public IReadOnlyList<BlockedSite> GetAll()
    {
        lock (_lock) { return _entries.ToList(); }
    }

    /// <summary>Adds a domain to the user blocklist and persists it.</summary>
    public void AddUserDomain(string domain, string reason = "User added")
    {
        domain = NormalizeDomain(domain);
        AddEntry(domain, reason, isUserAdded: true);
        SaveToDisk();
    }

    /// <summary>Removes a user-added domain from the blocklist and persists.</summary>
    public bool RemoveUserDomain(string domain)
    {
        domain = NormalizeDomain(domain);
        lock (_lock)
        {
            var entry = _entries.FirstOrDefault(e => e.IsUserAdded &&
                string.Equals(e.Domain, domain, StringComparison.OrdinalIgnoreCase));
            if (entry is null) return false;
            _entries.Remove(entry);
            _blocked.Remove(domain);
        }
        SaveToDisk();
        return true;
    }

    // ── internals ──────────────────────────────────────────────────────────────

    private void AddEntry(string domain, string reason, bool isUserAdded)
    {
        lock (_lock)
        {
            if (_blocked.Add(domain))
                _entries.Add(new BlockedSite { Domain = domain, Reason = reason, IsUserAdded = isUserAdded });
        }
    }

    private static string NormalizeDomain(string domain)
    {
        domain = domain.Trim().ToLowerInvariant();
        if (domain.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            domain = domain[4..];
        return domain;
    }

    private void LoadFromDisk()
    {
        if (!File.Exists(_storePath)) return;
        try
        {
            var json = File.ReadAllText(_storePath);
            var saved = JsonSerializer.Deserialize<List<BlockedSite>>(json);
            if (saved is null) return;
            foreach (var site in saved.Where(s => s.IsUserAdded))
                AddEntry(site.Domain, site.Reason, isUserAdded: true);
        }
        catch { /* ignore corrupt file */ }
    }

    private void SaveToDisk()
    {
        try
        {
            var dir = Path.GetDirectoryName(_storePath);
            if (dir is not null) Directory.CreateDirectory(dir);
            var userEntries = GetAll().Where(e => e.IsUserAdded).ToList();
            var json = JsonSerializer.Serialize(userEntries, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_storePath, json);
        }
        catch { /* best-effort */ }
    }
}
