using System.Windows;
using System.Windows.Controls;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class InventoryView : UserControl
{
    private readonly InventoryRepository _inv = new();
    private readonly ComputerRepository _computers = new();

    public InventoryView() { InitializeComponent(); _ = Load(); }

    private async Task Load()
    {
        var pcs = (await _computers.GetAll()).ToList();
        CmbPC.Items.Clear(); CmbPC.Items.Add("— Нет —");
        foreach (var c in pcs) CmbPC.Items.Add(c.Name);
        CmbPC.SelectedIndex = 0;

        var items = (await _inv.GetAll()).Select(i => new
        {
            i.Id, i.Name, i.Category, ComputerName = i.ComputerName ?? "—", i.SerialNumber,
            StatusName = i.Status switch { InventoryStatus.Ok => "Ок", InventoryStatus.Broken => "Сломан", InventoryStatus.Repair => "В ремонте", _ => "" }
        }).ToList();
        Grid.ItemsSource = items;
    }

    private async void BtnAdd_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtName.Text)) return;
        int? pcId = null;
        if (CmbPC.SelectedIndex > 0) { var pcs = (await _computers.GetAll()).ToList(); pcId = pcs.FirstOrDefault(c => c.Name == CmbPC.SelectedItem?.ToString())?.Id; }
        await _inv.Create(new InventoryItem { Name = TxtName.Text.Trim(), Category = (CmbCat.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Другое", ComputerId = pcId, SerialNumber = string.IsNullOrWhiteSpace(TxtSerial.Text) ? null : TxtSerial.Text.Trim(), Status = (InventoryStatus)CmbStatus.SelectedIndex, PurchaseDate = DateTime.Today });
        TxtName.Clear(); TxtSerial.Clear(); await Load();
    }

    private async void BtnDel_Click(object s, RoutedEventArgs e)
    {
        if (Grid.SelectedItem == null) return;
        var id = (int)Grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(Grid.SelectedItem)!;
        await _inv.Delete(id); await Load();
    }
}
