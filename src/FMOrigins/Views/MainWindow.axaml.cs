using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FMOrigins.Models;
using FMOrigins.Services;
using FMOrigins.ViewModels;

namespace FMOrigins.Views;

public partial class MainWindow : Window
{
    private MainWindowViewModel Vm => (MainWindowViewModel)DataContext!;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainWindowViewModel();
        AddHandler(DragDrop.DragOverEvent, OnFileDragOver);
        AddHandler(DragDrop.DropEvent, OnFileDrop);
        KeyDown += OnWindowKeyDown;
    }

    private async void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && !string.IsNullOrEmpty(Vm.SearchText))
        {
            Vm.ClearSearch();
            e.Handled = true;
        }
        else if (e.Key == Key.C && e.KeyModifiers.HasFlag(KeyModifiers.Control) && !SearchBox.IsFocused && Vm.SelectedPlayer is not null)
        {
            if (Clipboard is not null)
            {
                await Clipboard.SetTextAsync(Vm.SelectedPlayer.Uid);
                Vm.StatusMessage = $"FM UID panoya kopyalandı: {Vm.SelectedPlayer.Uid} ({Vm.SelectedPlayer.Name})";
            }
            e.Handled = true;
        }
    }

    private void OnPrevPageClick(object? sender, RoutedEventArgs e) => Vm.PrevPage();

    private void OnNextPageClick(object? sender, RoutedEventArgs e) => Vm.NextPage();

    private async void OnCopyUidMenuClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedPlayer is not null && Clipboard is not null)
        {
            await Clipboard.SetTextAsync(Vm.SelectedPlayer.Uid);
            Vm.StatusMessage = $"FM UID panoya kopyalandı: {Vm.SelectedPlayer.Uid} ({Vm.SelectedPlayer.Name})";
        }
    }

    private void OnFileDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains(DataFormats.Files) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void OnFileDrop(object? sender, DragEventArgs e)
    {
        var files = e.Data.GetFiles();
        if (files is null) return;
        foreach (var item in files)
        {
            var localPath = item.Path.LocalPath;
            if (string.IsNullOrWhiteSpace(localPath) || !File.Exists(localPath))
                continue;

            var ext = Path.GetExtension(localPath).ToLowerInvariant();
            if (ext is ".csv" or ".txt" or ".html" or ".htm")
            {
                await Vm.ImportCsvAsync(localPath);
            }
            else if (ext == ".xml")
            {
                await Vm.ImportXmlAsync(localPath);
            }
            else if (ext == ".sqlite3")
            {
                Vm.Storage.SwitchDatabase(localPath);
                Vm.RefreshAll();
                Vm.StatusMessage = $"Proje açıldı · {Vm.Storage.DbPath}";
            }
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Vm.RefreshPlayers();
    }

    private void OnFilterClick(object? sender, RoutedEventArgs e) => Vm.RefreshPlayers();

    private void OnToggleThemeClick(object? sender, RoutedEventArgs e) => Vm.ToggleTheme();

    private void OnClearFiltersClick(object? sender, RoutedEventArgs e) => Vm.ClearPlayerFilters();

    private void OnLoadSampleClick(object? sender, RoutedEventArgs e) => Vm.LoadSampleData();

    private async void OnImportCsvClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "FM26 Oyuncu Dosyası Seç (CSV / TXT / HTML)",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Oyuncu Dosyaları (CSV / TXT / HTML)") { Patterns = ["*.csv", "*.txt", "*.html", "*.htm"] }]
        });
        if (files.Count > 0)
            await Vm.ImportCsvAsync(files[0].Path.LocalPath);
    }

    private async void OnImportXmlClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "FM26 Pre-Game Editor XML Dosyası Seç",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("FM26 XML") { Patterns = ["*.xml"] }]
        });
        if (files.Count > 0)
            await Vm.ImportXmlAsync(files[0].Path.LocalPath);
    }

    private async void OnNewProjectClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Yeni SQLite Proje Dosyası Oluştur",
                SuggestedFileName = "fm26_yeni_proje.sqlite3",
                DefaultExtension = "sqlite3",
                FileTypeChoices = [new FilePickerFileType("SQLite") { Patterns = ["*.sqlite3"] }]
            });
            if (file is not null)
            {
                Vm.Storage.SwitchDatabase(file.Path.LocalPath);
                Vm.RefreshAll();
                Vm.StatusMessage = $"Yeni proje oluşturuldu · {Vm.Storage.DbPath}";
            }
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Proje oluşturulamadı: {ex.Message}";
        }
    }

    private async void OnOpenProjectClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "SQLite Proje Dosyası Aç",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("SQLite") { Patterns = ["*.sqlite3"] }]
            });
            if (files.Count > 0)
            {
                Vm.Storage.SwitchDatabase(files[0].Path.LocalPath);
                Vm.RefreshAll();
                Vm.StatusMessage = $"Proje açıldı · {Vm.Storage.DbPath}";
            }
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Proje açılamadı: {ex.Message}";
        }
    }

    private void OnBackupClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var path = Vm.Storage.Backup();
            Vm.StatusMessage = $"Yedek oluşturuldu · {path}";
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Yedek alınamadı: {ex.Message}";
        }
    }

    private async void OnExportJsonClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Onaylı Planı JSON Olarak Kaydet",
                SuggestedFileName = "fm26_plan.json",
                DefaultExtension = "json",
                FileTypeChoices = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
            });
            if (file is not null)
            {
                var count = Vm.Storage.ExportPlanJson(file.Path.LocalPath);
                Vm.RefreshQueueAndAudit();
                Vm.StatusMessage = $"{count} oyuncunun onaylı önerileri JSON olarak dışa aktarıldı.";
            }
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"JSON dışa aktarılamadı: {ex.Message}";
        }
    }

    private async void OnExportXmlClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "FM26 Editor XML Kaydet",
                SuggestedFileName = "fm26_koken_ek_uyruklar.xml",
                DefaultExtension = "xml",
                FileTypeChoices = [new FilePickerFileType("FM26 XML") { Patterns = ["*.xml"] }]
            });
            if (file is not null)
            {
                var count = Fm26BridgeService.ExportFm26Xml(Vm.Storage, file.Path.LocalPath, gameVersion: Vm.SelectedGameVersion);
                Vm.RefreshQueueAndAudit();
                Vm.StatusMessage = $"{count} onaylı işlem FM26 XML dosyasına yazıldı.";
            }
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"XML dışa aktarılamadı: {ex.Message}";
        }
    }

    private async void OnExportCsvClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Onaylı Kuyruğu CSV Olarak Kaydet",
                SuggestedFileName = "fm26_onayli_kuyruk.csv",
                DefaultExtension = "csv",
                FileTypeChoices = [new FilePickerFileType("CSV") { Patterns = ["*.csv"] }]
            });
            if (file is not null)
            {
                var count = Fm26BridgeService.ExportApplyCsv(Vm.Storage, file.Path.LocalPath);
                Vm.RefreshQueueAndAudit();
                Vm.StatusMessage = $"{count} onaylı işlem CSV dosyasına yazıldı.";
            }
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"CSV dışa aktarılamadı: {ex.Message}";
        }
    }

    private async void OnScanCandidatesClick(object? sender, RoutedEventArgs e)
    {
        var candidates = Vm.Storage.GetPlayers(mode: "Olası köken adayı");
        if (candidates.Count == 0)
        {
            Vm.StatusMessage = "Mevcut listede olası eksik köken adayı bulunamadı.";
            return;
        }
        Vm.SelectedPlayerMode = "Olası köken adayı";
        await Vm.ScanPlayersAsync(candidates.Select(c => c.Uid).ToList());
    }

    private async void OnResearchSelectedClick(object? sender, RoutedEventArgs e)
    {
        var selected = PlayersGrid.SelectedItems.OfType<PlayerRecord>().Select(p => p.Uid).ToList();
        if (selected.Count > 0)
            await Vm.ScanPlayersAsync(selected);
    }

    private async void OnResearchFilteredClick(object? sender, RoutedEventArgs e)
    {
        var uids = Vm.Players.Select(p => p.Uid).ToList();
        if (uids.Count > 0)
            await Vm.ScanPlayersAsync(uids);
    }

    private void OnStopScanClick(object? sender, RoutedEventArgs e) => Vm.StopScan();

    private void OnClearSearchClick(object? sender, RoutedEventArgs e) => Vm.ClearSearch();

    private async void OnClearLoadedDataClick(object? sender, RoutedEventArgs e)
    {
        var total = Vm.Storage.GetTotalPlayerCount();
        if (total == 0)
        {
            Vm.StatusMessage = "Kaldırılacak oyuncu kaydı yok.";
            return;
        }

        var confirm = new Window
        {
            Title = "Yüklenen Dosyayı Kaldır",
            Width = 420,
            Height = 165,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = this.Background
        };

        var result = false;
        var yesBtn = new Button { Content = "Evet, Kaldır", Padding = new Avalonia.Thickness(14, 6) };
        yesBtn.Classes.Add("danger");
        yesBtn.Click += (_, _) => { result = true; confirm.Close(); };
        var noBtn = new Button { Content = "Vazgeç", Padding = new Avalonia.Thickness(14, 6) };
        noBtn.Classes.Add("ghost");
        noBtn.Click += (_, _) => confirm.Close();

        confirm.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = $"Yüklü {total:N0} oyuncu (ve bağlı öneriler/kanıtlar) temizlensin mi?\nYeni bir CSV/XML dosyası yüklemek için idealdir.",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { noBtn, yesBtn }
                }
            }
        };

        await confirm.ShowDialog(this);
        if (result)
            Vm.RemoveLoadedPlayers();
    }

    private void OnOpenWikidataClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedPlayer is not null)
            OpenUrl($"{WikimediaService.WdHost}/wiki/Special:Search?search={Uri.EscapeDataString(Vm.SelectedPlayer.Name)}");
    }

    private void OnOpenTransfermarktClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedPlayer is not null)
            OpenUrl($"{TransfermarktService.DefaultHost}/schnellsuche/ergebnis/schnellsuche?query={Uri.EscapeDataString(Vm.SelectedPlayer.Name)}");
    }

    private async void OnQuickManageClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedPlayer is null)
        {
            Vm.StatusMessage = "Hızlı yönetim için tablodan bir oyuncu seçin.";
            return;
        }
        var dialog = new QuickManageWindow(Vm.Storage, Vm.SelectedPlayer);
        var saved = await dialog.ShowDialog<bool>(this);
        if (saved)
        {
            Vm.RefreshAll();
            Vm.StatusMessage = $"{Vm.SelectedPlayer?.Name} için onaylı işlem kuyruğa eklendi.";
        }
    }

    private void OnQuickApproveHintClick(object? sender, RoutedEventArgs e) => Vm.QuickApproveSelectedHint();

    private async void OnBatchApproveHintsClick(object? sender, RoutedEventArgs e)
    {
        var count = Vm.Players.Count(p => p.HasHeritageHint && !string.IsNullOrWhiteSpace(p.PrimaryHintCountry));
        if (count == 0)
        {
            Vm.StatusMessage = "Mevcut görünümde toplu onaylanacak olası köken adayı yok.";
            return;
        }

        var confirm = new Window
        {
            Title = "Adayları Toplu Onayla",
            Width = 440,
            Height = 175,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = this.Background
        };

        var result = false;
        var yesBtn = new Button { Content = "Evet, Toplu Onayla", Padding = new Avalonia.Thickness(14, 6) };
        yesBtn.Classes.Add("success");
        yesBtn.Click += (_, _) => { result = true; confirm.Close(); };
        var noBtn = new Button { Content = "Vazgeç", Padding = new Avalonia.Thickness(14, 6) };
        noBtn.Classes.Add("ghost");
        noBtn.Click += (_, _) => confirm.Close();

        confirm.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = $"Ekrandaki {count:N0} olası köken adayı tek tıkla onaylanıp FM26 kuyruğuna eklensin mi?\n(İşlem öncesi otomatik veritabanı yedeği alınır.)",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },
                new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { noBtn, yesBtn }
                }
            }
        };

        await confirm.ShowDialog(this);
        if (result)
            Vm.QuickApproveFilteredHints();
    }

    private async void OnAddEvidenceClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedPlayer is null)
        {
            Vm.StatusMessage = "Kanıt eklemek için tablodan bir oyuncu seçin.";
            return;
        }
        var dialog = new AddEvidenceWindow(Vm.Storage, Vm.SelectedPlayer);
        var saved = await dialog.ShowDialog<bool>(this);
        if (saved)
        {
            Vm.RefreshAll();
            Vm.StatusMessage = "Kanıt incelemeye eklendi.";
        }
    }

    private void OnApproveSelectedClick(object? sender, RoutedEventArgs e)
    {
        var ids = ReviewsGrid.SelectedItems.OfType<ReviewItem>().Select(r => r.Id).ToList();
        Vm.DecideReviews(ids, "Onaylandı");
    }

    private void OnApproveAllClick(object? sender, RoutedEventArgs e)
    {
        var ids = Vm.Reviews.Select(r => r.Id).ToList();
        Vm.DecideReviews(ids, "Onaylandı");
    }

    private void OnRejectSelectedClick(object? sender, RoutedEventArgs e)
    {
        var ids = ReviewsGrid.SelectedItems.OfType<ReviewItem>().Select(r => r.Id).ToList();
        Vm.DecideReviews(ids, "Reddedildi");
    }

    private void OnUndoClick(object? sender, RoutedEventArgs e) => Vm.UndoLastDecision();

    private void OnOpenSourceClick(object? sender, RoutedEventArgs e)
    {
        if (Vm.SelectedReview is not null && !string.IsNullOrEmpty(Vm.SelectedReview.Url))
            OpenUrl(Vm.SelectedReview.Url);
    }

    private async void OnSuggestTeamClick(object? sender, RoutedEventArgs e)
    {
        var review = Vm.SelectedReview;
        if (review is null)
        {
            Vm.StatusMessage = "Takım tercihi önermek için bir öneri satırı seçin.";
            return;
        }
        var player = Vm.Storage.GetPlayerByUid(review.Uid);
        if (player is null) return;

        var dialog = new AddEvidenceWindow(Vm.Storage, player, "Millî takım", review.Country, review.Url);
        var saved = await dialog.ShowDialog<bool>(this);
        if (saved)
        {
            Vm.RefreshAll();
            Vm.StatusMessage = $"{player.Name} için millî takım tercihi incelemeye eklendi.";
        }
    }

    private void OnMarkAppliedClick(object? sender, RoutedEventArgs e)
    {
        var ids = QueueGrid.SelectedItems.OfType<ApprovedAddition>().Select(a => a.ProposalId).ToList();
        if (ids.Count > 0)
            Vm.SetQueueApplied(ids, true);
    }

    private void OnMarkPendingClick(object? sender, RoutedEventArgs e)
    {
        var ids = QueueGrid.SelectedItems.OfType<ApprovedAddition>().Select(a => a.ProposalId).ToList();
        if (ids.Count > 0)
            Vm.SetQueueApplied(ids, false);
    }

    private void OnSaveToEditorDataClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var (path, count) = Fm26BridgeService.ExportToEditorDataFolder(Vm.Storage, gameVersion: Vm.SelectedGameVersion);
            Vm.RefreshQueueAndAudit();
            Vm.RefreshQueueBanner();
            Vm.StatusMessage = $"{count} onaylı işlem doğrudan FM26 'editor data' klasörüne kaydedildi: {path}";
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Editor Data kaydı başarısız: {ex.Message}";
        }
    }

    private void OnOpenEditorDataFolderClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var dir = Fm26BridgeService.DefaultEditorDataDir(Vm.SelectedGameVersion);
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo(dir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Klasör açılamadı: {ex.Message}";
        }
    }

    private void OnOpenPreGameEditorClick(object? sender, RoutedEventArgs e)
    {
        var exe = Fm26BridgeService.FindPreGameEditorExe(Vm.SelectedPlatform, Vm.SelectedGameVersion);
        if (exe is null)
        {
            Vm.StatusMessage = $"{Vm.SelectedPlatform} için FM26 Pre-Game Editor bulunamadı.";
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            Vm.StatusMessage = $"FM26 Pre-Game Editor başlatıldı: {exe}";
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Pre-Game Editor açılamadı: {ex.Message}";
        }
    }

    private void OnCheckLiveStatusClick(object? sender, RoutedEventArgs e)
    {
        Vm.RefreshLiveStatus();
        Vm.StatusMessage = Vm.LiveReadinessText;
    }

    private void OnCreateProfileTemplateClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            Vm.CreateProfileTemplate();
        }
        catch (Exception ex)
        {
            Vm.StatusMessage = $"Şablon oluşturulamadı: {ex.Message}";
        }
    }

    private void OnOpenCompanionClick(object? sender, RoutedEventArgs e)
    {
        var pending = Vm.ApprovedQueue.Where(a => !a.Applied).ToList();
        if (pending.Count == 0)
        {
            Vm.StatusMessage = "Uygulanmayı bekleyen onaylı kayıt yok.";
            return;
        }
        var win = new LiveCompanionWindow(Vm.Storage, pending, () => Vm.RefreshAll());
        win.Show(this);
    }
}
