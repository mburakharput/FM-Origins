using Avalonia.Controls;
using Avalonia.Interactivity;
using FMKokenEditoru.Models;
using FMKokenEditoru.Services;

namespace FMKokenEditoru.Views;

public partial class AddEvidenceWindow : Window
{
    private readonly StorageService _storage = null!;
    private readonly PlayerRecord _player = null!;

    public AddEvidenceWindow() => InitializeComponent();

    public AddEvidenceWindow(StorageService storage, PlayerRecord player, string initialKind = "Aile kökeni", string initialCountry = "", string initialUrl = "")
    {
        InitializeComponent();
        _storage = storage;
        _player = player;

        PlayerHeader.Text = $"{player.Name}  ·  FM UID {player.Uid}";
        KindBox.ItemsSource = StorageService.Kinds;
        KindBox.SelectedItem = StorageService.Kinds.Contains(initialKind) ? initialKind : StorageService.Kinds[0];
        CountryBox.Text = initialCountry;
        UrlBox.Text = initialUrl;
    }

    private void OnCancelClick(object? sender, RoutedEventArgs e) => Close(false);

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var kind = KindBox.SelectedItem as string ?? "Aile kökeni";
            var added = _storage.AddEvidence(
                _player.Uid,
                kind,
                CountryBox.Text ?? "",
                UrlBox.Text ?? "",
                NoteBox.Text ?? "");
            Close(added > 0);
        }
        catch (Exception ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.IsVisible = true;
        }
    }
}
