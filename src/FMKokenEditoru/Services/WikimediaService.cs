using System.Text.Json;
using System.Text.RegularExpressions;
using FMKokenEditoru.Models;

namespace FMKokenEditoru.Services;

public sealed class WikimediaService
{
    public const string WdHost = "https://www.wikidata.org";
    public const string WpEnHost = "https://en.wikipedia.org";
    public const string WpTrHost = "https://tr.wikipedia.org";
    public const string FifaUrl = TransfermarktService.FifaUrl;

    private static readonly Regex FamilyEn = new(
        @"\b(?:parents?|mother|father|grandparents?|grandmother|grandfather|maternal|paternal|descent|ancestry|family roots|heritage|dual citizenship|eligible to represent)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FamilyTr = new(
        @"\b(?:annesi|babası|ebeveyn|köken\w*|asıllı|ailesi|dedesi|büyükanne\w*|büyükbaba\w*|çifte vatandaş\w*|vatandaşlığ\w*|türk asıllı|boşnak|arnavut|göçmen|temsil et\w*)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex SentenceSplit = new(@"(?<=[.!?])\s+|\n+", RegexOptions.Compiled);

    private readonly StorageService _storage;
    private readonly HttpClient _http;
    private DateTimeOffset _lastRequest = DateTimeOffset.MinValue;

    public WikimediaService(StorageService storage, HttpClient? httpClient = null)
    {
        _storage = storage;
        _http = httpClient ?? CreateDefaultClient();
    }

    private static HttpClient CreateDefaultClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "FM-Koken-Editoru/1.0 (Windows Avalonia; player research)");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        return client;
    }

    public async Task<JsonDocument> ApiAsync(string host, Dictionary<string, string> parameters, CancellationToken ct = default)
    {
        var query = string.Join("&",
            new[] { new KeyValuePair<string, string>("format", "json") }
                .Concat(parameters)
                .Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
        var url = $"{host}/w/api.php?{query}";

        var cached = _storage.GetCache(url);
        if (cached is not null)
            return JsonDocument.Parse(cached);

        var wait = TimeSpan.FromMilliseconds(1200) - (DateTimeOffset.UtcNow - _lastRequest);
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait, ct);

        using var resp = await _http.GetAsync(url, ct);
        _lastRequest = DateTimeOffset.UtcNow;
        resp.EnsureSuccessStatusCode();
        var body = await resp.Content.ReadAsStringAsync(ct);

        using var checkDoc = JsonDocument.Parse(body);
        if (checkDoc.RootElement.TryGetProperty("error", out var err))
        {
            var info = err.TryGetProperty("info", out var i) ? i.GetString() : "Wikimedia API hatası";
            throw new InvalidOperationException(info);
        }

        _storage.SetCache(url, body);
        return JsonDocument.Parse(body);
    }

    private static List<JsonElement> GetClaims(JsonElement entity, string prop)
    {
        var list = new List<JsonElement>();
        if (!entity.TryGetProperty("claims", out var claims) || !claims.TryGetProperty(prop, out var arr))
            return list;
        foreach (var stmt in arr.EnumerateArray())
        {
            if (stmt.TryGetProperty("rank", out var r) && r.GetString() == "deprecated")
                continue;
            if (stmt.TryGetProperty("mainsnak", out var snak) &&
                snak.TryGetProperty("datavalue", out var dv) &&
                dv.TryGetProperty("value", out var val))
            {
                list.Add(val);
            }
        }
        return list;
    }

    private async Task<JsonElement?> IdentifyAsync(PlayerRecord player, CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(player.Qid))
        {
            using var doc = await ApiAsync(WdHost, new Dictionary<string, string>
            {
                ["action"] = "wbgetentities",
                ["ids"] = player.Qid,
                ["props"] = "claims|sitelinks",
                ["languages"] = "en|tr",
                ["sitefilter"] = "enwiki|trwiki"
            }, ct);
            if (!doc.RootElement.TryGetProperty("entities", out var ents) || !ents.TryGetProperty(player.Qid, out var ent))
                return null;

            var isHuman = GetClaims(ent, "P31").Any(v => v.TryGetProperty("id", out var id) && id.GetString() == "Q5");
            if (!isHuman)
                throw new InvalidOperationException("Verilen Wikidata kimliği bir kişiye ait olmalı.");

            var dates = GetClaims(ent, "P569")
                .Where(v => v.TryGetProperty("precision", out var p) && p.GetInt32() == 11 && v.TryGetProperty("time", out _))
                .Select(v => v.GetProperty("time").GetString()?[1..11])
                .Where(d => !string.IsNullOrEmpty(d))
                .ToList();
            if (!string.IsNullOrEmpty(player.Birth) && dates.Count > 0 && !dates.Contains(player.Birth))
                throw new InvalidOperationException("Wikidata ve CSV doğum tarihleri uyuşmuyor.");

            return ent.Clone();
        }

        if (string.IsNullOrEmpty(player.Birth))
            return null;

        var ids = await SearchIdsAsync(player.Name, "en", ct);
        if (ids.Count == 0)
            ids = await SearchIdsAsync(player.Name, "tr", ct);
        if (ids.Count == 0)
            return null;

        using var entDoc = await ApiAsync(WdHost, new Dictionary<string, string>
        {
            ["action"] = "wbgetentities",
            ["ids"] = string.Join("|", ids),
            ["props"] = "claims|sitelinks|labels|aliases",
            ["languages"] = "en|tr",
            ["sitefilter"] = "enwiki|trwiki"
        }, ct);

        if (!entDoc.RootElement.TryGetProperty("entities", out var entities))
            return null;

        var targetName = Countries.Normalize(player.Name);
        var candidates = new List<JsonElement>();

        foreach (var prop in entities.EnumerateObject())
        {
            var ent = prop.Value;
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (ent.TryGetProperty("labels", out var labels))
            {
                foreach (var l in labels.EnumerateObject())
                    if (l.Value.TryGetProperty("value", out var v))
                        names.Add(Countries.Normalize(v.GetString()));
            }
            if (ent.TryGetProperty("aliases", out var aliases))
            {
                foreach (var lang in aliases.EnumerateObject())
                    foreach (var a in lang.Value.EnumerateArray())
                        if (a.TryGetProperty("value", out var v))
                            names.Add(Countries.Normalize(v.GetString()));
            }

            var sameName = names.Contains(targetName);
            var sameBirth = GetClaims(ent, "P569").Any(v =>
                v.TryGetProperty("precision", out var p) && p.GetInt32() == 11 &&
                v.TryGetProperty("time", out var t) && t.GetString()?.Length >= 11 &&
                t.GetString()![1..11] == player.Birth);
            var footballer =
                GetClaims(ent, "P106").Any(v => v.TryGetProperty("id", out var id) && id.GetString() == "Q937857") ||
                GetClaims(ent, "P641").Any(v => v.TryGetProperty("id", out var id) && id.GetString() == "Q2736");

            if (sameName && sameBirth && footballer)
                candidates.Add(ent.Clone());
        }

        return candidates.Count == 1 ? candidates[0] : null;
    }

    private async Task<List<string>> SearchIdsAsync(string name, string lang, CancellationToken ct)
    {
        using var doc = await ApiAsync(WdHost, new Dictionary<string, string>
        {
            ["action"] = "wbsearchentities",
            ["language"] = lang,
            ["uselang"] = lang,
            ["search"] = name,
            ["limit"] = "8"
        }, ct);
        var ids = new List<string>();
        if (doc.RootElement.TryGetProperty("search", out var arr))
        {
            foreach (var item in arr.EnumerateArray())
                if (item.TryGetProperty("id", out var id) && id.GetString() is string s)
                    ids.Add(s);
        }
        return ids;
    }

    private async Task<List<EvidenceFinding>> ScanWikipediaAsync(string host, string title, Regex pattern, IReadOnlyList<string> currentNations, CancellationToken ct)
    {
        using var doc = await ApiAsync(host, new Dictionary<string, string>
        {
            ["action"] = "query",
            ["prop"] = "extracts|info",
            ["inprop"] = "url",
            ["explaintext"] = "1",
            ["titles"] = title,
            ["redirects"] = "1"
        }, ct);

        var findings = new List<EvidenceFinding>();
        if (!doc.RootElement.TryGetProperty("query", out var q) || !q.TryGetProperty("pages", out var pages))
            return findings;

        foreach (var pageProp in pages.EnumerateObject())
        {
            var page = pageProp.Value;
            var url = page.TryGetProperty("fullurl", out var u) ? u.GetString() : null;
            var extract = page.TryGetProperty("extract", out var e) ? e.GetString() : null;
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(extract))
                continue;

            var relevant = SentenceSplit.Split(extract)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s) && pattern.IsMatch(s))
                .Distinct(StringComparer.Ordinal)
                .Take(5);

            foreach (var phrase in relevant)
            {
                var mentioned = Countries.ExtractCountriesFromText(phrase, currentNations);
                var country = mentioned.FirstOrDefault() ?? "";
                findings.Add(new EvidenceFinding("Aile kökeni", country, url, phrase.Length > 550 ? phrase[..550] : phrase));
            }
        }
        return findings;
    }

    public async Task<List<EvidenceFinding>?> ResearchAsync(PlayerRecord player, CancellationToken ct = default)
    {
        var entityOpt = await IdentifyAsync(player, ct);
        if (entityOpt is null)
            return null;

        var entity = entityOpt.Value;
        var entityId = entity.TryGetProperty("id", out var idProp) ? idProp.GetString() ?? "" : "";
        var wdUrl = $"{WdHost}/wiki/{entityId}#P27";
        var findings = new List<EvidenceFinding>();
        var known = new HashSet<string>(player.Nations.Select(Countries.CountryKey), StringComparer.Ordinal);

        var countryIds = GetClaims(entity, "P27")
            .Select(v => v.TryGetProperty("id", out var cid) ? cid.GetString() : null)
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        for (var i = 0; i < countryIds.Count; i += 50)
        {
            var batch = countryIds.Skip(i).Take(50).ToList();
            using var cDoc = await ApiAsync(WdHost, new Dictionary<string, string>
            {
                ["action"] = "wbgetentities",
                ["ids"] = string.Join("|", batch!),
                ["props"] = "labels|claims",
                ["languages"] = "en|tr"
            }, ct);
            if (!cDoc.RootElement.TryGetProperty("entities", out var cEnts))
                continue;

            foreach (var cid in batch)
            {
                if (cid is null || !cEnts.TryGetProperty(cid, out var cEnt))
                    continue;
                var rawLabel = "";
                var equivalents = new HashSet<string>(StringComparer.Ordinal);
                if (cEnt.TryGetProperty("labels", out var cLabels))
                {
                    foreach (var l in cLabels.EnumerateObject())
                    {
                        var val = l.Value.TryGetProperty("value", out var v) ? v.GetString() ?? "" : "";
                        if (!string.IsNullOrEmpty(val))
                            equivalents.Add(Countries.CountryKey(val));
                        if (string.IsNullOrEmpty(rawLabel) && l.Name is "en" or "tr")
                            rawLabel = val;
                    }
                }
                foreach (var codeProp in new[] { "P297", "P298", "P299", "P3441" })
                {
                    foreach (var v in GetClaims(cEnt, codeProp))
                        if (v.ValueKind == JsonValueKind.String && v.GetString() is string cs)
                            equivalents.Add(Countries.CountryKey(cs));
                }

                if (!string.IsNullOrEmpty(rawLabel) && !known.Overlaps(equivalents))
                {
                    var label = Countries.CanonicalCountry(rawLabel);
                    var note = $"Wikidata P27 beyanı. Birincil dayanağı ve FM ülke adını/kodunu inceleyin. Ülke kaydı {cid}.";
                    findings.Add(new EvidenceFinding("Vatandaşlık", label, wdUrl, note));
                    if (!equivalents.Contains(Countries.CountryKey(player.Team)))
                    {
                        var history = player.Caps.HasValue ? $"FM A millî maç sayısı: {player.Caps.Value}." : "A millî maç sayısı bilinmiyor.";
                        var teamNote = $"Vatandaşlık kaydından doğan federasyon inceleme adayı. {history} Oyuncu kaynağı: {wdUrl}. Önceki temsil ve FIFA kararı kontrol edilmeli.";
                        findings.Add(new EvidenceFinding("Millî takım", label, FifaUrl, teamNote));
                    }
                }
            }
        }

        if (entity.TryGetProperty("sitelinks", out var sitelinks))
        {
            if (sitelinks.TryGetProperty("enwiki", out var en) && en.TryGetProperty("title", out var enTitle) && enTitle.GetString() is string et)
                findings.AddRange(await ScanWikipediaAsync(WpEnHost, et, FamilyEn, player.Nations, ct));
            if (sitelinks.TryGetProperty("trwiki", out var tr) && tr.TryGetProperty("title", out var trTitle) && trTitle.GetString() is string tt)
                findings.AddRange(await ScanWikipediaAsync(WpTrHost, tt, FamilyTr, player.Nations, ct));
        }

        return findings;
    }

    public static async Task<int?> ResearchPlayerFullAsync(
        StorageService storage,
        WikimediaService wikimedia,
        TransfermarktService? transfermarkt,
        string uid,
        bool includeHeritageHints = true,
        CancellationToken ct = default)
    {
        var player = storage.GetPlayerByUid(uid)
            ?? throw new InvalidOperationException("Oyuncu bulunamadı.");

        var wikiFindings = await wikimedia.ResearchAsync(player, ct);
        var combined = new List<EvidenceFinding>(wikiFindings ?? []);

        var hasOrigin = combined.Any(f =>
            (f.Kind == "Vatandaşlık" && !string.IsNullOrEmpty(f.Country)) ||
            (f.Kind == "Aile kökeni" && !string.IsNullOrEmpty(f.Country)));

        List<EvidenceFinding>? tmFindings = null;
        if (!hasOrigin && transfermarkt is not null)
        {
            tmFindings = await transfermarkt.ResearchAsync(player, ct);
            if (tmFindings is not null)
                combined.AddRange(tmFindings);
        }

        if (includeHeritageHints)
        {
            var foundKeys = new HashSet<string>(
                combined.Where(f => !string.IsNullOrEmpty(f.Country)).Select(f => Countries.CountryKey(f.Country)),
                StringComparer.Ordinal);
            foreach (var hint in HeritageDetector.Detect(player.Name, player.Nations))
            {
                if (foundKeys.Contains(Countries.CountryKey(hint.Country)))
                    continue;
                var searchUrl = $"{WdHost}/wiki/Special:Search?search={Uri.EscapeDataString(player.Name)}";
                var note = $"Otomatik isim/köken analizi ({hint.Confidence} güven): {hint.Reason}. Mevcut FM uyrukları: {player.NationsDisplay}. Doğrulayıp tek tıkla 2. vatandaşlık olarak onaylayabilirsiniz.";
                combined.Add(new EvidenceFinding("Vatandaşlık", hint.Country, searchUrl, note));
                if (!player.Caps.HasValue || player.Caps.Value == 0)
                {
                    var teamNote = $"Olası {hint.Country} kökeni ve A millî uygunluğu (A maç: {player.CapsDisplay}). Doğrulama sonrası millî takım tercihi yönetilebilir.";
                    combined.Add(new EvidenceFinding("Millî takım", hint.Country, FifaUrl, teamNote));
                }
            }
        }

        var added = 0;
        using (var conn = storage.OpenConnection())
        using (var tx = conn.BeginTransaction())
        {
            foreach (var f in combined)
                added += storage.AddEvidenceCore(conn, tx, uid, f.Kind, f.Country, f.Url, f.Note);

            storage.Log(conn, tx, "Kaynak taraması", new
            {
                uid,
                wikimedia_eşleşti = wikiFindings is not null,
                transfermarkt_denendi = transfermarkt is not null && !hasOrigin,
                transfermarkt_eşleşti = tmFindings is not null,
                yeni = added
            });
            tx.Commit();
        }

        var matchedAny = wikiFindings is not null || tmFindings is not null || (includeHeritageHints && combined.Count > 0);
        return matchedAny ? added : null;
    }
}
