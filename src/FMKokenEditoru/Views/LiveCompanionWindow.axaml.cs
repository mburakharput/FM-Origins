using Avalonia.Controls;
using Avalonia.Interactivity;
using FMKokenEditoru.Models;
using FMKokenEditoru.Services;

namespace FMKokenEditoru.Views;

public partial class LiveCompanionWindow : Window
{
    private readonly StorageService _storage = null!;
    private readonly LiveApplyService _liveBridge = new();
    private readonly List<ApprovedAddition> _items = [];
    private readonly Action _onUpdated = () => { };
    private int _index;

    public LiveCompanionWindow() => InitializeComponent();

    public LiveCompanionWindow(StorageService storage, List<ApprovedAddition> items, Action onUpdated)
    {
        InitializeComponent();
        _storage = storage;
        _items = items;
        _onUpdated = onUpdated;

        TargetEditorBox.ItemsSource = new[] { "FMU Editör", "Resmi In-Game Editor", "Manuel" };
        TargetEditorBox.SelectedIndex = 0;

        RefreshProcessStatus();
        UpdateGuide();
        Render();
    }

    private void RefreshProcessStatus()
    {
        var report = _liveBridge.CheckReadiness();
        ProcessStatusText.Text = report.IsProcessRunning
            ? $"● {report.ProcessInfo.StatusText}"
            : "○ FM26 kapalı — canlı uygulama için oyunu açın";
    }

    private void UpdateGuide()
    {
        GuideText.Text = (TargetEditorBox.SelectedItem as string) switch
        {
            "FMU Editör" => "FMU Editör'de UID ile oyuncuyu açın, ikinci uyruğu/millî takımı güncelleyip 'Uygulandı ✓' basın.",
            "Resmi In-Game Editor" => "Oyunda oyuncu profili → In-Game Editor → Vatandaşlık / Millî Takım bölümünden ekleyin.",
            _ => "UID veya oyuncu adını panoya kopyalayıp hedef editörde uygulayın."
        };
    }

    private void Render()
    {
        if (_items.Count == 0)
        {
            InfoText.Text = "Tüm onaylı işlemler tamamlandı!";
            return;
        }
        _index = Math.Clamp(_index, 0, _items.Count - 1);
        var cur = _items[_index];
        InfoText.Text =
            $"Kayıt {_index + 1} / {_items.Count}\n" +
            $"Oyuncu: {cur.Name}  (Doğum: {(string.IsNullOrEmpty(cur.Birth) ? "—" : cur.Birth)})\n" +
            $"FM UID: {cur.Uid}\n" +
            $"İşlem: {cur.Kind}  →  {cur.Country}\n" +
            $"Mevcut uyruklar: {cur.CurrentCountriesDisplay}";
    }

    private void ShowFeedback(string message)
    {
        FeedbackText.Text = message;
        FeedbackText.IsVisible = true;
    }

    private async Task CopyAsync(string text, string label)
    {
        if (Clipboard is not null)
        {
            await Clipboard.SetTextAsync(text);
            ShowFeedback($"Panoya kopyalandı ({label}): {text}");
        }
    }

    private async Task MaybeAutoCopyUidAsync()
    {
        if (AutoCopyCheck.IsChecked == true && _items.Count > 0)
            await CopyAsync(_items[_index].Uid, "FM UID");
    }

    private void OnRefreshStatusClick(object? sender, RoutedEventArgs e)
    {
        RefreshProcessStatus();
        ShowFeedback("FM26 süreç durumu yenilendi.");
    }

    private void OnTargetEditorChanged(object? sender, SelectionChangedEventArgs e) => UpdateGuide();

    private async void OnCopyUidClick(object? sender, RoutedEventArgs e)
    {
        if (_items.Count > 0) await CopyAsync(_items[_index].Uid, "FM UID");
    }

    private async void OnCopyCountryClick(object? sender, RoutedEventArgs e)
    {
        if (_items.Count > 0) await CopyAsync(_items[_index].Country, "Ülke");
    }

    private async void OnCopyNameClick(object? sender, RoutedEventArgs e)
    {
        if (_items.Count > 0) await CopyAsync(_items[_index].Name, "Ad");
    }

    private async void OnPrevClick(object? sender, RoutedEventArgs e)
    {
        if (_index > 0) _index--;
        Render();
        await MaybeAutoCopyUidAsync();
    }

    private async void OnNextClick(object? sender, RoutedEventArgs e)
    {
        if (_index < _items.Count - 1) _index++;
        Render();
        await MaybeAutoCopyUidAsync();
    }

    private async void OnMarkDoneClick(object? sender, RoutedEventArgs e)
    {
        if (_items.Count == 0) return;
        var cur = _items[_index];
        _items.RemoveAt(_index);
        _storage.MarkApplied([cur.ProposalId], true);
        _onUpdated();
        Render();
        await MaybeAutoCopyUidAsync();
    }

    private void OnDryRunClick(object? sender, RoutedEventArgs e)
    {
        if (_items.Count == 0)
        {
            ShowFeedback("Test edilecek onaylı kayıt yok.");
            return;
        }
        var cur = _items[_index];
        var res = _liveBridge.Apply(cur, dryRun: true);
        ShowFeedback(res.Message);
        RefreshProcessStatus();
    }
}
