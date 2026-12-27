using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using FMOrigins.Models;
using FMOrigins.Services;

namespace FMOrigins.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    public StorageService Storage { get; }
    public LiveApplyService LiveBridge { get; } = new();
    public FacepackService Facepacks { get; } = new();
    public FlagService Flags { get; } = new();
    private CancellationTokenSource? _scanCts;

    public ObservableCollection<PlayerRecord> Players { get; } = [];
    public ObservableCollection<ReviewItem> Reviews { get; } = [];
    public ObservableCollection<ApprovedAddition> ApprovedQueue { get; } = [];
    private List<ApprovedAddition> _allApprovedQueue = [];
    public ObservableCollection<AuditEntry> AuditEntries { get; } = [];
    public ObservableCollection<NationBadge> SelectedPlayerBadges { get; } = [];
    public ObservableCollection<string> CountryFilters { get; } = ["Tüm ülkeler"];

    public PlatformOption[] PlatformOptions { get; } =
    [
        new("Steam", "M11.979 0C5.678 0 .511 4.86.022 11.037l6.432 2.658c.545-.371 1.203-.59 1.912-.59.063 0 .125.004.188.006l2.861-4.142V8.91c0-2.495 2.028-4.524 4.524-4.524 2.494 0 4.524 2.031 4.524 4.527s-2.03 4.525-4.524 4.525h-.105l-4.076 2.911c0 .052.004.105.004.159 0 1.875-1.515 3.396-3.39 3.396-1.635 0-3.016-1.173-3.331-2.727L.436 15.27C1.862 20.307 6.486 24 11.979 24c6.627 0 11.999-5.373 11.999-12S18.605 0 11.979 0zM7.54 18.21l-1.473-.61c.262.543.714.999 1.314 1.25 1.297.539 2.793-.076 3.332-1.375.263-.63.264-1.319.005-1.949s-.75-1.121-1.377-1.383c-.624-.26-1.29-.249-1.878-.03l1.523.63c.956.4 1.409 1.5 1.009 2.455-.397.957-1.497 1.41-2.454 1.012H7.54zm11.415-9.303c0-1.662-1.353-3.015-3.015-3.015-1.665 0-3.015 1.353-3.015 3.015 0 1.665 1.35 3.015 3.015 3.015 1.663 0 3.015-1.35 3.015-3.015zm-5.273-.005c0-1.252 1.013-2.266 2.265-2.266 1.249 0 2.266 1.014 2.266 2.266 0 1.251-1.017 2.265-2.266 2.265-1.253 0-2.265-1.014-2.265-2.265z", "#1D4ED8"),
        new("Epic Games", "M3.537 0C2.165 0 1.66.506 1.66 1.879V18.44a4.262 4.262 0 00.02.433c.031.3.037.59.316.92.027.033.311.245.311.245.153.075.258.13.43.2l8.335 3.491c.433.199.614.276.928.27h.002c.314.006.495-.071.928-.27l8.335-3.492c.172-.07.277-.124.43-.2 0 0 .284-.211.311-.243.28-.33.285-.621.316-.92a4.261 4.261 0 00.02-.434V1.879c0-1.373-.506-1.88-1.878-1.88zm13.366 3.11h.68c1.138 0 1.688.553 1.688 1.696v1.88h-1.374v-1.8c0-.369-.17-.54-.523-.54h-.235c-.367 0-.537.17-.537.539v5.81c0 .369.17.54.537.54h.262c.353 0 .523-.171.523-.54V8.619h1.373v2.143c0 1.144-.562 1.71-1.7 1.71h-.694c-1.138 0-1.7-.566-1.7-1.71V4.82c0-1.144.562-1.709 1.7-1.709zm-12.186.08h3.114v1.274H6.117v2.603h1.648v1.275H6.117v2.774h1.74v1.275h-3.14zm3.816 0h2.198c1.138 0 1.7.564 1.7 1.708v2.445c0 1.144-.562 1.71-1.7 1.71h-.799v3.338h-1.4zm4.53 0h1.4v9.201h-1.4zm-3.13 1.235v3.392h.575c.354 0 .523-.171.523-.54V4.965c0-.368-.17-.54-.523-.54zm-3.74 10.147a1.708 1.708 0 01.591.108 1.745 1.745 0 01.49.299l-.452.546a1.247 1.247 0 00-.308-.195.91.91 0 00-.363-.068.658.658 0 00-.28.06.703.703 0 00-.224.163.783.783 0 00-.151.243.799.799 0 00-.056.299v.008a.852.852 0 00.056.31.7.7 0 00.157.245.736.736 0 00.238.16.774.774 0 00.303.058.79.79 0 00.445-.116v-.339h-.548v-.565H7.37v1.255a2.019 2.019 0 01-.524.307 1.789 1.789 0 01-.683.123 1.642 1.642 0 01-.602-.107 1.46 1.46 0 01-.478-.3 1.371 1.371 0 01-.318-.455 1.438 1.438 0 01-.115-.58v-.008a1.426 1.426 0 01.113-.57 1.449 1.449 0 01.312-.46 1.418 1.418 0 01.474-.309 1.58 1.58 0 01.598-.111 1.708 1.708 0 01.045 0zm11.963.008a2.006 2.006 0 01.612.094 1.61 1.61 0 01.507.277l-.386.546a1.562 1.562 0 00-.39-.205 1.178 1.178 0 00-.388-.07.347.347 0 00-.208.052.154.154 0 00-.07.127v.008a.158.158 0 00.022.084.198.198 0 00.076.066.831.831 0 00.147.06c.062.02.14.04.236.061a3.389 3.389 0 01.43.122 1.292 1.292 0 01.328.17.678.678 0 01.207.24.739.739 0 01.071.337v.008a.865.865 0 01-.081.382.82.82 0 01-.229.285 1.032 1.032 0 01-.353.18 1.606 1.606 0 01-.46.061 2.16 2.16 0 01-.71-.116 1.718 1.718 0 01-.593-.346l.43-.514c.277.223.578.335.9.335a.457.457 0 00.236-.05.157.157 0 00.082-.142v-.008a.15.15 0 00-.02-.077.204.204 0 00-.073-.066.753.753 0 00-.143-.062 2.45 2.45 0 00-.233-.062 5.036 5.036 0 01-.413-.113 1.26 1.26 0 01-.331-.16.72.72 0 01-.222-.243.73.73 0 01-.082-.36v-.008a.863.863 0 01.074-.359.794.794 0 01.214-.283 1.007 1.007 0 01.34-.185 1.423 1.423 0 01.448-.066 2.006 2.006 0 01.025 0zm-9.358.025h.742l1.183 2.81h-.825l-.203-.499H8.623l-.198.498h-.81zm2.197.02h.814l.663 1.08.663-1.08h.814v2.79h-.766v-1.602l-.711 1.091h-.016l-.707-1.083v1.593h-.754zm3.469 0h2.235v.658h-1.473v.422h1.334v.61h-1.334v.442h1.493v.658h-2.255zm-5.3.897l-.315.793h.624zm-1.145 5.19h8.014l-4.09 1.348z", "#1E293B"),
        new("Game Pass", "M4.102 21.033C6.211 22.881 8.977 24 12 24c3.026 0 5.789-1.119 7.902-2.967 1.877-1.912-4.316-8.709-7.902-11.417-3.582 2.708-9.779 9.505-7.898 11.417zm11.16-14.406c2.5 2.961 7.484 10.313 6.076 12.912C23.002 17.48 24 14.861 24 12.004c0-3.34-1.365-6.362-3.57-8.536 0 0-.027-.022-.082-.042-.063-.022-.152-.045-.281-.045-.592 0-1.985.434-4.805 3.246zM3.654 3.426c-.057.02-.082.041-.086.042C1.365 5.642 0 8.664 0 12.004c0 2.854.998 5.473 2.661 7.533-1.401-2.605 3.579-9.951 6.08-12.91-2.82-2.813-4.216-3.245-4.806-3.245-.131 0-.223.021-.281.046v-.002zM12 3.551S9.055 1.828 6.755 1.746c-.903-.033-1.454.295-1.521.339C7.379.646 9.659 0 11.984 0H12c2.334 0 4.605.646 6.766 2.085-.068-.046-.615-.372-1.52-.339C14.946 1.828 12 3.545 12 3.545v.006z", "#107C10")
    ];
    public string[] GameVersions { get; } = Fm26BridgeService.SupportedGameVersions;
    public string[] Platforms { get; } = ["Steam", "Epic Games", "Game Pass"];
    public string[] PlayerModes { get; } = ["Tümü", "Millî takım seçebilir", "Çift/Çoklu vatandaşlık", "Tek vatandaşlık", "Olası köken adayı"];
    public string[] PlayerOrigins { get; } = ["Tümü", "Gerçek oyuncular", "Yapay (Newgen)", "Belirtilmemiş"];
    public string[] ReviewFilters { get; } = ["Bekliyor", "Onaylandı", "Reddedildi", "Tümü"];

    [ObservableProperty] private string _selectedGameVersion = "FM26";
    [ObservableProperty] private string _selectedPlatform = "Epic Games";
    [ObservableProperty] private PlatformOption _selectedPlatformOption;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _selectedPlayerMode = "Tümü";
    [ObservableProperty] private string _selectedPlayerOrigin = "Tümü";
    [ObservableProperty] private string _selectedCountryFilter = "Tüm ülkeler";
    [ObservableProperty] private string _selectedReviewFilter = "Bekliyor";
    [ObservableProperty] private string _queueSearchText = "";
    [ObservableProperty] private string _playerCountLabel = "0 oyuncu";
    [ObservableProperty] private int _currentPage = 1;
    [ObservableProperty] private bool _canGoPrev;
    [ObservableProperty] private bool _canGoNext;
    [ObservableProperty] private string _pageLabel = "Sayfa 1";
    private const int PageSize = 500;
    [ObservableProperty] private string _statusMessage = "Hazır";
    [ObservableProperty] private string _queueBanner = "";
    [ObservableProperty] private string _liveStatusBadge = "FM26: Kontrol ediliyor…";
    [ObservableProperty] private string _liveReadinessText = "";
    [ObservableProperty] private bool _isFm26Running;
    [ObservableProperty] private bool _isLightTheme;
    [ObservableProperty] private bool _isBusy;

    public string ThemeButtonLabel => IsLightTheme ? "🌙 Koyu" : "☀ Açık";

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FM Origins",
        "settings.json");

    partial void OnIsLightThemeChanged(bool value)
    {
        OnPropertyChanged(nameof(ThemeButtonLabel));
        if (Avalonia.Application.Current is not null)
        {
            Avalonia.Application.Current.RequestedThemeVariant =
                value ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
        }
        SavePreferences();
    }

    partial void OnSelectedGameVersionChanged(string value)
    {
        Facepacks.SetGameVersion(value);
        RefreshQueueBanner();
        RefreshLiveStatus();
        SavePreferences();
    }

    private static (bool LightTheme, string GameVersion) LoadPreferences()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var txt = File.ReadAllText(SettingsPath);
                using var doc = System.Text.Json.JsonDocument.Parse(txt);
                var light = doc.RootElement.TryGetProperty("lightTheme", out var p1) && p1.GetBoolean();
                var gv = doc.RootElement.TryGetProperty("gameVersion", out var p2) ? (p2.GetString() ?? "FM26") : "FM26";
                if (gv != "FM27") gv = "FM26";
                return (light, gv);
            }
        }
        catch { }
        return (false, "FM26");
    }

    private void SavePreferences()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(SettingsPath, System.Text.Json.JsonSerializer.Serialize(new
            {
                lightTheme = IsLightTheme,
                gameVersion = SelectedGameVersion
            }));
        }
        catch { }
    }

    public void ToggleTheme() => IsLightTheme = !IsLightTheme;

    [ObservableProperty] private string _kpiPlayers = "0";
    [ObservableProperty] private string _kpiCandidates = "0";
    [ObservableProperty] private string _kpiPending = "0";
    [ObservableProperty] private string _kpiApproved = "0";

    [ObservableProperty] private PlayerRecord? _selectedPlayer;
    [ObservableProperty] private Avalonia.Media.Imaging.Bitmap? _selectedPlayerFace;
    [ObservableProperty] private ReviewItem? _selectedReview;
    [ObservableProperty] private ApprovedAddition? _selectedQueueItem;

    public string SelectedReviewDetail => SelectedReview?.DetailSummary ?? "Ayrıntı görmek için bir öneri seçin.";
    public bool HasSearchText => !string.IsNullOrEmpty(SearchText);
    public bool HasSelectedPlayer => SelectedPlayer is not null;
    public bool HasSelectedPlayerFace => SelectedPlayerFace is not null;
    public bool SelectedPlayerHasHint => SelectedPlayer?.HasHeritageHint == true;
    public string SelectedPlayerHintBanner =>
        SelectedPlayer is { HasHeritageHint: true } p
            ? $"{p.PrimaryHintCountry} · {p.PrimaryHintReason}"
            : "Otomatik köken adayı tespit edilmedi.";

    private static void MigrateLegacyDataIfNeeded()
    {
        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var legacyDir = Path.Combine(localAppData, "FM Koken Editoru");
            var newDir = Path.Combine(localAppData, "FM Origins");
            if (!Directory.Exists(legacyDir) || File.Exists(Path.Combine(newDir, "fm26.sqlite3")))
                return;

            Directory.CreateDirectory(newDir);
            foreach (var file in Directory.GetFiles(legacyDir))
            {
                var dest = Path.Combine(newDir, Path.GetFileName(file));
                if (!File.Exists(dest))
                    File.Copy(file, dest, overwrite: false);
            }
            foreach (var sub in Directory.GetDirectories(legacyDir))
            {
                var destSub = Path.Combine(newDir, Path.GetFileName(sub));
                Directory.CreateDirectory(destSub);
                foreach (var file in Directory.GetFiles(sub))
                {
                    var dest = Path.Combine(destSub, Path.GetFileName(file));
                    if (!File.Exists(dest))
                        File.Copy(file, dest, overwrite: false);
                }
            }
        }
        catch { }
    }

    public MainWindowViewModel(string? dbPath = null)
    {
        if (dbPath is null)
            MigrateLegacyDataIfNeeded();
        var defaultPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FM Origins",
            "fm26.sqlite3");
        Storage = new StorageService(dbPath ?? defaultPath);
        _selectedPlatformOption = PlatformOptions.FirstOrDefault(p => p.IsEpic) ?? PlatformOptions[0];
        var (savedLight, savedGameVersion) = LoadPreferences();
        _selectedGameVersion = savedGameVersion;
        Facepacks.SetGameVersion(savedGameVersion);
        _isLightTheme = savedLight;
        OnPropertyChanged(nameof(ThemeButtonLabel));
        if (_isLightTheme && Avalonia.Application.Current is not null)
            Avalonia.Application.Current.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        RefreshAll();
        StatusMessage = $"Aktif proje · {Storage.DbPath}";
    }

    partial void OnSelectedPlatformOptionChanged(PlatformOption value)
    {
        if (value is not null && SelectedPlatform != value.Name)
            SelectedPlatform = value.Name;
    }

    partial void OnSelectedPlayerChanged(PlayerRecord? value)
    {
        var oldFace = SelectedPlayerFace;
        SelectedPlayerFace = value is null ? null : Facepacks.LoadFaceBitmap(value.Uid);
        oldFace?.Dispose();

        SelectedPlayerBadges.Clear();
        if (value is not null)
        {
            foreach (var b in value.NationBadges)
            {
                var cachedFlag = Flags.TryLoadCachedFlag(b.Name);
                SelectedPlayerBadges.Add(b with { Flag = cachedFlag });
            }
            _ = LoadMissingFlagsAsync(value.Uid);
        }

        OnPropertyChanged(nameof(HasSelectedPlayer));
        OnPropertyChanged(nameof(HasSelectedPlayerFace));
        OnPropertyChanged(nameof(SelectedPlayerHasHint));
        OnPropertyChanged(nameof(SelectedPlayerHintBanner));
    }

    private async Task LoadMissingFlagsAsync(string expectedUid)
    {
        var current = SelectedPlayerBadges.ToList();
        for (var i = 0; i < current.Count; i++)
        {
            if (current[i].HasFlag)
                continue;
            var bmp = await Flags.GetOrFetchFlagAsync(current[i].Name);
            if (bmp is null || SelectedPlayer?.Uid != expectedUid)
                continue;

            var idx = i;
            var updated = current[i] with { Flag = bmp };
            await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (SelectedPlayer?.Uid == expectedUid && idx < SelectedPlayerBadges.Count)
                    SelectedPlayerBadges[idx] = updated;
            });
        }
    }

    partial void OnSelectedReviewChanged(ReviewItem? value) => OnPropertyChanged(nameof(SelectedReviewDetail));
    partial void OnSelectedPlatformChanged(string value) => RefreshQueueBanner();
    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(HasSearchText));
        if (string.IsNullOrWhiteSpace(value))
        {
            CurrentPage = 1;
            RefreshPlayers();
        }
    }

    partial void OnQueueSearchTextChanged(string value) => ApplyQueueFilter();

    public void ClearSearch() => SearchText = "";

    public void RemoveLoadedPlayers()
    {
        if (IsBusy) return;
        var removed = Storage.ClearPlayers();
        SelectedPlayer = null;
        SearchText = "";
        SelectedPlayerMode = "Tümü";
        SelectedPlayerOrigin = "Tümü";
        SelectedCountryFilter = "Tüm ülkeler";
        RefreshAll();
        StatusMessage = removed > 0
            ? $"{removed:N0} oyuncu ve yüklenen liste kaldırıldı. Yeni CSV/XML dosyasını sürükleyip bırakabilirsiniz."
            : "Kaldırılacak oyuncu kaydı yok.";
    }
    partial void OnSelectedPlayerModeChanged(string value) { CurrentPage = 1; RefreshPlayers(); }
    partial void OnSelectedPlayerOriginChanged(string value) { CurrentPage = 1; RefreshPlayers(); }
    partial void OnSelectedCountryFilterChanged(string value) { CurrentPage = 1; RefreshPlayers(); }
    partial void OnSelectedReviewFilterChanged(string value) => RefreshReviews();

    public void RefreshAll()
    {
        RefreshCountryFilters();
        RefreshPlayers();
        RefreshReviews();
        RefreshQueueAndAudit();
        RefreshKpis();
        RefreshQueueBanner();
        RefreshLiveStatus();
    }

    public void RefreshLiveStatus()
    {
        var report = LiveBridge.CheckReadiness();
        IsFm26Running = report.IsProcessRunning;
        LiveStatusBadge = report.IsProcessRunning
            ? $"● {SelectedGameVersion} Açık (PID {report.ProcessInfo.ProcessId})"
            : $"○ {SelectedGameVersion} Kapalı";
        LiveReadinessText = report.Summary;
    }

    public void CreateProfileTemplate()
    {
        var proc = Fm26ProcessService.DetectRunningProcess();
        var ver = string.IsNullOrWhiteSpace(proc.FileVersion) ? "26.0.0" : proc.FileVersion;
        var path = LiveBridge.WriteTemplateProfile(ver, SelectedPlatform);
        RefreshLiveStatus();
        StatusMessage = $"Bellek profil şablonu oluşturuldu: {path}";
    }

    public void RefreshCountryFilters()
    {
        var current = SelectedCountryFilter;
        var allCountries = Storage.GetAllCountries();

        CountryFilters.Clear();
        CountryFilters.Add("Tüm ülkeler");
        foreach (var c in allCountries)
            CountryFilters.Add(c);

        SelectedCountryFilter = CountryFilters.Contains(current) ? current : "Tüm ülkeler";
    }

    public void ClearPlayerFilters()
    {
        SearchText = "";
        SelectedPlayerMode = "Tümü";
        SelectedPlayerOrigin = "Tümü";
        SelectedCountryFilter = "Tüm ülkeler";
        RefreshPlayers();
    }

    public void LoadSampleData()
    {
        if (IsBusy) return;
        var added = Storage.ImportSamplePlayers();
        RefreshAll();
        StatusMessage = added > 0
            ? $"{added} örnek oyuncu yüklendi. Şimdi 'Olası Kökenleri Tara' veya bir oyuncuya tıklayıp deneyebilirsiniz."
            : "Örnek oyuncular zaten yüklü.";
    }

    public void NextPage()
    {
        if (!CanGoNext) return;
        CurrentPage++;
        RefreshPlayers();
    }

    public void PrevPage()
    {
        if (!CanGoPrev || CurrentPage <= 1) return;
        CurrentPage--;
        RefreshPlayers();
    }

    public void RefreshPlayers()
    {
        var total = Storage.GetTotalPlayerCount();
        var offset = (CurrentPage - 1) * PageSize;
        var list = Storage.GetPlayers(SearchText, SelectedPlayerMode, SelectedCountryFilter, limit: PageSize, originFilter: SelectedPlayerOrigin, offset: offset);
        Players.Clear();
        foreach (var item in list)
            Players.Add(item);

        CanGoPrev = CurrentPage > 1;
        CanGoNext = list.Count >= PageSize && (offset + list.Count) < total && SelectedPlayerMode != "Olası köken adayı" && SelectedCountryFilter == "Tüm ülkeler";
        PageLabel = $"Sayfa {CurrentPage:N0}";
        PlayerCountLabel = list.Count >= PageSize && total > PageSize
            ? $"{offset + 1:N0}-{offset + list.Count:N0} / {total:N0} oyuncu"
            : $"{list.Count:N0} oyuncu";
    }

    public void RefreshReviews()
    {
        var list = Storage.GetReviews(SelectedReviewFilter);
        Reviews.Clear();
        foreach (var item in list)
            Reviews.Add(item);
    }

    public void RefreshQueueAndAudit()
    {
        _allApprovedQueue = Storage.GetApprovedAdditions(includeTeam: true);
        ApplyQueueFilter();

        var logs = Storage.GetAuditLog();
        AuditEntries.Clear();
        foreach (var entry in logs)
            AuditEntries.Add(entry);
    }

    private void ApplyQueueFilter()
    {
        var q = (QueueSearchText ?? "").Trim();
        var qNorm = Countries.Normalize(q);
        ApprovedQueue.Clear();
        foreach (var item in _allApprovedQueue)
        {
            if (string.IsNullOrEmpty(q) ||
                Countries.Normalize(item.Name).Contains(qNorm, StringComparison.Ordinal) ||
                Countries.Normalize(item.Country).Contains(qNorm, StringComparison.Ordinal) ||
                item.Uid.Contains(q, StringComparison.Ordinal))
            {
                ApprovedQueue.Add(item);
            }
        }
    }

    public void RefreshKpis()
    {
        var total = Storage.GetTotalPlayerCount();
        var pending = Storage.GetReviews("Bekliyor").Count;
        var approved = Storage.GetApprovedAdditions(includeTeam: true).Count;
        KpiPlayers = total.ToString("N0");
        KpiCandidates = total <= 10000
            ? Storage.GetPlayers().Count(p => p.HasHeritageHint).ToString("N0")
            : "Taramayla";
        KpiPending = pending.ToString("N0");
        KpiApproved = approved.ToString("N0");
    }

    public void RefreshQueueBanner()
    {
        var info = Fm26BridgeService.DetectPlatformPaths(SelectedPlatform, SelectedGameVersion);
        var pendingCount = ApprovedQueue.Count(a => !a.Applied);
        var folderState = info.EditorDataExists ? "editor data bulundu" : "editor data klasörü yok (XML ile oluşturulabilir)";
        QueueBanner = $"{ApprovedQueue.Count} onaylı işlem ({pendingCount} uygulanacak) · {SelectedGameVersion} · {info.Platform} · {folderState}";
    }

    public async Task ImportCsvAsync(string path)
    {
        if (IsBusy) return;
        IsBusy = true;
        var label = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".txt" => "TXT",
            ".html" or ".htm" => "HTML",
            _ => "CSV"
        };
        StatusMessage = $"{label} içe aktarılıyor…";
        try
        {
            var added = await Task.Run(() => Storage.ImportPlayers(path, SelectedPlatform));
            RefreshAll();
            StatusMessage = $"{added:N0} yeni oyuncu ({label}) içe alındı.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Hata: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task ImportXmlAsync(string path)
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "FM26 XML içe aktarılıyor…";
        try
        {
            var added = await Task.Run(() => Fm26BridgeService.ImportEditorXml(Storage, path, SelectedPlatform));
            RefreshAll();
            StatusMessage = $"{added} oyuncu FM26 XML dosyasından içe alındı.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"XML içe aktarma hatası: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task ScanPlayersAsync(IReadOnlyList<string> uids)
    {
        if (IsBusy || uids.Count == 0) return;
        IsBusy = true;
        _scanCts = new CancellationTokenSource();
        var ct = _scanCts.Token;

        var wikimedia = new WikimediaService(Storage);
        var tm = new TransfermarktService(Storage);
        var done = 0;
        var matched = 0;
        var added = 0;

        try
        {
            await Task.Run(async () =>
            {
                foreach (var uid in uids)
                {
                    if (ct.IsCancellationRequested)
                        break;
                    var res = await WikimediaService.ResearchPlayerFullAsync(Storage, wikimedia, tm, uid, true, ct);
                    if (res.HasValue)
                    {
                        matched++;
                        added += res.Value;
                    }
                    done++;
                    StatusMessage = $"Taranan {done}/{uids.Count} · Eşleşen {matched} · Yeni kanıt {added}";
                }
            }, ct);

            var tmNote = tm.IsBlocked ? " · Transfermarkt erişim kısıtı algılandı (atlandı)" : "";
            RefreshAll();
            StatusMessage = $"{(ct.IsCancellationRequested ? "Tarama durduruldu" : "Tarama tamamlandı")} · {done} oyuncu · {matched} eşleşme · {added} yeni kanıt{tmNote}";
        }
        catch (OperationCanceledException)
        {
            RefreshAll();
            StatusMessage = $"Tarama durduruldu · {done} oyuncu · {matched} eşleşme · {added} yeni kanıt";
        }
        catch (Exception ex)
        {
            RefreshAll();
            StatusMessage = $"Tarama hatası: {ex.Message}";
        }
        finally
        {
            _scanCts?.Dispose();
            _scanCts = null;
            IsBusy = false;
        }
    }

    public void StopScan() => _scanCts?.Cancel();

    public void DecideReviews(IEnumerable<long> ids, string status)
    {
        var list = ids.ToList();
        if (list.Count == 0 || IsBusy) return;
        var backupFile = Storage.Backup();
        var count = Storage.Decide(list, status);
        RefreshAll();
        StatusMessage = $"{count} karar kaydedildi ({status}) · Yedek: {Path.GetFileName(backupFile)}";
    }

    public void UndoLastDecision()
    {
        if (IsBusy) return;
        Storage.Backup();
        var count = Storage.UndoLastDecision();
        RefreshAll();
        StatusMessage = count > 0 ? $"{count} karar geri alındı." : "Geri alınacak karar yok.";
    }

    public void QuickApproveSelectedHint()
    {
        var p = SelectedPlayer;
        if (p is null || string.IsNullOrWhiteSpace(p.PrimaryHintCountry))
            return;

        var url = $"{WikimediaService.WdHost}/wiki/Special:Search?search={Uri.EscapeDataString(p.Name)}";
        var note = p.PrimaryHintReason ?? $"Otomatik tespit edilen {p.PrimaryHintCountry} kökeni.";
        Storage.QuickApprove(p.Uid, "Vatandaşlık", p.PrimaryHintCountry, url, note);
        if (!p.Caps.HasValue || p.Caps.Value == 0)
            Storage.QuickApprove(p.Uid, "Millî takım", p.PrimaryHintCountry, WikimediaService.FifaUrl, $"{note} (Millî takım tercihi)");

        var uid = p.Uid;
        var country = p.PrimaryHintCountry;
        RefreshAll();
        SelectedPlayer = Players.FirstOrDefault(x => x.Uid == uid);
        StatusMessage = $"{p.Name} için {country} tek tıkla onaylandı ve FM26 kuyruğuna eklendi.";
    }

    public int QuickApproveFilteredHints()
    {
        if (IsBusy) return 0;
        var candidates = Players.Where(p => p.HasHeritageHint && !string.IsNullOrWhiteSpace(p.PrimaryHintCountry)).ToList();
        if (candidates.Count == 0)
        {
            StatusMessage = "Mevcut görünümde toplu onaylanacak olası köken adayı yok.";
            return 0;
        }

        Storage.Backup();
        var batch = new List<(string Uid, string Kind, string Country, string Url, string Note)>();
        foreach (var p in candidates)
        {
            var url = $"{WikimediaService.WdHost}/wiki/Special:Search?search={Uri.EscapeDataString(p.Name)}";
            var note = p.PrimaryHintReason ?? $"Otomatik tespit edilen {p.PrimaryHintCountry} kökeni.";
            batch.Add((p.Uid, "Vatandaşlık", p.PrimaryHintCountry!, url, note));
            if (!p.Caps.HasValue || p.Caps.Value == 0)
                batch.Add((p.Uid, "Millî takım", p.PrimaryHintCountry!, WikimediaService.FifaUrl, $"{note} (Millî takım tercihi)"));
        }

        var approved = Storage.QuickApproveBatch(batch);
        RefreshAll();
        StatusMessage = $"{candidates.Count} aday oyuncu ({approved} işlem) toplu olarak onaylanıp FM26 kuyruğuna eklendi.";
        return approved;
    }

    public void SetQueueApplied(IEnumerable<long> ids, bool applied)
    {
        var count = Storage.MarkApplied(ids, applied);
        RefreshAll();
        StatusMessage = $"{count} kayıt {(applied ? "uygulandı" : "bekliyor")} olarak işaretlendi.";
    }
}
