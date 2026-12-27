using System.Text.Encodings.Web;
using System.Text.Json;
using FMKokenEditoru.Models;
using Microsoft.Data.Sqlite;

namespace FMKokenEditoru.Services;

public sealed class StorageService
{
    public static readonly string[] Kinds = ["Vatandaşlık", "Aile kökeni", "Millî takım", "Millî takım dönüşü"];

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    private static readonly JsonSerializerOptions CompactJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS player (
            uid TEXT PRIMARY KEY, name TEXT NOT NULL, birth TEXT NOT NULL,
            nations TEXT NOT NULL, team TEXT NOT NULL, caps INTEGER, qid TEXT NOT NULL,
            is_regen INTEGER, name_norm TEXT NOT NULL DEFAULT '', nations_norm TEXT NOT NULL DEFAULT ''
        );
        CREATE TABLE IF NOT EXISTS evidence (
            id INTEGER PRIMARY KEY, uid TEXT NOT NULL REFERENCES player,
            kind TEXT NOT NULL, country TEXT NOT NULL, url TEXT NOT NULL, note TEXT NOT NULL,
            UNIQUE(uid,kind,country,url,note)
        );
        CREATE TABLE IF NOT EXISTS proposal (
            id INTEGER PRIMARY KEY, evidence_id INTEGER NOT NULL UNIQUE REFERENCES evidence,
            status TEXT NOT NULL DEFAULT 'Bekliyor',
            applied INTEGER NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS audit (
            id INTEGER PRIMARY KEY, at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            action TEXT NOT NULL, details TEXT NOT NULL, undone INTEGER NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS cache (
            key TEXT PRIMARY KEY, fetched REAL NOT NULL, body TEXT NOT NULL
        );
        """;

    private const string ReviewViewSql = """
        DROP VIEW IF EXISTS review;
        CREATE VIEW review AS
        SELECT p.id, p.status, p.applied, e.uid, e.kind, e.country, e.url, e.note,
               f.name, f.birth, f.nations, f.team, f.caps
        FROM proposal p JOIN evidence e ON e.id=p.evidence_id JOIN player f ON f.uid=e.uid;
        """;

    public string DbPath { get; private set; }

    public StorageService(string dbPath)
    {
        DbPath = dbPath;
        Initialize();
    }

    public void SwitchDatabase(string dbPath)
    {
        DbPath = dbPath;
        Initialize();
    }

    public SqliteConnection OpenConnection()
    {
        var dir = Path.GetDirectoryName(DbPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var conn = new SqliteConnection($"Data Source={DbPath};Default Timeout=15");
        conn.Open();
        conn.CreateFunction("tr_norm", (string? s) => Countries.Normalize(s));
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys=ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    public void Initialize()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA journal_mode=WAL; " + SchemaSql;
        cmd.ExecuteNonQuery();

        var hasApplied = false;
        using (var info = conn.CreateCommand())
        {
            info.CommandText = "PRAGMA table_info(proposal);";
            using var reader = info.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(1) == "applied")
                    hasApplied = true;
            }
        }
        if (!hasApplied)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE proposal ADD COLUMN applied INTEGER NOT NULL DEFAULT 0;";
            alter.ExecuteNonQuery();
        }

        var hasIsRegen = false;
        var hasNameNorm = false;
        var hasNationsNorm = false;
        using (var pInfo = conn.CreateCommand())
        {
            pInfo.CommandText = "PRAGMA table_info(player);";
            using var reader = pInfo.ExecuteReader();
            while (reader.Read())
            {
                var col = reader.GetString(1);
                if (col == "is_regen") hasIsRegen = true;
                else if (col == "name_norm") hasNameNorm = true;
                else if (col == "nations_norm") hasNationsNorm = true;
            }
        }
        if (!hasIsRegen)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE player ADD COLUMN is_regen INTEGER;";
            alter.ExecuteNonQuery();
        }
        if (!hasNameNorm)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE player ADD COLUMN name_norm TEXT NOT NULL DEFAULT '';";
            alter.ExecuteNonQuery();
        }
        if (!hasNationsNorm)
        {
            using var alter = conn.CreateCommand();
            alter.CommandText = "ALTER TABLE player ADD COLUMN nations_norm TEXT NOT NULL DEFAULT '';";
            alter.ExecuteNonQuery();
        }

        // Backfill normalized search columns for existing rows missing them
        long missingNorm;
        using (var cnt = conn.CreateCommand())
        {
            cnt.CommandText = "SELECT count(*) FROM player WHERE name_norm = '' AND name <> '';";
            missingNorm = (long)(cnt.ExecuteScalar() ?? 0L);
        }
        if (missingNorm > 0)
        {
            using var tx = conn.BeginTransaction();
            using var sel = conn.CreateCommand();
            sel.Transaction = tx;
            sel.CommandText = "SELECT uid, name, nations FROM player WHERE name_norm = '' AND name <> '';";
            var updates = new List<(string Uid, string NameNorm, string NationsNorm)>((int)Math.Min(missingNorm, 200000));
            using (var r = sel.ExecuteReader())
            {
                while (r.Read())
                {
                    updates.Add((r.GetString(0), Countries.Normalize(r.GetString(1)), Countries.Normalize(r.GetString(2))));
                }
            }
            using var upd = conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE player SET name_norm = $nn, nations_norm = $natn WHERE uid = $u;";
            var pNn = upd.Parameters.Add("$nn", SqliteType.Text);
            var pNatn = upd.Parameters.Add("$natn", SqliteType.Text);
            var pU = upd.Parameters.Add("$u", SqliteType.Text);
            foreach (var (uid, nn, natn) in updates)
            {
                pNn.Value = nn;
                pNatn.Value = natn;
                pU.Value = uid;
                upd.ExecuteNonQuery();
            }
            tx.Commit();
        }

        using (var idx = conn.CreateCommand())
        {
            idx.CommandText = """
                CREATE INDEX IF NOT EXISTS idx_player_name_norm ON player(name_norm);
                CREATE INDEX IF NOT EXISTS idx_player_nations_norm ON player(nations_norm);
                CREATE INDEX IF NOT EXISTS idx_player_caps ON player(caps);
                CREATE INDEX IF NOT EXISTS idx_player_is_regen ON player(is_regen);
                """;
            idx.ExecuteNonQuery();
        }

        using var view = conn.CreateCommand();
        view.CommandText = ReviewViewSql;
        view.ExecuteNonQuery();
    }

    public void Log(SqliteConnection conn, SqliteTransaction? tx, string action, object details)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT INTO audit(action, details) VALUES ($a, $d);";
        cmd.Parameters.AddWithValue("$a", action);
        cmd.Parameters.AddWithValue("$d", JsonSerializer.Serialize(details, CompactJson));
        cmd.ExecuteNonQuery();
    }

    public int ImportPlayers(string csvPath, string platform)
    {
        var records = FmCsvReader.ReadFm26(csvPath);
        var isLargeBatch = records.Count > 500;
        using var conn = OpenConnection();
        if (isLargeBatch)
        {
            using var fast = conn.CreateCommand();
            fast.CommandText = "PRAGMA synchronous=OFF; PRAGMA cache_size=-64000; PRAGMA temp_store=MEMORY;";
            fast.ExecuteNonQuery();
        }
        using var tx = conn.BeginTransaction();
        var inserted = 0;

        using var check = conn.CreateCommand();
        check.Transaction = tx;
        check.CommandText = "SELECT name, birth, nations, team, caps, qid FROM player WHERE uid=$u;";
        var pCheckUid = check.Parameters.Add("$u", SqliteType.Text);

        using var ins = conn.CreateCommand();
        ins.Transaction = tx;
        ins.CommandText = "INSERT OR IGNORE INTO player(uid, name, birth, nations, team, caps, qid, is_regen, name_norm, nations_norm) VALUES ($u,$n,$b,$nat,$t,$c,$q,$r,$nn,$natn);";
        var pUid = ins.Parameters.Add("$u", SqliteType.Text);
        var pName = ins.Parameters.Add("$n", SqliteType.Text);
        var pBirth = ins.Parameters.Add("$b", SqliteType.Text);
        var pNat = ins.Parameters.Add("$nat", SqliteType.Text);
        var pTeam = ins.Parameters.Add("$t", SqliteType.Text);
        var pCaps = ins.Parameters.Add("$c", SqliteType.Integer);
        var pQid = ins.Parameters.Add("$q", SqliteType.Text);
        var pRegen = ins.Parameters.Add("$r", SqliteType.Integer);
        var pNameNorm = ins.Parameters.Add("$nn", SqliteType.Text);
        var pNatNorm = ins.Parameters.Add("$natn", SqliteType.Text);

        foreach (var p in records)
        {
            var nationsJson = JsonSerializer.Serialize(p.Nations, CompactJson);
            if (!isLargeBatch)
            {
                pCheckUid.Value = p.Uid;
                using var reader = check.ExecuteReader();
                if (reader.Read())
                {
                    var same =
                        reader.GetString(0) == p.Name &&
                        reader.GetString(1) == p.Birth &&
                        reader.GetString(2) == nationsJson &&
                        reader.GetString(3) == p.Team &&
                        (reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4)) == p.Caps &&
                        reader.GetString(5) == p.Qid;
                    if (!same)
                        throw new InvalidOperationException($"UID {p.Uid} farklı bilgilerle kayıtlı. Yeni proje kullanın veya CSV'yi düzeltin.");
                    continue;
                }
            }

            pUid.Value = p.Uid;
            pName.Value = p.Name;
            pBirth.Value = p.Birth;
            pNat.Value = nationsJson;
            pTeam.Value = p.Team;
            pCaps.Value = p.Caps.HasValue ? p.Caps.Value : DBNull.Value;
            pQid.Value = p.Qid;
            pRegen.Value = p.IsRegen.HasValue ? p.IsRegen.Value : DBNull.Value;
            pNameNorm.Value = Countries.Normalize(p.Name);
            pNatNorm.Value = Countries.Normalize(nationsJson);
            inserted += ins.ExecuteNonQuery();
        }

        Log(conn, tx, "CSV içe aktarma", new { platform, dosya = Path.GetFileName(csvPath), eklenen = inserted });
        tx.Commit();
        if (isLargeBatch)
        {
            using var restore = conn.CreateCommand();
            restore.CommandText = "PRAGMA synchronous=NORMAL;";
            restore.ExecuteNonQuery();
        }
        return inserted;
    }

    public int GetTotalPlayerCount()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT count(*) FROM player;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public int ImportSamplePlayers()
    {
        var samples = new PlayerRecord[]
        {
            new("900000001", "Ahmet Aslan", "2003-05-10", ["Avusturya"], "", 0, ""),
            new("900000002", "Şahin Yıldız", "2002-01-15", ["Almanya"], "Almanya", 2, ""),
            new("900000003", "Efe Demir", "2004-03-22", ["Hollanda"], "", 0, ""),
            new("900000004", "Deniz Örnek", "2001-04-12", ["Türkiye", "Almanya"], "Almanya", 2, ""),
            new("900000005", "Adem Berisha", "2003-09-18", ["İsviçre"], "", 0, ""),
            new("900000006", "Edin Kolasinac", "2002-11-04", ["Almanya"], "", 0, ""),
            new("900000007", "Youssef Hakimi", "2004-07-09", ["İspanya"], "", 0, ""),
            new("900000008", "Alexis Exemple", "2000-08-03", ["Fransa"], "", null, ""),
            new("900000009", "Samira Exemplo", "1999-11-17", ["Brezilya", "Portekiz", "İspanya"], "Portekiz", 0, "")
        };

        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        var inserted = 0;
        foreach (var p in samples)
        {
            var nationsJson = JsonSerializer.Serialize(p.Nations, CompactJson);
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT OR IGNORE INTO player(uid, name, birth, nations, team, caps, qid, is_regen, name_norm, nations_norm) VALUES ($u,$n,$b,$nat,$t,$c,$q,0,$nn,$natn);";
            ins.Parameters.AddWithValue("$u", p.Uid);
            ins.Parameters.AddWithValue("$n", p.Name);
            ins.Parameters.AddWithValue("$b", p.Birth);
            ins.Parameters.AddWithValue("$nat", nationsJson);
            ins.Parameters.AddWithValue("$t", p.Team);
            ins.Parameters.AddWithValue("$c", p.Caps.HasValue ? p.Caps.Value : DBNull.Value);
            ins.Parameters.AddWithValue("$q", p.Qid);
            ins.Parameters.AddWithValue("$nn", Countries.Normalize(p.Name));
            ins.Parameters.AddWithValue("$natn", Countries.Normalize(nationsJson));
            inserted += ins.ExecuteNonQuery();
        }
        Log(conn, tx, "Örnek veri yüklendi", new { eklenen = inserted });
        tx.Commit();
        return inserted;
    }

    public List<string> GetAllCountries()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT nations FROM player;";
        var set = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var raw = reader.GetString(0);
            if (string.IsNullOrWhiteSpace(raw) || raw == "[]") continue;
            var nations = JsonSerializer.Deserialize<List<string>>(raw);
            if (nations is null) continue;
            foreach (var n in nations)
            {
                var c = Countries.CanonicalCountry(n);
                if (!string.IsNullOrWhiteSpace(c))
                    set.Add(c);
            }
        }
        return [.. set];
    }

    public List<PlayerRecord> GetPlayers(string? searchTerm = null, string mode = "Tümü", string? countryFilter = null, int limit = 0, string originFilter = "Tümü", int offset = 0)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        var raw = (searchTerm ?? "").Trim();
        var norm = Countries.Normalize(raw);
        var filterCountryKey = !string.IsNullOrWhiteSpace(countryFilter) && countryFilter != "Tüm ülkeler"
            ? Countries.CountryKey(countryFilter)
            : "";

        var clauses = new List<string>();
        if (!string.IsNullOrEmpty(raw))
        {
            clauses.Add("(name_norm LIKE $n OR uid LIKE $r OR nations_norm LIKE $n)");
            cmd.Parameters.AddWithValue("$n", $"%{norm}%");
            cmd.Parameters.AddWithValue("$r", $"%{raw}%");
        }
        if (mode == "Çift/Çoklu vatandaşlık")
            clauses.Add("json_array_length(nations) > 1");
        else if (mode == "Tek vatandaşlık")
            clauses.Add("json_array_length(nations) <= 1");
        else if (mode == "Millî takım seçebilir")
            clauses.Add("json_array_length(nations) > 1 AND (caps IS NULL OR caps = 0)");

        if (originFilter == "Gerçek oyuncular")
            clauses.Add("is_regen = 0");
        else if (originFilter == "Yapay (Newgen)")
            clauses.Add("is_regen = 1");
        else if (originFilter == "Belirtilmemiş")
            clauses.Add("is_regen IS NULL");

        var whereSql = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
        var sql = $"SELECT uid, name, birth, nations, team, caps, qid, is_regen FROM player {whereSql} ORDER BY name COLLATE NOCASE, uid";
        if (limit > 0 && mode != "Olası köken adayı" && string.IsNullOrEmpty(filterCountryKey))
            sql += offset > 0 ? $" LIMIT {limit} OFFSET {offset}" : $" LIMIT {limit}";
        sql += ";";

        cmd.CommandText = sql;

        var list = new List<PlayerRecord>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var nations = JsonSerializer.Deserialize<List<string>>(reader.GetString(3)) ?? [];
            var caps = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5);
            var isRegen = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7);
            var name = reader.GetString(1);
            var team = reader.GetString(4);
            var hints = HeritageDetector.Detect(name, nations);
            if (mode == "Olası köken adayı" && hints.Count == 0)
                continue;
            if (!string.IsNullOrEmpty(filterCountryKey))
            {
                var matchesNation = nations.Any(n => Countries.CountryKey(n) == filterCountryKey);
                var matchesHint = hints.Any(h => Countries.CountryKey(h.Country) == filterCountryKey);
                if (!matchesNation && !matchesHint)
                    continue;
            }

            var badges = nations.Select(n => new NationBadge(Countries.IsoCode(n), Countries.CanonicalCountry(n))).ToList();
            list.Add(new PlayerRecord(
                reader.GetString(0),
                name,
                reader.GetString(2),
                nations,
                team,
                caps,
                reader.GetString(6),
                isRegen)
            {
                HasHeritageHint = hints.Count > 0,
                PrimaryHintCountry = hints.Count > 0 ? hints[0].Country : null,
                PrimaryHintReason = hints.Count > 0 ? hints[0].Reason : null,
                HeritageHintDisplay = hints.Count > 0
                    ? string.Join(", ", hints.Take(2).Select(h => $"{h.Country} ({h.Confidence})"))
                    : "—",
                EligibilityDisplay = HeritageDetector.NationalTeamEligibility(nations, team, caps),
                NationBadges = badges
            });
            if (limit > 0 && list.Count >= limit)
                break;
        }
        return list;
    }

    public PlayerRecord? GetPlayerByUid(string uid)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT uid, name, birth, nations, team, caps, qid, is_regen FROM player WHERE uid=$u;";
        cmd.Parameters.AddWithValue("$u", uid);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return null;
        var nations = JsonSerializer.Deserialize<List<string>>(reader.GetString(3)) ?? [];
        var caps = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5);
        var isRegen = reader.IsDBNull(7) ? (int?)null : reader.GetInt32(7);
        var name = reader.GetString(1);
        var team = reader.GetString(4);
        var hints = HeritageDetector.Detect(name, nations);
        var badges = nations.Select(n => new NationBadge(Countries.IsoCode(n), Countries.CanonicalCountry(n))).ToList();
        return new PlayerRecord(reader.GetString(0), name, reader.GetString(2), nations, team, caps, reader.GetString(6), isRegen)
        {
            HasHeritageHint = hints.Count > 0,
            PrimaryHintCountry = hints.Count > 0 ? hints[0].Country : null,
            PrimaryHintReason = hints.Count > 0 ? hints[0].Reason : null,
            HeritageHintDisplay = hints.Count > 0 ? string.Join(", ", hints.Take(2).Select(h => $"{h.Country} ({h.Confidence})")) : "—",
            EligibilityDisplay = HeritageDetector.NationalTeamEligibility(nations, team, caps),
            NationBadges = badges
        };
    }

    public int AddEvidence(string uid, string kind, string country, string url, string note)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        var count = AddEvidenceCore(conn, tx, uid, kind, country, url, note);
        tx.Commit();
        return count;
    }

    public int AddEvidenceCore(SqliteConnection conn, SqliteTransaction? tx, string uid, string kind, string country, string url, string note)
    {
        country = (country ?? "").Trim();
        url = (url ?? "").Trim();
        note = (note ?? "").Trim();

        if (!Kinds.Contains(kind) || string.IsNullOrEmpty(note) ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host))
            throw new ArgumentException("Kanıt türü, HTTPS bağlantısı ve kaynak açıklaması gerekli.");

        if (string.IsNullOrEmpty(country) && kind != "Aile kökeni")
            throw new ArgumentException("Ülke veya federasyon gerekli.");

        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "INSERT OR IGNORE INTO evidence(uid,kind,country,url,note) VALUES ($u,$k,$c,$url,$n);";
        cmd.Parameters.AddWithValue("$u", uid);
        cmd.Parameters.AddWithValue("$k", kind);
        cmd.Parameters.AddWithValue("$c", country);
        cmd.Parameters.AddWithValue("$url", url);
        cmd.Parameters.AddWithValue("$n", note);
        var affected = cmd.ExecuteNonQuery();
        if (affected > 0)
        {
            using var idCmd = conn.CreateCommand();
            idCmd.Transaction = tx;
            idCmd.CommandText = "SELECT last_insert_rowid();";
            var evId = (long)(idCmd.ExecuteScalar() ?? 0L);

            using var prop = conn.CreateCommand();
            prop.Transaction = tx;
            prop.CommandText = "INSERT INTO proposal(evidence_id) VALUES ($e);";
            prop.Parameters.AddWithValue("$e", evId);
            prop.ExecuteNonQuery();

            Log(conn, tx, "Kanıt eklendi", new { uid, kanıt = evId, tür = kind, ülke = country });
        }
        return affected;
    }

    public long? QuickApprove(string uid, string kind, string country, string url, string note)
    {
        country = (country ?? "").Trim();
        url = (url ?? "").Trim();
        note = (note ?? "").Trim();

        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        AddEvidenceCore(conn, tx, uid, kind, country, url, note);

        using var find = conn.CreateCommand();
        find.Transaction = tx;
        find.CommandText = """
            SELECT p.id FROM proposal p JOIN evidence e ON e.id=p.evidence_id
            WHERE e.uid=$u AND e.kind=$k AND e.country=$c AND e.url=$url AND e.note=$n;
            """;
        find.Parameters.AddWithValue("$u", uid);
        find.Parameters.AddWithValue("$k", kind);
        find.Parameters.AddWithValue("$c", country);
        find.Parameters.AddWithValue("$url", url);
        find.Parameters.AddWithValue("$n", note);
        var pidObj = find.ExecuteScalar();
        if (pidObj is long pid)
        {
            DecideCore(conn, tx, [pid], "Onaylandı");
            tx.Commit();
            return pid;
        }
        tx.Commit();
        return null;
    }

    public int QuickApproveBatch(IEnumerable<(string Uid, string Kind, string Country, string Url, string Note)> items)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        var pids = new List<long>();
        foreach (var (uid, kind, rawCountry, rawUrl, rawNote) in items)
        {
            var country = (rawCountry ?? "").Trim();
            var url = (rawUrl ?? "").Trim();
            var note = (rawNote ?? "").Trim();
            AddEvidenceCore(conn, tx, uid, kind, country, url, note);

            using var find = conn.CreateCommand();
            find.Transaction = tx;
            find.CommandText = """
                SELECT p.id FROM proposal p JOIN evidence e ON e.id=p.evidence_id
                WHERE e.uid=$u AND e.kind=$k AND e.country=$c AND e.url=$url AND e.note=$n;
                """;
            find.Parameters.AddWithValue("$u", uid);
            find.Parameters.AddWithValue("$k", kind);
            find.Parameters.AddWithValue("$c", country);
            find.Parameters.AddWithValue("$url", url);
            find.Parameters.AddWithValue("$n", note);
            if (find.ExecuteScalar() is long pid)
                pids.Add(pid);
        }
        var count = pids.Count > 0 ? DecideCore(conn, tx, pids, "Onaylandı") : 0;
        tx.Commit();
        return count;
    }

    public int Decide(IEnumerable<long> proposalIds, string status)
    {
        if (status is not ("Onaylandı" or "Reddedildi"))
            throw new ArgumentException("Geçersiz karar.");
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        var count = DecideCore(conn, tx, proposalIds, status);
        tx.Commit();
        return count;
    }

    private int DecideCore(SqliteConnection conn, SqliteTransaction tx, IEnumerable<long> proposalIds, string status)
    {
        var changes = new List<object[]>();
        foreach (var id in proposalIds.Distinct())
        {
            using var check = conn.CreateCommand();
            check.Transaction = tx;
            check.CommandText = "SELECT status FROM proposal WHERE id=$id;";
            check.Parameters.AddWithValue("$id", id);
            var current = check.ExecuteScalar() as string;
            if (current is not null && current != status)
            {
                changes.Add([id, current, status]);
                using var upd = conn.CreateCommand();
                upd.Transaction = tx;
                upd.CommandText = "UPDATE proposal SET status=$s WHERE id=$id;";
                upd.Parameters.AddWithValue("$s", status);
                upd.Parameters.AddWithValue("$id", id);
                upd.ExecuteNonQuery();
            }
        }
        if (changes.Count > 0)
            Log(conn, tx, "Toplu karar", changes);
        return changes.Count;
    }

    public int UndoLastDecision()
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        using var find = conn.CreateCommand();
        find.Transaction = tx;
        find.CommandText = "SELECT id, details FROM audit WHERE action='Toplu karar' AND undone=0 ORDER BY id DESC LIMIT 1;";
        using var reader = find.ExecuteReader();
        if (!reader.Read())
            return 0;

        var auditId = reader.GetInt64(0);
        var detailsJson = reader.GetString(1);
        reader.Close();

        var changes = JsonSerializer.Deserialize<List<JsonElement[]>>(detailsJson) ?? [];
        foreach (var item in changes)
        {
            var id = item[0].GetInt64();
            var before = item[1].GetString() ?? "Bekliyor";
            var after = item[2].GetString() ?? "";
            using var upd = conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE proposal SET status=$b WHERE id=$id AND status=$a;";
            upd.Parameters.AddWithValue("$b", before);
            upd.Parameters.AddWithValue("$id", id);
            upd.Parameters.AddWithValue("$a", after);
            if (upd.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("Karar değiştiği için geri alma durduruldu.");
        }

        using var mark = conn.CreateCommand();
        mark.Transaction = tx;
        mark.CommandText = "UPDATE audit SET undone=1 WHERE id=$id;";
        mark.Parameters.AddWithValue("$id", auditId);
        mark.ExecuteNonQuery();

        Log(conn, tx, "Geri alma", new { işlem = auditId, adet = changes.Count });
        tx.Commit();
        return changes.Count;
    }

    public int MarkApplied(IEnumerable<long> proposalIds, bool applied)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        var flag = applied ? 1 : 0;
        var ids = proposalIds.Distinct().ToList();
        var changed = 0;
        foreach (var id in ids)
        {
            using var upd = conn.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = "UPDATE proposal SET applied=$f WHERE id=$id AND status='Onaylandı' AND applied!=$f;";
            upd.Parameters.AddWithValue("$f", flag);
            upd.Parameters.AddWithValue("$id", id);
            changed += upd.ExecuteNonQuery();
        }
        if (changed > 0)
            Log(conn, tx, "FM26 uygulama durumu", new { uygulandı = applied, adet = changed, ids });
        tx.Commit();
        return changed;
    }

    public List<ReviewItem> GetReviews(string statusFilter = "Bekliyor")
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        if (statusFilter == "Tümü")
        {
            cmd.CommandText = "SELECT id, status, applied, uid, kind, country, url, note, name, birth, nations, team, caps FROM review ORDER BY id DESC LIMIT 1000;";
        }
        else
        {
            cmd.CommandText = "SELECT id, status, applied, uid, kind, country, url, note, name, birth, nations, team, caps FROM review WHERE status=$s ORDER BY id DESC LIMIT 1000;";
            cmd.Parameters.AddWithValue("$s", statusFilter);
        }

        var list = new List<ReviewItem>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var nations = JsonSerializer.Deserialize<List<string>>(reader.GetString(10)) ?? [];
            var caps = reader.IsDBNull(12) ? (int?)null : reader.GetInt32(12);
            list.Add(new ReviewItem(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetInt32(2) != 0,
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetString(9),
                nations,
                reader.GetString(11),
                caps));
        }
        return list;
    }

    public List<ApprovedAddition> GetApprovedAdditions(bool includeTeam = true)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = includeTeam
            ? "SELECT id, uid, name, birth, kind, country, nations, applied FROM review WHERE kind IN ('Vatandaşlık','Millî takım','Millî takım dönüşü') AND status='Onaylandı' ORDER BY name COLLATE NOCASE, uid, id;"
            : "SELECT id, uid, name, birth, kind, country, nations, applied FROM review WHERE kind='Vatandaşlık' AND status='Onaylandı' ORDER BY name COLLATE NOCASE, uid, id;";

        var seen = new HashSet<(string Uid, string Kind, string Key)>();
        var list = new List<ApprovedAddition>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var pid = reader.GetInt64(0);
            var uid = reader.GetString(1);
            var name = reader.GetString(2);
            var birth = reader.GetString(3);
            var kind = reader.GetString(4);
            var rawCountry = reader.GetString(5);
            var nations = JsonSerializer.Deserialize<List<string>>(reader.GetString(6)) ?? [];
            var applied = reader.GetInt32(7) != 0;

            var key = Countries.CountryKey(rawCountry);
            if (string.IsNullOrEmpty(key) || !seen.Add((uid, kind, key)))
                continue;
            if (kind == "Vatandaşlık" && nations.Any(n => Countries.CountryKey(n) == key))
                continue;

            list.Add(new ApprovedAddition(pid, uid, name, birth, kind, Countries.CanonicalCountry(rawCountry), nations, applied));
        }
        return list;
    }

    public List<AuditEntry> GetAuditLog()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, at, action, details FROM audit ORDER BY id DESC LIMIT 500;";
        var list = new List<AuditEntry>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new AuditEntry(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }
        return list;
    }

    public string? GetCache(string key, double maxAgeSeconds = 7 * 86400)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT fetched, body FROM cache WHERE key=$k;";
        cmd.Parameters.AddWithValue("$k", key);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
            return null;
        var fetched = reader.GetDouble(0);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return now - fetched < maxAgeSeconds ? reader.GetString(1) : null;
    }

    public void SetCache(string key, string body)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT OR REPLACE INTO cache(key, fetched, body) VALUES ($k, $f, $b);";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$f", (double)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        cmd.Parameters.AddWithValue("$b", body);
        cmd.ExecuteNonQuery();
    }

    public string Backup()
    {
        var dir = Path.GetDirectoryName(DbPath) ?? ".";
        var stem = Path.GetFileNameWithoutExtension(DbPath);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-ffffff");
        var target = Path.Combine(dir, $"{stem}.yedek-{stamp}.sqlite3");
        var temp = target + ".tmp";

        using (var source = OpenConnection())
        using (var dest = new SqliteConnection($"Data Source={temp}"))
        {
            dest.Open();
            source.BackupDatabase(dest);
        }
        File.Move(temp, target, overwrite: true);
        return target;
    }

    public int ExportPlanJson(string outputPath)
    {
        if (!outputPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Plan için .json uzantısı gerekli.");

        var approved = GetReviews("Onaylandı");
        var grouped = new Dictionary<string, Dictionary<string, object?>>(StringComparer.Ordinal);

        foreach (var row in approved.OrderBy(r => r.Uid).ThenBy(r => r.Kind).ThenBy(r => r.Country).ThenBy(r => r.Id))
        {
            if (!grouped.TryGetValue(row.Uid, out var playerObj))
            {
                playerObj = new Dictionary<string, object?>
                {
                    ["fm_uid"] = row.Uid,
                    ["oyuncu"] = row.PlayerName,
                    ["mevcut_vatandaşlıklar"] = row.Nations.ToList(),
                    ["bildirilen_takım"] = string.IsNullOrWhiteSpace(row.Team) ? null : row.Team,
                    ["a_milli_maç"] = row.Caps,
                    ["vatandaşlık_eklemeleri"] = new List<Dictionary<string, object?>>(),
                    ["öneriler"] = new List<Dictionary<string, object?>>()
                };
                grouped[row.Uid] = playerObj;
            }

            var countryName = string.IsNullOrWhiteSpace(row.Country) ? "" : Countries.CanonicalCountry(row.Country);
            var item = new Dictionary<string, object?>
            {
                ["tür"] = row.Kind,
                ["ülke_veya_federasyon"] = countryName,
                ["kaynak"] = row.Url,
                ["açıklama"] = row.Note
            };

            if (row.Kind == "Vatandaşlık")
            {
                var additions = (List<Dictionary<string, object?>>)playerObj["vatandaşlık_eklemeleri"]!;
                var existingNations = (List<string>)playerObj["mevcut_vatandaşlıklar"]!;
                var allNations = existingNations.Concat(additions.Select(a => (string)a["ülke"]!)).ToList();
                var existingKeys = new HashSet<string>(allNations.Select(Countries.CountryKey), StringComparer.Ordinal);
                if (!existingKeys.Contains(Countries.CountryKey(countryName)))
                {
                    additions.Add(new Dictionary<string, object?>
                    {
                        ["ülke"] = countryName,
                        ["önerilen_sıra"] = allNations.Count > 0 ? allNations.Count + 1 : null
                    });
                }
            }
            if (row.Kind == "Millî takım")
            {
                item["durum"] = "Temsil geçmişi ve FIFA kararı/kuralları ayrıca incelenecek";
            }

            ((List<Dictionary<string, object?>>)playerObj["öneriler"]!).Add(item);
        }

        var payload = new Dictionary<string, object?>
        {
            ["oyun"] = "FM26",
            ["biçim"] = 1,
            ["kullanım"] = "Editörde inceleme ve uygulama",
            ["oyuncular"] = grouped.Values.ToList()
        };

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var temp = outputPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(payload, JsonOpts));
        File.Move(temp, outputPath, overwrite: true);

        using var conn = OpenConnection();
        Log(conn, null, "Plan dışa aktarma", new { dosya = Path.GetFileName(outputPath), oyuncu = grouped.Count });
        return grouped.Count;
    }

    public int ClearPlayers()
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();
        int removed;
        using (var c = conn.CreateCommand())
        {
            c.Transaction = tx;
            c.CommandText = "SELECT count(*) FROM player;";
            removed = Convert.ToInt32(c.ExecuteScalar());
        }
        using (var del = conn.CreateCommand())
        {
            del.Transaction = tx;
            del.CommandText = "DELETE FROM proposal; DELETE FROM evidence; DELETE FROM player;";
            del.ExecuteNonQuery();
        }
        Log(conn, tx, "Oyuncu listesi temizlendi", new { silinen = removed });
        tx.Commit();
        return removed;
    }
}
