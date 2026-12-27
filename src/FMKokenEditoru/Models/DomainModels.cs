namespace FMKokenEditoru.Models;

public sealed record HeritageCandidate(string Country, string Confidence, int Score, string Reason);

public sealed record NationBadge(string Code, string Name)
{
    public Avalonia.Media.Imaging.Bitmap? Flag { get; init; }
    public bool HasFlag => Flag is not null;
}

public sealed record PlatformOption(string Name, string IconPathData, string AccentHex)
{
    public Avalonia.Media.Geometry IconGeometry => Avalonia.Media.Geometry.Parse(IconPathData);
    public bool IsSteam => Name == "Steam";
    public bool IsEpic => Name == "Epic Games";
    public bool IsXbox => Name == "Game Pass";
    public override string ToString() => Name;
}

public sealed record PlayerRecord(
    string Uid,
    string Name,
    string Birth,
    IReadOnlyList<string> Nations,
    string Team,
    int? Caps,
    string Qid,
    int? IsRegen = null)
{
    public string PlayerOriginDisplay => IsRegen switch
    {
        1 => "Yapay (Newgen)",
        0 => "Gerçek",
        _ => "Belirtilmemiş"
    };
    public string NationsDisplay => Nations.Count > 0 ? string.Join(", ", Nations) : "—";
    public string TeamDisplay => string.IsNullOrWhiteSpace(Team) ? "—" : Team;
    public string CapsDisplay => Caps.HasValue ? Caps.Value.ToString() : "—";
    public string BirthDisplay => string.IsNullOrWhiteSpace(Birth) ? "—" : Birth;
    public string Initials
    {
        get
        {
            var parts = (Name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
        }
    }
    public string HeritageHintDisplay { get; init; } = "—";
    public bool HasHeritageHint { get; init; }
    public string? PrimaryHintCountry { get; init; }
    public string? PrimaryHintReason { get; init; }
    public string EligibilityDisplay { get; init; } = "";
    public IReadOnlyList<NationBadge> NationBadges { get; init; } = [];
}

public sealed record EvidenceFinding(string Kind, string Country, string Url, string Note);

public sealed record ReviewItem(
    long Id,
    string Status,
    bool Applied,
    string Uid,
    string Kind,
    string Country,
    string Url,
    string Note,
    string PlayerName,
    string Birth,
    IReadOnlyList<string> Nations,
    string Team,
    int? Caps)
{
    public string CountryDisplay => string.IsNullOrWhiteSpace(Country) ? "İncelenecek" : Country;
    public string NationsDisplay => Nations.Count > 0 ? string.Join(", ", Nations) : "bilinmiyor";
    public string DetailSummary =>
        $"FM UID {Uid} · FM vatandaşlıkları: {NationsDisplay} · A takım: {(string.IsNullOrWhiteSpace(Team) ? "bilinmiyor" : Team)} · A maç: {(Caps.HasValue ? Caps.Value.ToString() : "bilinmiyor")}\n{Note}\n{Url}";
}

public sealed record ApprovedAddition(
    long ProposalId,
    string Uid,
    string Name,
    string Birth,
    string Kind,
    string Country,
    IReadOnlyList<string> CurrentCountries,
    bool Applied)
{
    public string CurrentCountriesDisplay => CurrentCountries.Count > 0 ? string.Join(", ", CurrentCountries) : "—";
    public string StatusDisplay => Applied ? "Uygulandı ✓" : "Bekliyor";
}

public sealed record AuditEntry(long Id, string At, string Action, string Details);

public sealed record PlatformPathInfo(
    string Platform,
    string EditorDataDir,
    bool EditorDataExists,
    string? GameDir,
    bool GameInstalled);
