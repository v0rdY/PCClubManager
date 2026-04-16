using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class QuickBookWindow : Window
{
    private readonly UserRepository _users = new();
    private readonly ZoneRepository _zones = new();
    private readonly ComputerRepository _computers = new();
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private User? _selected;
    private readonly Computer? _preselectPc;

    public QuickBookWindow(Computer? preselectPc = null)
    {
        InitializeComponent();
        _preselectPc = preselectPc;
        _debounce.Tick += async (_, _) => { _debounce.Stop(); await RunSearch(); };
        Loaded += QuickBookWindow_Loaded;
    }

    private async void QuickBookWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            var zones = (await _zones.GetAll()).ToList();
            CmbZone.ItemsSource = zones;

            if (_preselectPc != null)
            {
                var z = zones.FirstOrDefault(x => x.Id == _preselectPc.ZoneId);
                if (z != null)
                {
                    CmbZone.SelectedItem = z;
                    await LoadComputersForZoneAsync(z);
                    var match = CmbComputer.Items.OfType<Computer>().FirstOrDefault(c => c.Id == _preselectPc.Id);
                    if (match != null) CmbComputer.SelectedItem = match;
                }
                else if (zones.Count > 0) CmbZone.SelectedIndex = 0;
            }
            else if (CmbZone.Items.Count > 0) CmbZone.SelectedIndex = 0;

            LstClients.ItemsSource = (await _users.GetClients()).Take(30).ToList();
            TxtClient.Focus();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void TxtClient_TextChanged(object sender, TextChangedEventArgs e)
    {
        _debounce.Stop();
        _debounce.Start();
    }

    private async Task RunSearch()
    {
        var q = TxtClient.Text.Trim();
        try
        {
            LstClients.ItemsSource = q.Length < 1
                ? (await _users.GetClients()).Take(30).ToList()
                : (await _users.SearchClients(q)).Take(30).ToList();
        }
        catch
        {
            LstClients.ItemsSource = null;
        }
    }

    private void LstClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstClients.SelectedItem is User u)
        {
            _selected = u;
            LblSelectedClient.Text = $"Выбран: {u.FullName}";
            LblSelectedClient.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary");
        }
    }

    private async Task LoadComputersForZoneAsync(Zone z)
    {
        var list = (await _computers.GetFreeByZone(z.Id)).ToList();
        CmbComputer.ItemsSource = list;
        if (list.Count > 0) CmbComputer.SelectedIndex = 0;
    }

    private async void CmbZone_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CmbZone.SelectedItem is not Zone z)
        {
            CmbComputer.ItemsSource = null;
            return;
        }

        try
        {
            await LoadComputersForZoneAsync(z);
        }
        catch
        {
            CmbComputer.ItemsSource = null;
        }
    }

    private async void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null)
        {
            MessageBox.Show("Выберите клиента", "Бронирование", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CmbComputer.SelectedItem is not Computer pc)
        {
            MessageBox.Show("Выберите свободный ПК", "Бронирование", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtHours.Text, out var hours) || hours <= 0)
        {
            MessageBox.Show("Укажите количество часов (целое число > 0)", "Бронирование",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _computers.UpdateStatus(pc.Id, ComputerStatus.Reserved);
            MessageBox.Show($"{pc.Name} забронирован для {_selected.FullName} на {hours} ч.",
                "Бронирование", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
