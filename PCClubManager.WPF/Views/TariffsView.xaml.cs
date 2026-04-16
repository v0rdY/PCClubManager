using System.Windows;
using System.Windows.Controls;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class TariffsView : UserControl
{
    private readonly TariffRepository _tariffs = new();
    private readonly ZoneRepository _zones = new();

    public TariffsView() { InitializeComponent(); _ = Load(); }

    private async Task Load()
    {
        CmbZone.ItemsSource = (await _zones.GetAll()).ToList();
        CmbZone.DisplayMemberPath = "Name"; CmbZone.SelectedValuePath = "Id";
        Grid.ItemsSource = (await _tariffs.GetAll()).ToList();
    }

    private async void BtnAdd_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text) || !decimal.TryParse(TxtPrice.Text, out var price) || CmbZone.SelectedItem is not Zone z) return;
        int? pkgH = int.TryParse(TxtPkgH.Text, out var h) ? h : null;
        decimal? pkgP = decimal.TryParse(TxtPkgP.Text, out var p) ? p : null;
        await _tariffs.Create(new Tariff { Name = TxtName.Text.Trim(), ZoneId = z.Id, PricePerHour = price, IsNight = ChkNight.IsChecked == true, NightStart = ChkNight.IsChecked == true ? "23:00" : null, NightEnd = ChkNight.IsChecked == true ? "08:00" : null, PackageHours = pkgH, PackagePrice = pkgP });
        TxtName.Clear(); TxtPrice.Clear(); TxtPkgH.Clear(); TxtPkgP.Clear();
        await Load();
    }

    private async void BtnDel_Click(object s, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not Tariff t) return;
        await _tariffs.Delete(t.Id);
        await Load();
    }
}
