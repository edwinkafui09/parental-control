using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ParentalControl.Core.Models;

namespace ParentalControl.Core.Services
{
    /// <summary>
    /// Manages blocklists with category-based organisation, wildcard/pattern support,
    /// and the ability to merge multiple sources (built-in, file-based, online).
    /// </summary>
    public class BlocklistManager
    {
        private readonly string _dataDir;
        private readonly string _blocklistPath;
        private readonly string _categoriesPath;

        // ── Built-in categories ──────────────────────────────────────────────

        private static readonly List<BlocklistCategory> _builtInCategories = new()
        {
            new BlocklistCategory
            {
                Name = "Adult Video",
                Description = "Adult video streaming and hosting sites",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "pornhub.com", "xvideos.com", "xnxx.com", "redtube.com",
                    "youporn.com", "tube8.com", "tnaflix.com", "xhamster.com",
                    "spankbang.com", "pornone.com", "porntube.com", "slutload.com",
                    "xtube.com", "eporner.com", "empflix.com", "fuq.com",
                    "txxx.com", "hclips.com", "hdzog.com", "drtuber.com",
                    "beeg.com", "vporn.com", "sunporno.com", "iceporn.com",
                    "porndig.com", "faphouse.com", "javhd.com", "jav.guru",
                    "sexvid.xxx", "naughtyamerica.com", "wankoz.com",
                    "xxxbunker.com", "5movs.com", "2fuck.com",
                    "videoporno.xxx", "porn.com", "sex.com", "xxx.com",
                    "freeones.com", "xporn.com", "porndude.com",
                    "yourporn.sexy", "sexu.com", "fullporner.com",
                    "videosection.com", "letmejerk.com", "tubegalore.com",
                    "pornid.xxx", "xbabe.com", "watchmygf.com",
                    "sexvideos.tv", "pornmaki.com", "pornhat.com",
                    "alpha-porno.com", "bravoteens.com", "gotporn.com",
                    "hardsextube.com", "hdtube.porn", "lupoporno.com",
                    "netfapx.com", "nudevista.com", "nuvid.com",
                    "pornerbros.com", "pornsocket.com", "shesfreaky.com",
                    "txx.com", "videoporno.com", "vidhd.com",
                    "xmoviesforyou.com", "xvideoslive.com", "xxxdan.com",
                    "yobt.tv", "youjizz.com", "4tube.com",
                },
                Patterns = new List<string>
                {
                    @".*porn.*", @".*xxx.*", @".*adult.*video.*", @".*sex.*tube.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Adult Social / OnlyFans",
                Description = "Adult social networks and creator platforms",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "onlyfans.com", "fansly.com", "manyvids.com",
                    "clips4sale.com", "loyalfans.com", "admire.me",
                    "bentbox.co", "fancentro.com", "frisk.chat",
                    "justforfans.com", "unlockd.me", "4based.com",
                    "clipssite.com", "content.ph", "ifans.com",
                    "modelhub.com", "pornhubpremium.com",
                },
                Patterns = new List<string>()
            },
            new BlocklistCategory
            {
                Name = "Live Adult Cams",
                Description = "Adult live streaming and webcam sites",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "chaturbate.com", "livejasmin.com", "myfreecams.com",
                    "cam4.com", "camsoda.com", "stripchat.com",
                    "bongacams.com", "flirt4free.com", "jasmin.com",
                    "streamate.com", "xlovecam.com", "camversity.com",
                    "imlive.com", "jerkmate.com", "sexier.com",
                    "camonster.com", "camcontacts.com", "camplace.com",
                    "camster.com", "xxxstream.me", "adultcamsites.com",
                },
                Patterns = new List<string>
                {
                    @".*cam4.*", @".*livecam.*", @".*adultcam.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Escort Services",
                Description = "Escort, sex work advertising and related services",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "backpage.com", "adultsearch.com", "escortalligator.com",
                    "eroticmonkey.ch", "slixa.com", "skipthegames.com",
                    "tryst.link", "escortbabylon.net", "nightshift.com",
                    "privateescorts.com.au", "theeroticreview.com",
                    "escortdirectory.com", "cityxguide.com",
                    "adultsearch.com", "eros.com", "mega-escort.com",
                    "listcrawler.com", "switter.at", "naughtyreviews.com",
                    "eccie.net", "usasexguide.info",
                },
                Patterns = new List<string>
                {
                    @".*escort.*", @".*hooker.*", @".*callgirl.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Adult Forums",
                Description = "Adult-oriented discussion forums and communities",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "adultfriendfinder.com", "alt.com", "fetlife.com",
                    "bdsmcafe.com", "xnxx.com", "xhamster.com",
                    "sexualityandu.ca", "therosethorn.com", "bdsmforum.net",
                    "sexforum.com", "adultforum.net", "nastypornforum.com",
                    "porntalk.net", "pornstarsforum.com", "freeonesboard.com",
                    "theadultforum.com", "bdsmforum.com", "kinkytalk.net",
                    "sexforums.net",
                },
                Patterns = new List<string>()
            },
            new BlocklistCategory
            {
                Name = "Sex Shops",
                Description = "Online adult retail and sex shops",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "adamandeve.com", "adultempire.com", "adultdvdempire.com",
                    "babeland.com", "lovehoney.com", "adameve.com",
                    "eldorado.net", "xcitement.com", "hotmovies.com",
                    "pinkcherry.com", "toydemon.com", "sextoysavings.com",
                    "sextoy.com", "goodvibes.com", "pleasureland.tv",
                    "adultsmart.com.au", "bondara.co.uk", "annasummers.com",
                    "sh-womenstore.com", "passionateaboutlingerie.co.uk",
                },
                Patterns = new List<string>
                {
                    @".*sextoy.*", @".*adulttoy.*", @".*adultshop.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Adult Dating",
                Description = "Adult and hookup dating applications",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "ashleymadison.com", "benaughty.com", "casualx.com",
                    "pof.com", "zoosk.com", "fuckbook.com",
                    "wireclub.com", "flirthut.com", "xdate.com",
                    "markyourpartner.com", "naughtydate.com",
                    "saucydates.com", "onenight.com", "grindr.com",
                    "scruff.com", "recon.com", "squirt.org",
                    "hornet.com", "jackd.com", "gaydar.co.uk",
                    "silverdaddies.com", "daddyhunt.com",
                    "fling.com", "adultfriendfinder.com",
                    "bangbuddies.com", "swipe.sex", "hookupmasters.com",
                },
                Patterns = new List<string>
                {
                    @".*hookup.*", @".*adultdating.*", @".*naughtydate.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Hentai / Anime Adult",
                Description = "Animated adult content (hentai)",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "nhentai.net", "hentaihaven.xxx", "hanime.tv",
                    "hentaigasm.com", "hentaipros.com", "hentaifox.com",
                    "hentaiplay.net", "doujins.com", "hentai2read.com",
                    "e-hentai.org", "exhentai.org", "fakku.net",
                    "hentai-foundry.com", "luscious.net", "hentaicity.com",
                    "tsumino.com", "hentaimama.io", "imhentai.xxx",
                },
                Patterns = new List<string>
                {
                    @".*hentai.*", @".*doujin.*",
                }
            },
            new BlocklistCategory
            {
                Name = "Adult Content Misc",
                Description = "Miscellaneous adult content sites",
                IsEnabled = true,
                Domains = new List<string>
                {
                    "playboy.com", "penthouse.com", "hustler.com",
                    "playgirl.com", "swankdigital.com", "foxmag.com",
                    "vivid.com", "wicked.com", "digitalplayground.com",
                    "evilangel.com", "kink.com", "meninpain.com",
                    "boundgods.com", "whippedass.com", "dungeon.com",
                    "hogtied.com", "fuckingmachines.com", "publicdisgrace.com",
                    "sexuallybroken.com", "hardcoregangbang.com",
                    "bangbros.com", "mofos.com", "reality kings.com",
                    "realitykings.com", "teamskeet.com", "blacked.com",
                    "vixen.com", "tushy.com", "deeper.com",
                    "puretaboo.com", "bangbros.com", "brazzers.com",
                    "naughtyamerica.com", "digitalplayground.com",
                    "girlfriendsfilms.com", "lesbiansex.org",
                    "straightapartments.com", "bigsausagepizza.com",
                    "maturetubehere.com", "milfmovies.com",
                    "grannyporn.xxx", "maturewoman.xxx", "50plus-milfs.com",
                    "pornstars.com", "starporn.xxx", "pornorama.com",
                    "freeporn.xxx", "hardx.com", "bangbrosnetwork.com",
                    "trannytube.tv", "transexualxxx.com",
                    "shemale.xxx", "tgirls.xxx",
                    "gaysex.com", "gaytube.xxx", "naughtydog.xxx",
                    "brokeback.xxx", "cockyboys.com", "seancody.com",
                    "randyblue.com", "corbin fisher.com", "corbinfisher.com",
                    "menofmontreal.com", "activeduty.com",
                },
                Patterns = new List<string>
                {
                    @".*milf.*", @".*teen.*porn.*", @".*gay.*porn.*",
                    @".*lesbian.*porn.*", @".*shemale.*", @".*tranny.*",
                }
            },
        };

        // ── Adult keyword patterns used by ContentAnalyzer ───────────────────

        public static readonly IReadOnlyList<string> AdultKeywords = new List<string>
        {
            "porn", "xxx", "adult", "sex", "nude", "naked", "erotic",
            "nsfw", "hentai", "masturbat", "orgasm", "dildo", "vibrator",
            "camgirl", "camboy", "onlyfan", "escort", "hookup", "fetish",
            "bdsm", "bondage", "kinky", "milf", "hardcore", "softcore",
            "blowjob", "handjob", "cumshot", "creampie", "anal", "oral",
            "lesbian", "gay porn", "bisex", "transsex", "shemale", "tranny",
            "stripper", "striptease", "peep show", "glory hole", "voyeur",
            "exhibitionist", "nudist", "naturist",
        };

        // ────────────────────────────────────────────────────────────────────

        public BlocklistManager()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "ParentalControl"))
        { }

        public BlocklistManager(string dataDir)
        {
            _dataDir = dataDir;
            _blocklistPath = Path.Combine(_dataDir, "blocklist.txt");
            _categoriesPath = Path.Combine(_dataDir, "categories.json");
        }

        /// <summary>Returns all enabled categories (from file, or built-in defaults).</summary>
        public List<BlocklistCategory> LoadCategories()
        {
            try
            {
                if (File.Exists(_categoriesPath))
                {
                    var json = File.ReadAllText(_categoriesPath);
                    var loaded = JsonSerializer.Deserialize<List<BlocklistCategory>>(json);
                    if (loaded != null && loaded.Count > 0)
                        return loaded;
                }
            }
            catch { /* fall through to built-ins */ }

            // Always return deep copies so callers cannot mutate shared static state.
            return _builtInCategories
                .Select(c => new BlocklistCategory
                {
                    Name = c.Name,
                    Description = c.Description,
                    IsEnabled = c.IsEnabled,
                    Domains = c.Domains.ToList(),
                    Patterns = c.Patterns.ToList(),
                })
                .ToList();
        }

        /// <summary>Persists the current category list to disk.</summary>
        public void SaveCategories(List<BlocklistCategory> categories)
        {
            EnsureDataDir();
            var json = JsonSerializer.Serialize(categories, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_categoriesPath, json);
        }

        /// <summary>Returns the flat list of all blocked domains from all enabled categories.</summary>
        public List<string> LoadBlocklist()
        {
            var categories = LoadCategories();
            var all = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Load domains defined in categories
            foreach (var cat in categories.Where(c => c.IsEnabled))
                foreach (var d in cat.Domains)
                    if (!string.IsNullOrWhiteSpace(d))
                        all.Add(d.Trim().ToLowerInvariant());

            // Load additional custom entries from the flat blocklist file
            if (File.Exists(_blocklistPath))
            {
                foreach (var line in File.ReadAllLines(_blocklistPath))
                {
                    var trimmed = line.Trim();
                    if (!string.IsNullOrWhiteSpace(trimmed) && !trimmed.StartsWith('#'))
                        all.Add(trimmed.ToLowerInvariant());
                }
            }

            return all.OrderBy(d => d).ToList();
        }

        /// <summary>Returns all regex patterns from enabled categories.</summary>
        public List<string> LoadPatterns()
        {
            var categories = LoadCategories();
            var patterns = new List<string>();
            foreach (var cat in categories.Where(c => c.IsEnabled))
                patterns.AddRange(cat.Patterns);
            return patterns;
        }

        /// <summary>Adds a domain to the custom flat blocklist.</summary>
        public void AddDomain(string domain)
        {
            domain = domain.Trim().ToLowerInvariant();
            EnsureDataDir();
            var existing = File.Exists(_blocklistPath)
                ? File.ReadAllLines(_blocklistPath).ToList()
                : new List<string>();

            if (!existing.Contains(domain, StringComparer.OrdinalIgnoreCase))
            {
                existing.Add(domain);
                File.WriteAllLines(_blocklistPath, existing);
            }
        }

        /// <summary>Removes a domain from the custom flat blocklist.</summary>
        public void RemoveDomain(string domain)
        {
            if (!File.Exists(_blocklistPath)) return;
            domain = domain.Trim().ToLowerInvariant();
            var lines = File.ReadAllLines(_blocklistPath)
                .Where(l => !l.Trim().Equals(domain, StringComparison.OrdinalIgnoreCase))
                .ToList();
            File.WriteAllLines(_blocklistPath, lines);
        }

        /// <summary>
        /// Merges an external blocklist (one domain per line, '#' for comments) into the
        /// category with the given name, or into a new "Imported" category if not found.
        /// </summary>
        public int MergeExternalBlocklist(string filePath, string categoryName = "Imported")
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Blocklist file not found.", filePath);

            var lines = File.ReadAllLines(filePath)
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l) && !l.StartsWith('#'))
                .Select(l => l.ToLowerInvariant())
                .Distinct()
                .ToList();

            var categories = LoadCategories();
            var cat = categories.FirstOrDefault(c =>
                c.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase));

            if (cat == null)
            {
                cat = new BlocklistCategory { Name = categoryName, IsEnabled = true };
                categories.Add(cat);
            }

            int added = 0;
            foreach (var domain in lines)
            {
                if (!cat.Domains.Contains(domain, StringComparer.OrdinalIgnoreCase))
                {
                    cat.Domains.Add(domain);
                    added++;
                }
            }

            SaveCategories(categories);
            return added;
        }

        private void EnsureDataDir()
        {
            if (!Directory.Exists(_dataDir))
                Directory.CreateDirectory(_dataDir);
        }

        // ── Statistics helpers ───────────────────────────────────────────────

        /// <summary>Returns the total number of blocked domains across all enabled categories.</summary>
        public int GetTotalBlockedDomainCount() => LoadBlocklist().Count;

        /// <summary>Returns per-category domain counts for all enabled categories.</summary>
        public Dictionary<string, int> GetCategoryStats()
        {
            return LoadCategories()
                .Where(c => c.IsEnabled)
                .ToDictionary(c => c.Name, c => c.Domains.Count);
        }
    }
}
