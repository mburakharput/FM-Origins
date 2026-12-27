using Avalonia.Controls;
using Avalonia.Interactivity;
using FMKokenEditoru.Models;
using FMKokenEditoru.Services;

namespace FMKokenEditoru.Views;

public partial class QuickManageWindow : Window
{
    private readonly StorageService _storage = null!;
    private readonly PlayerRecord _player = null!;

    public QuickManageWindow() => InitializeComponent();

    public QuickManageWindow(StorageService storage, PlayerRecord player)
    {
        InitializeComponent();
        _storage = storage;
        _player = player;

        PlayerHeader.Text = $"{player.Name}  ·  FM UID {player.Uid}";
        PlayerMeta.Text = $"Mevcut uyruklar: {player.NationsDisplay} · A takım: {player.TeamDisplay} · A maç: {player.CapsDisplay}\n{player.EligibilityDisplay}";

        var hints = HeritageDetector.Detect(player.Name, player.Nations);
        if (hints.Count > 0)
        {
            HintText.IsVisible = true;
            HintText.Text = "Otomatik köken tahmini: " + string.Join(", ", hints.Take(2).Select(h => $"{h.Country} ({h.Reason})"));
            CountryBox.Text = hints[0].Country;
            NoteBox.Text = hints[0].Reason;
        }
        else
        {
            NoteBox.Text = "Kullanıcı tarafından doğrudan eklenen ek uyruk / millî takım tercihi.";
        }

        AddTeamCheck.IsChecked = !player.Caps.HasValue || player.Caps.Value == 0;
        UrlBox.Text = $"{WikimediaService.WdHost}/wiki/Special:Search?search={Uri.EscapeDataString(player.Name)}";
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        var target = Countries.CanonicalCountry(CountryBox.Text);
        if (string.IsNullOrWhiteSpace(target))
        {
            ErrorText.Text = "Ülke adı gerekli.";
            ErrorText.IsVisible = true;
            return;
        }
        var addCit = AddCitizenshipCheck.IsChecked == true;
        var addTeam = AddTeamCheck.IsChecked == true;
        var returnRetired = ReturnFromRetirementCheck.IsChecked == true;
        if (!addCit && !addTeam && !returnRetired)
        {
            ErrorText.Text = "En az bir işlem seçin.";
            ErrorText.IsVisible = true;
            return;
        }

        try
        {
            if (addCit)
                _storage.QuickApprove(_player.Uid, "Vatandaşlık", target, UrlBox.Text ?? "", NoteBox.Text ?? "");
            if (addTeam)
                _storage.QuickApprove(_player.Uid, "Millî takım", target, WikimediaService.FifaUrl, $"{NoteBox.Text} (Millî takım tercihi)");
            if (returnRetired)
                _storage.QuickApprove(_player.Uid, "Millî takım dönüşü", target, WikimediaService.FifaUrl, $"{NoteBox.Text} (Millî takım emeklilikten dönüş / uygunluk)");
            Close(true);
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.IsVisible = true;
        }
    }
}
