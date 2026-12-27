using System.Text.Encodings.Web;
using System.Text.Json;
using FMKokenEditoru.Models;

namespace FMKokenEditoru.Services;

public enum LiveApplyMode
{
    CompanionClipboard,
    EditorXml,
    MemoryBridge
}

public sealed record MemoryProfile(
    string Game,
    string GameVersion,
    string Platform,
    string[] ProcessNames,
    string PlayerTableRva,
    string SecondNationOffset,
    string DeclaredNationOffset,
    bool Verified,
    string Notes);

public sealed record LiveReadinessReport(
    bool IsProcessRunning,
    bool HasProfile,
    bool IsProfileVerified,
    bool IsVersionMatch,
    bool CanDirectWrite,
    Fm26ProcessInfo ProcessInfo,
    MemoryProfile? LoadedProfile,
    string Summary);

public sealed record LiveApplyResult(bool Success, bool DryRun, string Message);

public interface ILiveApplyAdapter
{
    string Name { get; }
    LiveApplyMode Mode { get; }
    LiveReadinessReport CheckReadiness();
    LiveApplyResult Apply(ApprovedAddition item, bool dryRun = true);
}

/// <summary>
/// Version-safe live application bridge for FM26.
/// Direct RAM writes are strictly gated behind a verified, version-matched MemoryProfile.
/// When no verified offset profile is present, the app safely falls back to FMU Editör / IGE companion mode or XML.
/// </summary>
public sealed class LiveApplyService : ILiveApplyAdapter
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public string Name => "FM26 Canlı Köprü";
    public LiveApplyMode Mode => LiveApplyMode.MemoryBridge;
    public string ProfilesDir { get; }

    public LiveApplyService(string? profilesDir = null)
    {
        ProfilesDir = profilesDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FM Koken Editoru",
            "profiles");
    }

    public List<MemoryProfile> LoadProfiles()
    {
        var list = new List<MemoryProfile>();
        if (!Directory.Exists(ProfilesDir))
            return list;

        foreach (var file in Directory.GetFiles(ProfilesDir, "*.json"))
        {
            try
            {
                var profile = JsonSerializer.Deserialize<MemoryProfile>(File.ReadAllText(file), JsonOpts);
                if (profile is not null && !string.IsNullOrWhiteSpace(profile.GameVersion))
                    list.Add(profile);
            }
            catch
            {
                // Ignore malformed profile files safely.
            }
        }
        return list;
    }

    public string WriteTemplateProfile(string gameVersion = "26.0.0", string platform = "Steam")
    {
        Directory.CreateDirectory(ProfilesDir);
        var safeVer = new string(gameVersion.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_').ToArray());
        var path = Path.Combine(ProfilesDir, $"fm26-{safeVer}.template.json");
        var template = new MemoryProfile(
            Game: "FM26",
            GameVersion: gameVersion,
            Platform: platform,
            ProcessNames: Fm26ProcessService.KnownProcessNames,
            PlayerTableRva: "",
            SecondNationOffset: "",
            DeclaredNationOffset: "",
            Verified: false,
            Notes: "Şablon profil. Verified=true yapmadan ve gerçek FM26 sürüm adreslerini doğrulamadan doğrudan RAM yazma kilitlidir.");
        File.WriteAllText(path, JsonSerializer.Serialize(template, JsonOpts));
        return path;
    }

    public LiveReadinessReport CheckReadiness() =>
        CheckReadiness(Fm26ProcessService.DetectRunningProcess());

    public LiveReadinessReport CheckReadiness(Fm26ProcessInfo proc)
    {
        var profiles = LoadProfiles();
        MemoryProfile? matching = null;
        if (!string.IsNullOrWhiteSpace(proc.FileVersion))
        {
            matching = profiles.FirstOrDefault(p =>
                string.Equals(p.GameVersion.Trim(), proc.FileVersion.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        var hasProfile = matching is not null;
        var verified = matching?.Verified == true;
        var versionMatch = hasProfile;
        var hasOffsets = matching is not null &&
                         !string.IsNullOrWhiteSpace(matching.PlayerTableRva) &&
                         (!string.IsNullOrWhiteSpace(matching.SecondNationOffset) ||
                          !string.IsNullOrWhiteSpace(matching.DeclaredNationOffset));

        var canWrite = proc.IsRunning && hasProfile && verified && versionMatch && hasOffsets;

        string summary;
        if (!proc.IsRunning)
        {
            summary = "FM26 şu an kapalı. Canlı uygulama için oyunu açın veya FM26 XML çıktısını kullanın.";
        }
        else if (!hasProfile)
        {
            var verText = string.IsNullOrWhiteSpace(proc.FileVersion) ? "bilinmiyor" : proc.FileVersion;
            summary = $"FM26 açık (PID {proc.ProcessId}, sürüm: {verText}). Bu sürüme ait doğrulanmış bellek profili yok; " +
                      "kayıt güvenliği için doğrudan RAM yazma kilitli. FMU Editör / Resmi IGE Yardımcısı ile güvenle uygulayabilirsiniz.";
        }
        else if (!verified || !hasOffsets)
        {
            summary = $"Profil bulundu ({matching!.GameVersion}) ancak doğrulanmamış veya offset alanları boş. Doğrudan RAM yazma güvenlik nedeniyle kapalı.";
        }
        else
        {
            summary = $"Doğrulanmış profil eşleşti ({matching!.GameVersion}). Canlı köprü hazır.";
        }

        return new LiveReadinessReport(proc.IsRunning, hasProfile, verified, versionMatch, canWrite, proc, matching, summary);
    }

    public LiveApplyResult Apply(ApprovedAddition item, bool dryRun = true) =>
        Apply(item, Fm26ProcessService.DetectRunningProcess(), dryRun);

    public LiveApplyResult Apply(ApprovedAddition item, Fm26ProcessInfo proc, bool dryRun = true)
    {
        var report = CheckReadiness(proc);
        if (!report.CanDirectWrite)
            return new LiveApplyResult(false, dryRun, report.Summary);

        if (dryRun)
        {
            return new LiveApplyResult(
                true,
                true,
                $"[Dry-Run] {item.Name} ({item.Uid}) için {item.Kind} → {item.Country} doğrulandı ({report.LoadedProfile!.GameVersion}).");
        }

        return new LiveApplyResult(
            false,
            false,
            "Doğrudan RAM yazma sürücüsü henüz devreye alınmadı; güvenli uygulama için Canlı Uygulama Yardımcısını (FMU Editör / Resmi IGE) veya FM26 XML çıktısını kullanın.");
    }
}
