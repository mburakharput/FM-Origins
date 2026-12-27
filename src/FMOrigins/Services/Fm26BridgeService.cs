using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using FMOrigins.Models;

namespace FMOrigins.Services;

public static class Fm26BridgeService
{
    private static readonly Dictionary<string, int> FmNationIds = new(StringComparer.Ordinal)
    {
        ["turkiye"] = 799,
        ["almanya"] = 771,
        ["avusturya"] = 755,
        ["isvicre"] = 797,
        ["hollanda"] = 784,
        ["belcika"] = 757,
        ["fransa"] = 769,
        ["ingiltere"] = 765,
        ["iskocya"] = 790,
        ["galler"] = 801,
        ["kuzeyirlanda"] = 785,
        ["irlanda"] = 775,
        ["ispanya"] = 796,
        ["portekiz"] = 788,
        ["italya"] = 776,
        ["bosnahersek"] = 758,
        ["hirvatistan"] = 761,
        ["sirbistan"] = 802,
        ["arnavutluk"] = 752,
        ["kosova"] = 216629,
        ["fas"] = 33,
        ["cezayir"] = 2,
        ["tunus"] = 49,
        ["nijerya"] = 36,
        ["gana"] = 21,
        ["senegal"] = 41,
        ["fildisisahili"] = 14,
        ["kamerun"] = 9,
        ["brezilya"] = 1651,
        ["arjantin"] = 1649
    };

    public static string[] SupportedGameVersions { get; } = ["FM26", "FM27"];

    public static string GameFolderName(string gameVersion) =>
        string.Equals(gameVersion, "FM27", StringComparison.OrdinalIgnoreCase)
            ? "Football Manager 27"
            : "Football Manager 26";

    public static string DefaultEditorDataDir(string gameVersion = "FM26")
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(docs, "Sports Interactive", GameFolderName(gameVersion), "editor data");
    }

    public static PlatformPathInfo DetectPlatformPaths(string platform = "Epic Games", string gameVersion = "FM26")
    {
        var folder = GameFolderName(gameVersion);
        var compact = folder.Replace(" ", "");
        var editorDir = DefaultEditorDataDir(gameVersion);
        var candidates = platform switch
        {
            "Steam" => new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", folder),
                $@"D:\SteamLibrary\steamapps\common\{folder}",
                $@"E:\SteamLibrary\steamapps\common\{folder}"
            },
            "Game Pass" => new[]
            {
                $@"C:\XboxGames\{folder}\Content",
                $@"D:\XboxGames\{folder}\Content",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WindowsApps", $"SportsInteractive.{compact}")
            },
            _ => new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games", compact),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games", folder),
                $@"D:\Epic Games\{compact}"
            }
        };

        var gameDir = candidates.FirstOrDefault(Directory.Exists);
        return new PlatformPathInfo(platform, editorDir, Directory.Exists(editorDir), gameDir, gameDir is not null);
    }

    public static string? FindPreGameEditorExe(string platform = "Epic Games", string gameVersion = "FM26")
    {
        var folder = GameFolderName(gameVersion);
        var tag = string.Equals(gameVersion, "FM27", StringComparison.OrdinalIgnoreCase) ? "FM27" : "FM26";
        var candidates = platform switch
        {
            "Epic Games" => new[]
            {
                $@"D:\Epic Games\{tag}PreGameEditor\editor.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games", $"{tag}PreGameEditor", "editor.exe"),
                $@"D:\Epic Games\{folder} Editor\editor.exe"
            },
            "Steam" => new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", $"{folder} Editor", "editor.exe"),
                $@"D:\SteamLibrary\steamapps\common\{folder} Editor\editor.exe"
            },
            _ => new[]
            {
                $@"D:\Epic Games\{tag}PreGameEditor\editor.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", $"{folder} Editor", "editor.exe")
            }
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    public static (string Path, int Count) ExportToEditorDataFolder(
        StorageService storage,
        string? fileName = null,
        bool includeTeam = true,
        string gameVersion = "FM26")
    {
        var tag = string.Equals(gameVersion, "FM27", StringComparison.OrdinalIgnoreCase) ? "fm27" : "fm26";
        var dir = DefaultEditorDataDir(gameVersion);
        Directory.CreateDirectory(dir);
        var fullPath = Path.Combine(dir, fileName ?? $"{tag}_origins_ek_uyruklar.xml");
        var count = ExportFm26Xml(storage, fullPath, includeTeam, gameVersion);
        return (fullPath, count);
    }

    public static int ImportEditorXml(StorageService storage, string xmlPath, string platform = "Epic Games")
    {
        var doc = XDocument.Load(xmlPath);
        var records = doc.Descendants("record")
            .Where(r => r.Elements().Any(e =>
                (e.Attribute("id")?.Value is "db_unique_id" or "uid" or "unique_id") &&
                !string.IsNullOrWhiteSpace(e.Attribute("value")?.Value)))
            .ToList();

        static string GetVal(XElement rec, params string[] ids)
        {
            foreach (var id in ids)
            {
                var el = rec.Elements().FirstOrDefault(e => e.Attribute("id")?.Value == id);
                var val = el?.Attribute("value")?.Value?.Trim();
                if (!string.IsNullOrEmpty(val))
                    return val;
            }
            return "";
        }

        using var conn = storage.OpenConnection();
        using var tx = conn.BeginTransaction();
        var inserted = 0;

        foreach (var rec in records)
        {
            var uid = GetVal(rec, "db_unique_id", "uid", "unique_id");
            if (!long.TryParse(uid, out var uidNum) || uidNum <= 0)
                continue;
            var name = GetVal(rec, "player_name", "name", "full_name");
            if (string.IsNullOrWhiteSpace(name))
                continue;

            var birth = GetVal(rec, "birth", "date_of_birth");
            var nationsRaw = GetVal(rec, "current_nations", "nationalities", "nationality");
            var nations = nationsRaw
                .Split([',', '|', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var team = GetVal(rec, "senior_team", "declared_for_nation");
            var capsRaw = GetVal(rec, "senior_caps");
            int? caps = int.TryParse(capsRaw, out var cVal) && cVal >= 0 ? cVal : null;

            var nationsJson = JsonSerializer.Serialize(nations);
            using var ins = conn.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = "INSERT OR IGNORE INTO player(uid, name, birth, nations, team, caps, qid, is_regen, name_norm, nations_norm) VALUES ($u,$n,$b,$nat,$t,$c,$q,NULL,$nn,$natn);";
            ins.Parameters.AddWithValue("$u", uidNum.ToString());
            ins.Parameters.AddWithValue("$n", name);
            ins.Parameters.AddWithValue("$b", birth);
            ins.Parameters.AddWithValue("$nat", nationsJson);
            ins.Parameters.AddWithValue("$t", team);
            ins.Parameters.AddWithValue("$c", caps.HasValue ? caps.Value : DBNull.Value);
            ins.Parameters.AddWithValue("$q", "");
            ins.Parameters.AddWithValue("$nn", Countries.Normalize(name));
            ins.Parameters.AddWithValue("$natn", Countries.Normalize(nationsJson));
            inserted += ins.ExecuteNonQuery();
        }

        storage.Log(conn, tx, "FM26 XML içe aktarma", new { platform, dosya = Path.GetFileName(xmlPath), eklenen = inserted });
        tx.Commit();
        return inserted;
    }

    public static int ExportFm26Xml(StorageService storage, string outputPath, bool includeTeam = true, string gameVersion = "FM26")
    {
        if (!outputPath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("FM Editor dışa aktarımı için .xml uzantısı gerekli.");
        var normalizedVersion = string.Equals(gameVersion, "FM27", StringComparison.OrdinalIgnoreCase) ? "FM27" : "FM26";

        var additions = storage.GetApprovedAdditions(includeTeam);
        var dbChanges = new XElement("list", new XAttribute("id", "db_changes"));

        foreach (var item in additions)
        {
            var propName = item.Kind switch
            {
                "Vatandaşlık" => "second_nation",
                "Millî takım dönüşü" => "retired_from_international",
                _ => "declared_for_nation"
            };
            var rec = new XElement("record",
                new XElement("integer", new XAttribute("id", "database_table_type"), new XAttribute("value", "1")),
                new XElement("large", new XAttribute("id", "db_unique_id"), new XAttribute("value", item.Uid)),
                new XElement("integer", new XAttribute("id", "version"), new XAttribute("value", "3130")),
                new XElement("string", new XAttribute("id", "player_name"), new XAttribute("value", item.Name)),
                new XElement("string", new XAttribute("id", "change_kind"), new XAttribute("value", item.Kind)),
                new XElement("string", new XAttribute("id", "property"), new XAttribute("value", propName)),
                new XElement("string", new XAttribute("id", "new_value_name"), new XAttribute("value", item.Country)));

            if (item.Kind == "Millî takım dönüşü")
            {
                rec.Add(new XElement("boolean", new XAttribute("id", "new_value"), new XAttribute("value", "false")));
                rec.Add(new XElement("boolean", new XAttribute("id", "clear_international_caps_lock"), new XAttribute("value", "true")));
                if (FmNationIds.TryGetValue(Countries.CountryKey(item.Country), out var retNationId))
                    rec.Add(new XElement("integer", new XAttribute("id", "declared_for_nation_id"), new XAttribute("value", retNationId.ToString())));
            }
            else if (FmNationIds.TryGetValue(Countries.CountryKey(item.Country), out var nationId))
            {
                rec.Add(new XElement("integer", new XAttribute("id", "new_value_nation_id"), new XAttribute("value", nationId.ToString())));
                rec.Add(new XElement("integer", new XAttribute("id", "new_value"), new XAttribute("value", nationId.ToString())));
            }

            rec.Add(new XElement("string", new XAttribute("id", "current_nations"), new XAttribute("value", item.CurrentCountriesDisplay)));
            dbChanges.Add(rec);
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("record",
                new XElement("integer", new XAttribute("id", "version"), new XAttribute("value", "3130")),
                new XElement("string", new XAttribute("id", "game_version"), new XAttribute("value", normalizedVersion)),
                new XElement("string", new XAttribute("id", "generated_by"), new XAttribute("value", "FM Origins")),
                new XElement("string", new XAttribute("id", "generated_at"), new XAttribute("value", DateTime.UtcNow.ToString("O"))),
                dbChanges));

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var temp = outputPath + ".tmp";
        doc.Save(temp);
        File.Move(temp, outputPath, overwrite: true);

        using var conn = storage.OpenConnection();
        storage.Log(conn, null, "FM26 XML dışa aktarma", new { dosya = Path.GetFileName(outputPath), kayıt = additions.Count });
        return additions.Count;
    }

    public static int ExportApplyCsv(StorageService storage, string outputPath, bool includeTeam = true)
    {
        if (!outputPath.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("CSV çıktısı için .csv uzantısı gerekli.");

        var additions = storage.GetApprovedAdditions(includeTeam);
        var sb = new StringBuilder();
        sb.AppendLine("FM UID;Oyuncu;Doğum;İşlem Türü;Mevcut Uyruklar;Eklenecek Ülke;Uygulandı");
        foreach (var item in additions)
        {
            static string Esc(string v) => $"\"{v.Replace("\"", "\"\"")}\"";
            sb.AppendLine(string.Join(";",
                Esc(item.Uid), Esc(item.Name), Esc(item.Birth), Esc(item.Kind),
                Esc(item.CurrentCountriesDisplay), Esc(item.Country), Esc(item.Applied ? "Evet" : "Hayır")));
        }

        var dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var temp = outputPath + ".tmp";
        File.WriteAllText(temp, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        File.Move(temp, outputPath, overwrite: true);

        using var conn = storage.OpenConnection();
        storage.Log(conn, null, "Kuyruk CSV dışa aktarma", new { dosya = Path.GetFileName(outputPath), kayıt = additions.Count });
        return additions.Count;
    }
}
