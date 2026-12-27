using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FMKokenEditoru.Models;

namespace FMKokenEditoru.Services;

public static class FmCsvReader
{
    private static readonly Dictionary<string, string[]> Aliases = new(StringComparer.Ordinal)
    {
        ["uid"] = ["uid", "unique id", "player id", "player_uid", "person_id", "id"],
        ["name"] = ["name", "player", "spieler", "oyuncu", "full name", "full_name"],
        ["birth"] = ["birth", "date of birth", "dob", "birth_date", "doğum tarihi"],
        ["citizenships"] = ["citizenships", "nationality", "nation", "nat", "nationalities", "milliyet", "uyruk"],
        ["extra"] = ["other nationalities", "second nationality", "third nationality", "second_nationality", "third_nationality", "ikinci uyruk"],
        ["team"] = ["senior_team", "declared nation", "declared for nation", "a millî takım"],
        ["caps"] = ["senior_caps", "international caps", "int caps", "a maç"],
        ["club"] = ["club", "kulüp", "team"],
        ["age"] = ["age", "yaş"],
        ["is_regen"] = ["regen", "newgen", "is_regen", "isregen", "generated", "is generated", "yapay"],
        ["qid"] = ["wikidata", "qid"]
    };

    private static readonly Regex UidRegex = new(@"^[0-9]+$", RegexOptions.Compiled);
    private static readonly Regex DmyRegex = new(@"^(\d{2})[./](\d{2})[./](\d{4})$", RegexOptions.Compiled);
    private static readonly Regex QidRegex = new(@"^Q[1-9][0-9]*$", RegexOptions.Compiled);

    // Zero-dependency Windows-1254 (Turkish ANSI) upper-half byte mapping (0x80..0xFF)
    private static readonly char[] Cp1254Table =
    [
        '\u20AC', '\u0081', '\u201A', '\u0192', '\u201E', '\u2026', '\u2020', '\u2021',
        '\u02C6', '\u2030', '\u0160', '\u2039', '\u0152', '\u008D', '\u008E', '\u008F',
        '\u0090', '\u2018', '\u2019', '\u201C', '\u201D', '\u2022', '\u2013', '\u2014',
        '\u02DC', '\u2122', '\u0161', '\u203A', '\u0153', '\u009D', '\u009E', '\u0178',
        '\u00A0', '\u00A1', '\u00A2', '\u00A3', '\u00A4', '\u00A5', '\u00A6', '\u00A7',
        '\u00A8', '\u00A9', '\u00AA', '\u00AB', '\u00AC', '\u00AD', '\u00AE', '\u00AF',
        '\u00B0', '\u00B1', '\u00B2', '\u00B3', '\u00B4', '\u00B5', '\u00B6', '\u00B7',
        '\u00B8', '\u00B9', '\u00BA', '\u00BB', '\u00BC', '\u00BD', '\u00BE', '\u00BF',
        '\u00C0', '\u00C1', '\u00C2', '\u00C3', '\u00C4', '\u00C5', '\u00C6', '\u00C7',
        '\u00C8', '\u00C9', '\u00CA', '\u00CB', '\u00CC', '\u00CD', '\u00CE', '\u00CF',
        '\u011E', '\u00D1', '\u00D2', '\u00D3', '\u00D4', '\u00D5', '\u00D6', '\u00D7',
        '\u00D8', '\u00D9', '\u00DA', '\u00DB', '\u00DC', '\u0130', '\u015E', '\u00DF',
        '\u00E0', '\u00E1', '\u00E2', '\u00E3', '\u00E4', '\u00E5', '\u00E6', '\u00E7',
        '\u00E8', '\u00E9', '\u00EA', '\u00EB', '\u00EC', '\u00ED', '\u00EE', '\u00EF',
        '\u011F', '\u00F1', '\u00F2', '\u00F3', '\u00F4', '\u00F5', '\u00F6', '\u00F7',
        '\u00F8', '\u00F9', '\u00FA', '\u00FB', '\u00FC', '\u0131', '\u015F', '\u00FF'
    ];

    public static string ReadTextAutoEncoding(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
        try
        {
            var utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return utf8Strict.GetString(bytes).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            var sb = new StringBuilder(bytes.Length);
            foreach (var b in bytes)
                sb.Append(b < 0x80 ? (char)b : Cp1254Table[b - 0x80]);
            return sb.ToString();
        }
    }

    public static string NormalizePlayerName(string rawName)
    {
        var trimmed = (rawName ?? "").Trim();
        var commaIdx = trimmed.IndexOf(',');
        if (commaIdx > 0 && trimmed.IndexOf(',', commaIdx + 1) < 0)
        {
            var last = trimmed[..commaIdx].Trim();
            var first = trimmed[(commaIdx + 1)..].Trim();
            if (!string.IsNullOrEmpty(first) && !string.IsNullOrEmpty(last))
                return $"{first} {last}";
        }
        return trimmed;
    }

    private static string GenerateSyntheticUid(string name, string nations, string club, string age, int attempt)
    {
        // Deterministic positive 10-digit synthetic UID prefixed with "9" when CSV lacks a UID column.
        unchecked
        {
            ulong hash = 14695981039346656037UL;
            var key = attempt == 0
                ? $"{name}|{nations}|{club}|{age}"
                : $"{name}|{nations}|{club}|{age}#{attempt}";
            foreach (var ch in key)
            {
                hash ^= ch;
                hash *= 1099511628211UL;
            }
            var tail = (hash % 900000000UL) + 100000000UL;
            return $"9{tail}";
        }
    }

    public static List<PlayerRecord> ReadFm26(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is ".html" or ".htm")
            return ReadGenieScoutHtml(path);
        if (ext == ".txt")
            return ReadGenieScoutTxt(path);

        var text = ReadTextAutoEncoding(path);
        var lineStart = 0;
        var textLen = text.Length;

        string? NextLine()
        {
            if (lineStart >= textLen)
                return null;
            var idx = text.IndexOfAny(['\r', '\n'], lineStart);
            string line;
            if (idx < 0)
            {
                line = text[lineStart..];
                lineStart = textLen;
            }
            else
            {
                line = text[lineStart..idx];
                lineStart = idx + 1;
                if (lineStart < textLen && text[idx] == '\r' && text[lineStart] == '\n')
                    lineStart++;
            }
            return line;
        }

        var headerLine = NextLine();
        if (string.IsNullOrWhiteSpace(headerLine))
            return [];

        var known = new HashSet<string>(Aliases.Values.SelectMany(a => a), StringComparer.OrdinalIgnoreCase);
        var delimiter = new[] { ';', ',', '\t' }
            .OrderByDescending(sep => ParseCsvLine(headerLine, sep).Count(c => known.Contains(c.Trim())))
            .First();

        var headers = ParseCsvLine(headerLine, delimiter);
        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            var key = headers[i].Trim();
            if (!headerIndex.ContainsKey(key))
                headerIndex[key] = i;
        }

        int[] Cols(string key) =>
            Aliases[key].Where(headerIndex.ContainsKey).Select(a => headerIndex[a]).Distinct().ToArray();

        var uidCols = Cols("uid");
        var nameCols = Cols("name");
        var birthCols = Cols("birth");
        var citizenCols = Cols("citizenships");
        var extraCols = Cols("extra");
        var teamCols = Cols("team");
        var capsCols = Cols("caps");
        var clubCols = Cols("club");
        var ageCols = Cols("age");
        var regenCols = Cols("is_regen");
        var qidCols = Cols("qid");

        var hasUidColumn = uidCols.Length > 0;
        if (nameCols.Length == 0)
            throw new InvalidDataException("CSV dosyasında oyuncu adı (Name / Oyuncu) sütunu gerekli.");

        var nationSplitChars = delimiter == ',' ? new[] { '|', ';', '/' } : new[] { '|', ';', ',', '/' };
        var players = new List<PlayerRecord>(16384);
        var seenSynthetic = new HashSet<string>(StringComparer.Ordinal);
        var fields = new List<string>(headers.Count);
        var cellBuf = new StringBuilder(64);
        var lineNum = 0;

        string FirstOf(int[] cols)
        {
            for (var i = 0; i < cols.Length; i++)
            {
                var idx = cols[i];
                if (idx < fields.Count)
                {
                    var v = fields[idx].Trim();
                    if (v.Length > 0)
                        return v;
                }
            }
            return "";
        }

        while (NextLine() is { } line)
        {
            lineNum++;
            if (string.IsNullOrWhiteSpace(line))
                continue;

            ParseCsvLineInto(line, delimiter, fields, cellBuf);
            if (fields.Count > headers.Count)
                throw new InvalidDataException($"CSV satır {lineNum + 1}: Sütun sayısı başlıkla uyuşmuyor.");

            try
            {
                var name = NormalizePlayerName(FirstOf(nameCols));
                if (name.Length == 0)
                    continue;

                var nations = new List<string>(3);
                for (var i = 0; i < citizenCols.Length; i++)
                    AddNations(citizenCols[i], fields, nationSplitChars, nations);
                for (var i = 0; i < extraCols.Length; i++)
                    AddNations(extraCols[i], fields, nationSplitChars, nations);

                string uid;
                if (hasUidColumn)
                {
                    var rawUid = FirstOf(uidCols);
                    if (!UidRegex.IsMatch(rawUid) || !long.TryParse(rawUid, out var uidNum) || uidNum <= 0)
                        throw new InvalidDataException("Pozitif FM UID gerekli.");
                    uid = uidNum.ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    var natKey = nations.Count == 1 ? nations[0] : string.Join("|", nations);
                    var club = FirstOf(clubCols);
                    var age = FirstOf(ageCols);
                    var attempt = 0;
                    uid = GenerateSyntheticUid(name, natKey, club, age, attempt);
                    while (!seenSynthetic.Add(uid))
                    {
                        attempt++;
                        uid = GenerateSyntheticUid(name, natKey, club, age, attempt);
                    }
                }

                var birth = FirstOf(birthCols);
                if (birth.Length > 0)
                {
                    var m = DmyRegex.Match(birth);
                    if (m.Success)
                        birth = $"{m.Groups[3].Value}-{m.Groups[2].Value}-{m.Groups[1].Value}";
                    if (!DateOnly.TryParseExact(birth, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                        throw new InvalidDataException($"Geçersiz doğum tarihi: {birth}");
                    birth = parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }

                int? caps = null;
                var capsRaw = FirstOf(capsCols);
                if (capsRaw.Length > 0)
                {
                    if (int.TryParse(capsRaw, NumberStyles.None, CultureInfo.InvariantCulture, out var capsVal) && capsVal >= 0)
                        caps = capsVal;
                    else if (hasUidColumn)
                        throw new InvalidDataException("A millî maç sayısı sıfır veya pozitif tam sayı olmalı.");
                }

                int? isRegen = null;
                if (regenCols.Length > 0)
                {
                    var regenRaw = FirstOf(regenCols).ToLowerInvariant();
                    if (regenRaw is "1" or "true" or "yes" or "evet" or "r" or "regen" or "newgen" or "yapay" or "y")
                        isRegen = 1;
                    else if (regenRaw is "0" or "false" or "no" or "hayır" or "hayir" or "gerçek" or "gercek" or "real" or "n")
                        isRegen = 0;
                }

                var qid = FirstOf(qidCols);
                if (qid.Length > 0 && !QidRegex.IsMatch(qid))
                    throw new InvalidDataException("Wikidata kimliği Q ile başlamalı.");

                players.Add(new PlayerRecord(uid, name, birth, nations, FirstOf(teamCols), caps, qid, isRegen));
            }
            catch (Exception ex) when (ex is not InvalidDataException || !ex.Message.StartsWith("CSV satır"))
            {
                throw new InvalidDataException($"CSV satır {lineNum + 1}: {ex.Message}", ex);
            }
        }

        return players;
    }

    private static void AddNations(int idx, List<string> fields, char[] splitChars, List<string> target)
    {
        if (idx >= fields.Count)
            return;
        var raw = fields[idx];
        if (raw.Length == 0)
            return;
        var parts = raw.Split(splitChars, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length > 0 && !target.Contains(part, StringComparer.Ordinal))
                target.Add(part);
        }
    }

    private static readonly Regex HtmlThRegex = new(@"<th[^>]*>(.*?)</th>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex HtmlTdRegex = new(@"<td[^>]*>(.*?)</td>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
    private static readonly Regex HtmlTrRegex = new(@"<tr[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static List<PlayerRecord> ReadGenieScoutHtml(string path)
    {
        var text = ReadTextAutoEncoding(path);
        var players = new List<PlayerRecord>(16384);
        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        int[] uidCols = [], nameCols = [], birthCols = [], citizenCols = [], extraCols = [], teamCols = [], capsCols = [], clubCols = [], ageCols = [], regenCols = [], qidCols = [];
        var hasHeaders = false;
        var hasUidColumn = false;
        var seenSynthetic = new HashSet<string>(StringComparer.Ordinal);
        char[] nationSplitChars = ['|', ';', '/', ','];

        int[] Cols(string key) =>
            Aliases[key].Where(headerIndex.ContainsKey).Select(a => headerIndex[a]).Distinct().ToArray();

        static string CleanHtml(string raw) =>
            System.Net.WebUtility.HtmlDecode(raw).Trim();

        foreach (Match tr in HtmlTrRegex.Matches(text))
        {
            var inner = tr.Groups[1].Value;
            if (!hasHeaders)
            {
                var ths = HtmlThRegex.Matches(inner);
                if (ths.Count == 0) continue;
                for (var i = 0; i < ths.Count; i++)
                {
                    var key = CleanHtml(ths[i].Groups[1].Value);
                    if (!headerIndex.ContainsKey(key))
                        headerIndex[key] = i;
                }
                uidCols = Cols("uid");
                nameCols = Cols("name");
                birthCols = Cols("birth");
                citizenCols = Cols("citizenships");
                extraCols = Cols("extra");
                teamCols = Cols("team");
                capsCols = Cols("caps");
                clubCols = Cols("club");
                ageCols = Cols("age");
                regenCols = Cols("is_regen");
                qidCols = Cols("qid");
                hasUidColumn = uidCols.Length > 0;
                hasHeaders = nameCols.Length > 0;
                continue;
            }

            var tds = HtmlTdRegex.Matches(inner);
            if (tds.Count == 0) continue;

            var fields = new List<string>(tds.Count);
            for (var i = 0; i < tds.Count; i++)
                fields.Add(CleanHtml(tds[i].Groups[1].Value));

            var rec = BuildRecord(fields, hasUidColumn, uidCols, nameCols, birthCols, citizenCols, extraCols, teamCols, capsCols, clubCols, ageCols, regenCols, qidCols, nationSplitChars, seenSynthetic);
            if (rec is not null)
                players.Add(rec);
        }

        if (!hasHeaders)
            throw new InvalidDataException("HTML dosyasında FM Genie Scout oyuncu tablosu bulunamadı.");
        return players;
    }

    private static List<PlayerRecord> ReadGenieScoutTxt(string path)
    {
        var text = ReadTextAutoEncoding(path);
        var lineStart = 0;
        var textLen = text.Length;
        string? NextLine()
        {
            if (lineStart >= textLen) return null;
            var idx = text.IndexOfAny(['\r', '\n'], lineStart);
            string line;
            if (idx < 0)
            {
                line = text[lineStart..];
                lineStart = textLen;
            }
            else
            {
                line = text[lineStart..idx];
                lineStart = idx + 1;
                if (lineStart < textLen && text[idx] == '\r' && text[lineStart] == '\n')
                    lineStart++;
            }
            return line;
        }

        var headerLine = NextLine();
        if (string.IsNullOrWhiteSpace(headerLine))
            return [];

        var headerParts = headerLine.Split('|');
        var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headerParts.Length; i++)
        {
            var key = headerParts[i].Trim();
            if (!headerIndex.ContainsKey(key))
                headerIndex[key] = i;
        }

        int[] Cols(string key) =>
            Aliases[key].Where(headerIndex.ContainsKey).Select(a => headerIndex[a]).Distinct().ToArray();

        var uidCols = Cols("uid");
        var nameCols = Cols("name");
        var birthCols = Cols("birth");
        var citizenCols = Cols("citizenships");
        var extraCols = Cols("extra");
        var teamCols = Cols("team");
        var capsCols = Cols("caps");
        var clubCols = Cols("club");
        var ageCols = Cols("age");
        var regenCols = Cols("is_regen");
        var qidCols = Cols("qid");

        if (nameCols.Length == 0)
            throw new InvalidDataException("TXT dosyasında oyuncu adı (Name / Oyuncu) sütunu gerekli.");

        var hasUidColumn = uidCols.Length > 0;
        var players = new List<PlayerRecord>(16384);
        var seenSynthetic = new HashSet<string>(StringComparer.Ordinal);
        char[] nationSplitChars = ['|', ';', '/', ','];
        var fields = new List<string>(headerParts.Length);

        while (NextLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("---", StringComparison.Ordinal))
                continue;
            var parts = line.Split('|');
            fields.Clear();
            for (var i = 0; i < parts.Length; i++)
                fields.Add(parts[i].Trim());

            var rec = BuildRecord(fields, hasUidColumn, uidCols, nameCols, birthCols, citizenCols, extraCols, teamCols, capsCols, clubCols, ageCols, regenCols, qidCols, nationSplitChars, seenSynthetic);
            if (rec is not null)
                players.Add(rec);
        }

        return players;
    }

    private static PlayerRecord? BuildRecord(
        List<string> fields,
        bool hasUidColumn,
        int[] uidCols,
        int[] nameCols,
        int[] birthCols,
        int[] citizenCols,
        int[] extraCols,
        int[] teamCols,
        int[] capsCols,
        int[] clubCols,
        int[] ageCols,
        int[] regenCols,
        int[] qidCols,
        char[] nationSplitChars,
        HashSet<string> seenSynthetic)
    {
        string FirstOf(int[] cols)
        {
            for (var i = 0; i < cols.Length; i++)
            {
                var idx = cols[i];
                if (idx < fields.Count)
                {
                    var v = fields[idx].Trim();
                    if (v.Length > 0) return v;
                }
            }
            return "";
        }

        var name = NormalizePlayerName(FirstOf(nameCols));
        if (name.Length == 0) return null;

        var nations = new List<string>(3);
        for (var i = 0; i < citizenCols.Length; i++)
            AddNations(citizenCols[i], fields, nationSplitChars, nations);
        for (var i = 0; i < extraCols.Length; i++)
            AddNations(extraCols[i], fields, nationSplitChars, nations);

        string uid;
        if (hasUidColumn)
        {
            var rawUid = FirstOf(uidCols);
            if (!UidRegex.IsMatch(rawUid) || !long.TryParse(rawUid, out var uidNum) || uidNum <= 0)
                return null;
            uid = uidNum.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            var natKey = nations.Count == 1 ? nations[0] : string.Join("|", nations);
            var club = FirstOf(clubCols);
            var age = FirstOf(ageCols);
            var attempt = 0;
            uid = GenerateSyntheticUid(name, natKey, club, age, attempt);
            while (!seenSynthetic.Add(uid))
            {
                attempt++;
                uid = GenerateSyntheticUid(name, natKey, club, age, attempt);
            }
        }

        var birth = FirstOf(birthCols);
        if (birth.Length > 0)
        {
            var m = DmyRegex.Match(birth);
            if (m.Success)
                birth = $"{m.Groups[3].Value}-{m.Groups[2].Value}-{m.Groups[1].Value}";
            if (DateOnly.TryParseExact(birth, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                birth = parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            else
                birth = "";
        }

        int? caps = null;
        var capsRaw = FirstOf(capsCols);
        if (capsRaw.Length > 0 && int.TryParse(capsRaw, NumberStyles.None, CultureInfo.InvariantCulture, out var capsVal) && capsVal >= 0)
            caps = capsVal;

        int? isRegen = null;
        if (regenCols.Length > 0)
        {
            var regenRaw = FirstOf(regenCols).ToLowerInvariant();
            if (regenRaw is "1" or "true" or "yes" or "evet" or "r" or "regen" or "newgen" or "yapay" or "y")
                isRegen = 1;
            else if (regenRaw is "0" or "false" or "no" or "hayır" or "hayir" or "gerçek" or "gercek" or "real" or "n")
                isRegen = 0;
        }

        var qid = FirstOf(qidCols);
        if (qid.Length > 0 && !QidRegex.IsMatch(qid))
            qid = "";

        return new PlayerRecord(uid, name, birth, nations, FirstOf(teamCols), caps, qid, isRegen);
    }

    private static List<string> ParseCsvLine(string line, char delimiter)
    {
        var result = new List<string>();
        ParseCsvLineInto(line, delimiter, result, new StringBuilder());
        return result;
    }

    private static void ParseCsvLineInto(string line, char delimiter, List<string> result, StringBuilder current)
    {
        result.Clear();
        current.Clear();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }
            }
            else
            {
                if (ch == '"')
                {
                    inQuotes = true;
                }
                else if (ch == delimiter)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(ch);
                }
            }
        }
        result.Add(current.ToString());
    }
}
