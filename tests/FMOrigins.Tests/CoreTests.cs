using System.Text.Json;
using System.Xml.Linq;
using FMOrigins.Services;
using Xunit;

namespace FMOrigins.Tests;

public sealed class CoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public CoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "fm_koken_cs_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test.sqlite3");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void HeritageDetector_CatchesAhmetAslanInAustria()
    {
        var hints = HeritageDetector.Detect("Ahmet Aslan", ["Avusturya"]);
        Assert.NotEmpty(hints);
        Assert.Equal("Türkiye", hints[0].Country);
        Assert.Equal("Yüksek", hints[0].Confidence);

        Assert.Empty(HeritageDetector.Detect("Ahmet Aslan", ["Avusturya", "Türkiye"]));
        Assert.Empty(HeritageDetector.Detect("Ahmet Aslan", ["AUT", "TUR"]));
    }

    [Fact]
    public void Countries_NormalizesAliasesAndExtractsFromEnTrText()
    {
        Assert.Equal(Countries.CountryKey("Turkey"), Countries.CountryKey("Türkiye"));
        Assert.Equal(Countries.CountryKey("TUR"), Countries.CountryKey("Türkiye"));
        Assert.Equal("Almanya", Countries.CanonicalCountry("Germany"));

        var en = Countries.ExtractCountriesFromText("Born in Vienna to Turkish parents.", ["Austria"]);
        Assert.Equal("Türkiye", en[0]);
        Assert.Equal("TUR", Countries.IsoCode("Türkiye"));
        Assert.Equal("TUR", Countries.IsoCode("Turkey"));
        Assert.Equal("AUT", Countries.IsoCode("Avusturya"));
        Assert.Equal("GER", Countries.IsoCode("Almanya"));
        Assert.Equal("tr", Countries.Iso2Code("Türkiye"));
        Assert.Equal("de", Countries.Iso2Code("Almanya"));
        Assert.Equal("ba", Countries.Iso2Code("Bosna Hersek"));
        Assert.Equal("gb-eng", Countries.Iso2Code("İngiltere"));

        var tr = Countries.ExtractCountriesFromText("Türk asıllı Avusturyalı futbolcu.", ["Avusturya"]);
        Assert.Equal(["Türkiye"], tr);
    }

    [Fact]
    public void Storage_ImportSearchQuickApproveUndoAndExports()
    {
        var csv = Path.Combine(_tempDir, "players.csv");
        File.WriteAllText(csv,
            "uid;name;birth;citizenships;senior_team;senior_caps;qid\n" +
            "1001;Ahmet Aslan;10.05.2003;Avusturya;;0;\n" +
            "1002;Şahin Yıldız;15.01.2002;Almanya;Almanya;2;\n");

        var storage = new StorageService(_dbPath);
        Assert.Equal(2, storage.ImportPlayers(csv, "Steam"));
        Assert.Equal(0, storage.ImportPlayers(csv, "Epic Games"));

        // Turkish-safe search
        var found = storage.GetPlayers("sahin");
        Assert.Single(found);
        Assert.Equal("1002", found[0].Uid);

        // Candidate filter & side-panel badge metadata
        var candidates = storage.GetPlayers(mode: "Olası köken adayı");
        Assert.Equal(2, candidates.Count);
        var ahmet = candidates.First(p => p.Uid == "1001");
        Assert.Equal("AA", ahmet.Initials);
        Assert.Equal("Türkiye", ahmet.PrimaryHintCountry);
        Assert.Equal("AUT", ahmet.NationBadges[0].Code);

        // Quick approve + deduplication across aliases
        var pid = storage.QuickApprove("1001", "Vatandaşlık", "Türkiye", "https://example.org/tr", "Doğrulandı");
        Assert.NotNull(pid);
        storage.AddEvidence("1001", "Vatandaşlık", "Turkey", "https://example.org/tr2", "Alias");
        storage.Decide([2], "Onaylandı");

        var queue = storage.GetApprovedAdditions();
        Assert.Single(queue);
        Assert.Equal("Türkiye", queue[0].Country);

        // Overwrite JSON twice safely
        var jsonPath = Path.Combine(_tempDir, "plan.json");
        Assert.Equal(1, storage.ExportPlanJson(jsonPath));
        Assert.Equal(1, storage.ExportPlanJson(jsonPath));
        using var jdoc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        Assert.Single(jdoc.RootElement.GetProperty("oyuncular")[0].GetProperty("vatandaşlık_eklemeleri").EnumerateArray());

        // Export FM26 XML & CSV
        var xmlPath = Path.Combine(_tempDir, "fm26.xml");
        Assert.Equal(1, Fm26BridgeService.ExportFm26Xml(storage, xmlPath));
        var xdoc = XDocument.Load(xmlPath);
        Assert.Contains(xdoc.Descendants("large"), e => e.Attribute("id")?.Value == "db_unique_id" && e.Attribute("value")?.Value == "1001");

        var csvOut = Path.Combine(_tempDir, "queue.csv");
        Assert.Equal(1, Fm26BridgeService.ExportApplyCsv(storage, csvOut));
        Assert.Contains("Ahmet Aslan", File.ReadAllText(csvOut));

        // Mark applied
        Assert.Equal(1, storage.MarkApplied([pid!.Value], true));
        Assert.True(storage.GetApprovedAdditions()[0].Applied);

        // Undo last decision
        Assert.Equal(1, storage.UndoLastDecision());
    }

    [Fact]
    public void Transfermarkt_ParsesSearchProfileAndDetectsBotBlock()
    {
        const string searchHtml = """
            <a title="Ahmet Aslan" href="/ahmet-aslan/profil/spieler/555111">Ahmet Aslan</a>
            """;
        const string profileHtml = """
            <span>Doğum tarihi:</span><span>10.05.2003 (23)</span>
            <span>Uyruk:</span><span>
              <img title="Avusturya" class="flaggenrahmen" />
              <img title="Türkiye" class="flaggenrahmen" />
            </span><span>Mevki:</span>
            """;

        var urls = TransfermarktService.ParseSearchResults(searchHtml, "Ahmet Aslan");
        Assert.Single(urls);
        Assert.EndsWith("/ahmet-aslan/profil/spieler/555111", urls[0]);

        var (birth, nations) = TransfermarktService.ParseProfile(profileHtml);
        Assert.Equal("2003-05-10", birth);
        Assert.Equal(["Avusturya", "Türkiye"], nations);

        Assert.True(TransfermarktService.IsBotBlockedHtml("<html>cf-turnstile challenge</html>"));
        Assert.False(TransfermarktService.IsBotBlockedHtml(profileHtml));
    }

    [Fact]
    public void Storage_SampleDataAndCountryFilterMatchNationsAndHints()
    {
        var storage = new StorageService(_dbPath);
        Assert.Equal(9, storage.ImportSamplePlayers());
        Assert.Equal(0, storage.ImportSamplePlayers());

        var turkeyMatches = storage.GetPlayers(countryFilter: "Türkiye");
        Assert.Contains(turkeyMatches, p => p.Name == "Ahmet Aslan"); // heritage candidate
        Assert.Contains(turkeyMatches, p => p.Name == "Deniz Örnek"); // existing citizenship
        Assert.DoesNotContain(turkeyMatches, p => p.Name == "Alexis Exemple");

        var albaniaMatches = storage.GetPlayers(countryFilter: "Arnavutluk");
        Assert.Single(albaniaMatches);
        Assert.Equal("Adem Berisha", albaniaMatches[0].Name);
    }

    [Fact]
    public void LiveBridge_DetectsPlatformsAndBlocksUnverifiedDirectWrite()
    {
        Assert.Equal("Steam", Fm26ProcessService.InferPlatformFromPath(@"C:\Program Files (x86)\Steam\steamapps\common\Football Manager 26\fm.exe"));
        Assert.Equal("Epic Games", Fm26ProcessService.InferPlatformFromPath(@"C:\Program Files\Epic Games\FootballManager26\fm.exe"));
        Assert.Equal("Game Pass", Fm26ProcessService.InferPlatformFromPath(@"C:\XboxGames\Football Manager 26\Content\fm.exe"));

        var gpInfo = Fm26BridgeService.DetectPlatformPaths("Game Pass");
        Assert.Equal("Game Pass", gpInfo.Platform);

        var profilesDir = Path.Combine(_tempDir, "profiles");
        var bridge = new LiveApplyService(profilesDir);
        var templatePath = bridge.WriteTemplateProfile("26.1.0", "Steam");
        Assert.True(File.Exists(templatePath));

        var runningProc = new Fm26ProcessInfo(
            true, 4242, "fm", @"C:\Steam\steamapps\common\Football Manager 26\fm.exe", "26.1.0", "Steam", "FM26 açık");
        var report = bridge.CheckReadiness(runningProc);
        Assert.True(report.IsProcessRunning);
        Assert.True(report.HasProfile);
        Assert.False(report.IsProfileVerified);
        Assert.False(report.CanDirectWrite);

        var sampleItem = new FMOrigins.Models.ApprovedAddition(1, "1001", "Ahmet Aslan", "2003-05-10", "Vatandaşlık", "Türkiye", ["Avusturya"], false);
        var blocked = bridge.Apply(sampleItem, runningProc, dryRun: true);
        Assert.False(blocked.Success);
    }

    [Fact]
    public void Fm26Xml_RoundTripExportAndImportPreservesPlayers()
    {
        var storage1 = new StorageService(_dbPath);
        Assert.Equal(9, storage1.ImportSamplePlayers());
        storage1.QuickApprove("900000001", "Vatandaşlık", "Türkiye", "https://example.org/tr", "Test");

        var xmlPath = Path.Combine(_tempDir, "roundtrip.xml");
        Assert.Equal(1, Fm26BridgeService.ExportFm26Xml(storage1, xmlPath));

        var xdoc = XDocument.Load(xmlPath);
        Assert.Contains(xdoc.Descendants("integer"), e => e.Attribute("id")?.Value == "new_value" && e.Attribute("value")?.Value == "799");

        var db2Path = Path.Combine(_tempDir, "imported.sqlite3");
        var storage2 = new StorageService(db2Path);
        Assert.Equal(1, Fm26BridgeService.ImportEditorXml(storage2, xmlPath, "Epic Games"));
        var imported = storage2.GetPlayerByUid("900000001");
        Assert.NotNull(imported);
        Assert.Equal("Ahmet Aslan", imported!.Name);
        Assert.Contains("Avusturya", imported.Nations);
    }

    [Fact]
    public void FacepackService_FindsFaceByUidAndIgnoresMissing()
    {
        var gfxDir = Path.Combine(_tempDir, "graphics", "sortitoutsi", "faces");
        Directory.CreateDirectory(gfxDir);
        var fakeFace = Path.Combine(gfxDir, "face_2000330855.png");
        File.WriteAllBytes(fakeFace, [137, 80, 78, 71]);

        var service = new FacepackService(Path.Combine(_tempDir, "graphics"));
        Assert.Equal(fakeFace, service.FindFacePath("2000330855"));
        Assert.Null(service.FindFacePath("999999999"));
        Assert.Null(service.FindFacePath("../escape"));
    }

    [Fact]
    public void CsvReader_SupportsNoUidSlashNationsAndCommaNames()
    {
        var csv = Path.Combine(_tempDir, "genie.csv");
        File.WriteAllText(csv,
            "\"Gen\";\"Name\";\"Nation\";\"Club\";\"Age\";\"Int Caps\"\r\n" +
            "\"M\";\"Saka, Bukayo\";\"Nijerya / İngiltere\";\"PSG\";\"27\";\"57\"\r\n" +
            "\"M\";\"Lamine Yamal\";\"İspanya / Fas / Ekvator Ginesi\";\"Barcelona\";\"22\";\"65\"\r\n");

        var rows = FmCsvReader.ReadFm26(csv);
        Assert.Equal(2, rows.Count);
        Assert.Equal("Bukayo Saka", rows[0].Name);
        Assert.Equal(["Nijerya", "İngiltere"], rows[0].Nations);
        Assert.Equal(57, rows[0].Caps);
        Assert.StartsWith("9", rows[0].Uid);
        Assert.Equal(["İspanya", "Fas", "Ekvator Ginesi"], rows[1].Nations);
    }

    [Fact]
    public void CsvReader_DuplicateSyntheticRowsNeverHangAndSupportsTxtHtmlAndUtf16()
    {
        // Duplicate rows without UID must produce distinct synthetic IDs without looping
        var dupCsv = Path.Combine(_tempDir, "dups.csv");
        var utf16Content =
            "\"Gen\";\"Name\";\"Nation\";\"Club\";\"Age\";\"Regen\"\r\n" +
            "\"M\";\"Ștefan Bucșa\";\"Romanya\";\"Steaua\";\"18\";\"0\"\r\n" +
            "\"M\";\"Ștefan Bucșa\";\"Romanya\";\"Steaua\";\"18\";\"1\"\r\n" +
            "\"M\";\"Ștefan Bucșa\";\"Romanya\";\"Steaua\";\"18\";\"1\"\r\n";
        File.WriteAllText(dupCsv, utf16Content, System.Text.Encoding.Unicode);

        var dupRows = FmCsvReader.ReadFm26(dupCsv);
        Assert.Equal(3, dupRows.Count);
        Assert.Equal(3, dupRows.Select(r => r.Uid).Distinct().Count());
        Assert.Equal("Ștefan Bucșa", dupRows[0].Name);
        Assert.Equal(0, dupRows[0].IsRegen);
        Assert.Equal(1, dupRows[1].IsRegen);

        // FM Genie Scout TXT export
        var txtPath = Path.Combine(_tempDir, "players.txt");
        File.WriteAllText(txtPath,
            "Gen | Name | Nation | Unique ID | Int Caps\r\n" +
            "------------------------------------------\r\n" +
            "M | Helgason, Þórir Jóhann | İzlanda | 39053303 | 12\r\n");
        var txtRows = FmCsvReader.ReadFm26(txtPath);
        Assert.Single(txtRows);
        Assert.Equal("39053303", txtRows[0].Uid);
        Assert.Equal("Þórir Jóhann Helgason", txtRows[0].Name);
        Assert.Equal(12, txtRows[0].Caps);

        // FM Genie Scout HTML export
        var htmlPath = Path.Combine(_tempDir, "players.html");
        File.WriteAllText(htmlPath,
            "<html><body><table><tr><th>Gen</th><th>Name</th><th>Nation</th><th>Date Of Birth</th><th>Unique ID</th></tr>" +
            "<tr><td>M</td><td>Nuriyev, Əziz</td><td>Rusya / Azerbaycan</td><td>04.11.2011</td><td>2002199918</td></tr>" +
            "</table></body></html>");
        var htmlRows = FmCsvReader.ReadFm26(htmlPath);
        Assert.Single(htmlRows);
        Assert.Equal("2002199918", htmlRows[0].Uid);
        Assert.Equal("Əziz Nuriyev", htmlRows[0].Name);
        Assert.Equal("2011-11-04", htmlRows[0].Birth);
        Assert.Equal(["Rusya", "Azerbaycan"], htmlRows[0].Nations);
    }

    [Fact]
    public void Storage_SupportsFiltersPaginationBatchApproveClearAndRetiredReturnXml()
    {
        var storage = new StorageService(_dbPath);
        Assert.Equal(9, storage.ImportSamplePlayers());

        // Expanded flag coverage
        Assert.Equal("km", Countries.Iso2Code("Komorlar"));
        Assert.Equal("fj", Countries.Iso2Code("Fiji"));
        Assert.Equal("tg", Countries.Iso2Code("Togo"));
        Assert.Equal("gq", Countries.Iso2Code("Ekvator Ginesi"));

        // Full distinct country list
        var allCountries = storage.GetAllCountries();
        Assert.Contains("Türkiye", allCountries);
        Assert.Contains("Avusturya", allCountries);
        Assert.Contains("Brezilya", allCountries);

        // "Millî takım seçebilir": dual/multi-nation & 0/null caps
        var eligible = storage.GetPlayers(mode: "Millî takım seçebilir");
        Assert.Contains(eligible, p => p.Name == "Samira Exemplo");
        Assert.DoesNotContain(eligible, p => p.Name == "Deniz Örnek"); // 2 caps

        // Pagination
        var page1 = storage.GetPlayers(limit: 4, offset: 0);
        var page2 = storage.GetPlayers(limit: 4, offset: 4);
        Assert.Equal(4, page1.Count);
        Assert.Equal(4, page2.Count);
        Assert.Empty(page1.Select(p => p.Uid).Intersect(page2.Select(p => p.Uid)));

        // Origin filter (sample data defaults to real = 0)
        Assert.Equal(9, storage.GetPlayers(originFilter: "Gerçek oyuncular").Count);
        Assert.Empty(storage.GetPlayers(originFilter: "Yapay (Newgen)"));

        // Batch approve + retired national team return XML export
        var batchCount = storage.QuickApproveBatch([
            ("900000001", "Vatandaşlık", "Türkiye", "https://example.org/tr", "Toplu"),
            ("900000002", "Millî takım dönüşü", "Türkiye", "https://www.fifa.com", "Emeklilikten dönüş")
        ]);
        Assert.Equal(2, batchCount);

        var xmlPath = Path.Combine(_tempDir, "retired_return.xml");
        Assert.Equal(2, Fm26BridgeService.ExportFm26Xml(storage, xmlPath));
        var xdoc = XDocument.Load(xmlPath);
        Assert.Contains(xdoc.Descendants("string"), e => e.Attribute("id")?.Value == "property" && e.Attribute("value")?.Value == "retired_from_international");
        Assert.Contains(xdoc.Descendants("boolean"), e => e.Attribute("id")?.Value == "clear_international_caps_lock" && e.Attribute("value")?.Value == "true");
        Assert.Contains(xdoc.Descendants("integer"), e => e.Attribute("id")?.Value == "declared_for_nation_id" && e.Attribute("value")?.Value == "799");

        // ClearPlayers wipes all loaded players cleanly
        Assert.Equal(9, storage.ClearPlayers());
        Assert.Equal(0, storage.GetTotalPlayerCount());
    }

    [Fact]
    public void GameVersion_SupportsFm26AndFm27PathsAndXml()
    {
        Assert.Contains("Football Manager 26", Fm26BridgeService.DefaultEditorDataDir("FM26"));
        Assert.Contains("Football Manager 27", Fm26BridgeService.DefaultEditorDataDir("FM27"));

        var storage = new StorageService(_dbPath);
        Assert.Equal(9, storage.ImportSamplePlayers());
        storage.QuickApprove("900000001", "Vatandaşlık", "Türkiye", "https://example.org/tr", "FM27 Test");

        var xml27 = Path.Combine(_tempDir, "fm27.xml");
        Assert.Equal(1, Fm26BridgeService.ExportFm26Xml(storage, xml27, gameVersion: "FM27"));
        var xdoc = XDocument.Load(xml27);
        Assert.Contains(xdoc.Descendants("string"), e => e.Attribute("id")?.Value == "game_version" && e.Attribute("value")?.Value == "FM27");
    }
}
