using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class QuickDepositWindow : Window
{
    private readonly UserRepository _users = new();
    private readonly BalanceService _balance = new();
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly int? _preselectUserId;
    private User? _selected;

    public QuickDepositWindow() : this(null)
    {
    }

    /// <param name="preselectUserId">Если задан — клиент выбирается сразу (например, из карточки клиента).</param>
    public QuickDepositWindow(int? preselectUserId)
    {
        _preselectUserId = preselectUserId;
        InitializeComponent();
        _debounce.Tick += async (_, _) => { _debounce.Stop(); await RunSearch(); };
        Loaded += QuickDepositWindow_OnLoaded;
    }

    private async void QuickDepositWindow_OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= QuickDepositWindow_OnLoaded;
        await RunSearch();
        if (_preselectUserId is int pid)
            await PreselectUserAsync(pid);
        else
            TxtClient.Focus();

        if (_preselectUserId != null)
            TxtAmount.Focus();
    }

    private async Task PreselectUserAsync(int userId)
    {
        var u = await _users.GetById(userId);
        if (u == null)
            return;

        _selected = u;
        LblSelected.Text = $"Выбран: {u.FullName} (баланс {u.Balance:N0}₽)";
        LblSelected.Foreground = (Brush)FindResource("TextPrimary")!;
        TxtClient.Text = u.Username;
        await RunSearch();
        if (LstClients.ItemsSource is System.Collections.IEnumerable enumerable)
        {
            foreach (var o in enumerable)
            {
                if (o is User row && row.Id == userId)
                {
                    LstClients.SelectedItem = row;
                    break;
                }
            }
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
            if (q.Length < 1)
            {
                LstClients.ItemsSource = (await _users.GetClients()).Take(30).ToList();
            }
            else
            {
                LstClients.ItemsSource = (await _users.SearchClients(q)).Take(30).ToList();
            }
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
            LblSelected.Text = $"Выбран: {u.FullName} (баланс {u.Balance:N0}₽)";
            LblSelected.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary");
        }
    }

    private async void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null)
        {
            MessageBox.Show("Выберите клиента из списка", "Пополнить депозит", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!decimal.TryParse(TxtAmount.Text.Replace(',', '.'),
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var amt) || amt <= 0)
        {
            MessageBox.Show("Введите корректную сумму больше 0", "Пополнить депозит", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var method = CmbMethod.SelectedIndex switch
        {
            0 => PaymentMethod.Cash,
            1 => PaymentMethod.Card,
            2 => PaymentMethod.SBP,
            _ => PaymentMethod.Cash
        };

        try
        {
            await _balance.Deposit(_selected.Id, amt, method);
            MessageBox.Show($"Баланс клиента {_selected.FullName} пополнен на {amt:N0}₽",
                "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
