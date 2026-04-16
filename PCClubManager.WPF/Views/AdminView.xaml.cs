using System.Windows;
using System.Windows.Controls;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class AdminView : UserControl
{
    private readonly UserRepository _users = new();
    private readonly ZoneRepository _zones = new();
    private readonly ComputerRepository _computers = new();

    public AdminView() { InitializeComponent(); _ = LoadAll(); }

    private async Task LoadAll() { await LoadUsers(); await LoadZones(); await LoadComputers(); }

    private async Task LoadUsers()
    {
        var users = (await _users.GetAll()).Select(u => new
        {
            u.Id, u.Username, u.FullName, u.Phone, u.Balance,
            RoleName = u.Role switch { UserRole.Admin => "Админ", UserRole.Operator => "Оператор", _ => "Клиент" },
            ActiveText = u.IsActive ? "Да" : "Нет"
        }).ToList();
        GridUsers.ItemsSource = users;
    }

    private async Task LoadZones()
    {
        var zones = (await _zones.GetAll()).ToList();
        GridZones.ItemsSource = zones;
        CmbPCZone.ItemsSource = zones.ToList();
        CmbPCZone.DisplayMemberPath = "Name"; CmbPCZone.SelectedValuePath = "Id";
    }

    private async Task LoadComputers()
    {
        var pcs = (await _computers.GetAll()).Select(c => new
        {
            c.Id, c.Name, c.ZoneName, c.Specs,
            StatusName = c.Status switch { ComputerStatus.Free => "Свободен", ComputerStatus.Occupied => "Занят", ComputerStatus.Maintenance => "Обслуживание", _ => "Забронирован" }
        }).ToList();
        GridPCs.ItemsSource = pcs;
    }

    private async void BtnToggle_Click(object s, RoutedEventArgs e)
    {
        if (GridUsers.SelectedItem == null) return;
        var id = (int)GridUsers.SelectedItem.GetType().GetProperty("Id")!.GetValue(GridUsers.SelectedItem)!;
        var user = await _users.GetById(id); if (user == null) return;
        user.IsActive = !user.IsActive; await _users.Update(user); await LoadUsers();
    }

    private async void BtnRole_Click(object s, RoutedEventArgs e)
    {
        if (GridUsers.SelectedItem == null) return;
        var id = (int)GridUsers.SelectedItem.GetType().GetProperty("Id")!.GetValue(GridUsers.SelectedItem)!;
        var user = await _users.GetById(id); if (user == null) return;
        user.Role = user.Role switch { UserRole.Client => UserRole.Operator, UserRole.Operator => UserRole.Admin, _ => UserRole.Client };
        await _users.Update(user); await LoadUsers();
    }

    private async void BtnAddZone_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtZoneName.Text) || !decimal.TryParse(TxtZoneRate.Text, out var rate)) return;
        await _zones.Create(new Zone { Name = TxtZoneName.Text.Trim(), HourlyRate = rate, Color = TxtZoneColor.Text.Trim() });
        TxtZoneName.Clear(); TxtZoneRate.Clear(); await LoadZones();
    }

    private async void BtnAddPC_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtPCName.Text) || CmbPCZone.SelectedItem is not Zone z) return;
        await _computers.Create(new Computer { Name = TxtPCName.Text.Trim(), ZoneId = z.Id, Specs = TxtPCSpecs.Text.Trim(), Status = ComputerStatus.Free });
        TxtPCName.Clear(); TxtPCSpecs.Clear(); await LoadComputers();
    }

    private async void BtnDelPC_Click(object s, RoutedEventArgs e)
    {
        if (GridPCs.SelectedItem == null) return;
        var id = (int)GridPCs.SelectedItem.GetType().GetProperty("Id")!.GetValue(GridPCs.SelectedItem)!;
        try { await _computers.Delete(id); await LoadComputers(); }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
}
