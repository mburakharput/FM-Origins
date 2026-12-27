using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using FMKokenEditoru.Models;

namespace FMKokenEditoru.Services;

public sealed class TransfermarktService
{
    public const string DefaultHost = "https://www.transfermarkt.com.tr";
    public const string FifaUrl = "https://inside.fifa.com/legal/news/updated-documentation-guidance-player-eligibility-change-association";

    private static readonly string[] AntiBotMarkers =
    [
        "cf-turnstile", "g-recaptcha", "hcaptcha", "captcha", "verify you are human", "just a moment..."
    ];

    private static readonly Regex ProfileLinkRegex = new(
        @"<a\b[^>]*href=[""'](?<href>/[^""']+?/profil/spieler/\d+)[""'][^>]*>(?<text>.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex TitleAttrRegex = new(@"title=[""']([^""']+)[""']", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex TagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    private static readonly Regex BirthBlockRegex = new(
        @"(?:Doğum tarihi|Date of birth|Geburtsdatum|itemprop=[""']birthDate[""']).{0,350}",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex IsoDateRegex = new(@"\b(\d{4}-\d{2}-\d{2})\b", RegexOptions.Compiled);
    private static readonly Regex DmyDateRegex = new(@"\b(\d{2})[./](\d{2})[./](\d{4})\b", RegexOptions.Compiled);
    private static readonly Regex EngDateRegex = new(@"\b(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)\s+(\d{1,2}),\s+(\d{4})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex CitizenshipBlockRegex = new(
        @"(?:Uyruk\s*:|Citizenship\s*:|Staatsbürgerschaft\s*:|itemprop=[""']nationality[""'])(?<block>.{0,900}?)(?:</span>\s*</li>|</td>|</tr>|Mevki\s*:|Position\s*:|Boy\s*:|Height\s*:)",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex FlagImgRegex = new(@"<img\b[^>]*(?:title|alt)=[""']([^""']+)[""'][^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly StorageService _storage;
    private readonly HttpClient _http;
    private readonly string _host;
    private DateTimeOffset _lastRequest = DateTimeOffset.MinValue;

    public bool IsBlocked { get; private set; }

    public TransfermarktService(StorageService storage, HttpClient? httpClient = null, string host = DefaultHost)
    {
        _storage = storage;
        _host = host.TrimEnd('/');
        _http = httpClient ?? CreateDefaultClient();
    }

    private static HttpClient CreateDefaultClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml;q=0.9,*/*;q=0.8");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "tr-TR,tr;q=0.9,en;q=0.8");
        return client;
    }

    public static string StripTags(string? html) =>
        WebUtility.HtmlDecode(TagRegex.Replace(html ?? "", " ")).Trim();

    public static string ParseDate(string? snippet)
    {
        if (string.IsNullOrWhiteSpace(snippet))
            return "";
        var iso = IsoDateRegex.Match(snippet);
        if (iso.Success)
            return iso.Groups[1].Value;
        var dmy = DmyDateRegex.Match(snippet);
        if (dmy.Success &&
            int.TryParse(dmy.Groups[1].Value, out var d) &&
            int.TryParse(dmy.Groups[2].Value, out var m) &&
            int.TryParse(dmy.Groups[3].Value, out var y))
        {
            try { return new DateOnly(y, m, d).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
            catch { }
        }
        var eng = EngDateRegex.Match(snippet);
        if (eng.Success &&
            DateOnly.TryParseExact($"{eng.Groups[1].Value} {eng.Groups[2].Value} {eng.Groups[3].Value}",
                "MMM d yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        return "";
    }

    public static List<string> ParseSearchResults(string? html, string playerName, string host = DefaultHost)
    {
        var target = Countries.Normalize(playerName);
        if (string.IsNullOrEmpty(target) || string.IsNullOrWhiteSpace(html))
            return [];

        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in ProfileLinkRegex.Matches(html))
        {
            var href = match.Groups["href"].Value;
            var inner = StripTags(match.Groups["text"].Value);
            var titleMatch = TitleAttrRegex.Match(match.Value);
            var title = titleMatch.Success ? WebUtility.HtmlDecode(titleMatch.Groups[1].Value).Trim() : "";

            if (Countries.Normalize(inner) == target || Countries.Normalize(title) == target)
            {
                var fullUrl = host.TrimEnd('/') + href;
                if (seen.Add(fullUrl))
                    results.Add(fullUrl);
            }
        }
        return results.Take(3).ToList();
    }

    public static (string Birth, List<string> Nationalities) ParseProfile(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return ("", []);

        var birth = "";
        var birthMatch = BirthBlockRegex.Match(html);
        if (birthMatch.Success)
            birth = ParseDate(StripTags(birthMatch.Value));

        var nations = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match cm in CitizenshipBlockRegex.Matches(html))
        {
            var block = cm.Groups["block"].Value;
            foreach (Match fm in FlagImgRegex.Matches(block))
            {
                var raw = WebUtility.HtmlDecode(fm.Groups[1].Value).Trim();
                var ck = Countries.CountryKey(raw);
                if (!string.IsNullOrEmpty(ck) && seen.Add(ck))
                    nations.Add(Countries.CanonicalCountry(raw));
            }
            if (nations.Count == 0)
            {
                foreach (var extracted in Countries.ExtractCountriesFromText(StripTags(block)))
                {
                    var ck = Countries.CountryKey(extracted);
                    if (!string.IsNullOrEmpty(ck) && seen.Add(ck))
                        nations.Add(extracted);
                }
            }
        }
        return (birth, nations);
    }

    public static bool IsBotBlockedHtml(string? html)
    {
        var low = (html ?? "").ToLowerInvariant();
        return AntiBotMarkers.Any(low.Contains);
    }

    public async Task<string?> FetchHtmlAsync(string url, CancellationToken ct = default)
    {
        var cacheKey = $"tm:{url}";
        var cached = _storage.GetCache(cacheKey);
        if (cached is not null)
            return cached;

        var wait = TimeSpan.FromSeconds(2) - (DateTimeOffset.UtcNow - _lastRequest);
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait, ct);

        try
        {
            using var resp = await _http.GetAsync(url, ct);
            _lastRequest = DateTimeOffset.UtcNow;
            if ((int)resp.StatusCode is 403 or 429 or 503)
            {
                IsBlocked = true;
                return null;
            }
            if (!resp.IsSuccessStatusCode)
                return null;

            var html = await resp.Content.ReadAsStringAsync(ct);
            if (IsBotBlockedHtml(html))
            {
                IsBlocked = true;
                return null;
            }
            _storage.SetCache(cacheKey, html);
            return html;
        }
        catch
        {
            _lastRequest = DateTimeOffset.UtcNow;
            return null;
        }
    }

    public async Task<List<EvidenceFinding>?> ResearchAsync(PlayerRecord player, CancellationToken ct = default)
    {
        if (IsBlocked)
            return null;

        var searchUrl = $"{_host}/schnellsuche/ergebnis/schnellsuche?query={Uri.EscapeDataString(player.Name)}";
        var searchHtml = await FetchHtmlAsync(searchUrl, ct);
        if (string.IsNullOrWhiteSpace(searchHtml))
            return null;

        var profileUrls = ParseSearchResults(searchHtml, player.Name, _host);
        if (profileUrls.Count == 0)
            return null;

        var candidates = new List<(string Url, string Birth, List<string> Nations)>();
        foreach (var url in profileUrls)
        {
            var html = await FetchHtmlAsync(url, ct);
            if (string.IsNullOrWhiteSpace(html))
                continue;
            var (birth, nations) = ParseProfile(html);
            if (!string.IsNullOrEmpty(player.Birth))
            {
                if (birth == player.Birth)
                    candidates.Add((url, birth, nations));
            }
            else
            {
                candidates.Add((url, birth, nations));
            }
        }

        if (candidates.Count != 1)
            return null;

        var (matchedUrl, matchedBirth, matchedNations) = candidates[0];
        var known = new HashSet<string>(player.Nations.Select(Countries.CountryKey), StringComparer.Ordinal);
        var findings = new List<EvidenceFinding>();

        foreach (var country in matchedNations)
        {
            var ck = Countries.CountryKey(country);
            if (string.IsNullOrEmpty(ck) || known.Contains(ck))
                continue;

            var note = $"Transfermarkt profilinde kayıtlı uyruk ({country}). Doğum tarihi doğrulandı: {(string.IsNullOrEmpty(matchedBirth) ? "bilinmiyor" : matchedBirth)}.";
            findings.Add(new EvidenceFinding("Vatandaşlık", country, matchedUrl, note));

            if (Countries.CountryKey(player.Team) != ck)
            {
                var history = player.Caps.HasValue ? $"FM A millî maç sayısı: {player.Caps.Value}." : "A millî maç sayısı bilinmiyor.";
                var teamNote = $"Transfermarkt uyruk kaydından doğan millî takım inceleme adayı. {history} Kaynak: {matchedUrl}. Önceki temsil ve FIFA kararı kontrol edilmeli.";
                findings.Add(new EvidenceFinding("Millî takım", country, FifaUrl, teamNote));
            }
        }

        return findings;
    }
}
