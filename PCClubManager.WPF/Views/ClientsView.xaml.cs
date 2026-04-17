using System.Windows;
using System.Windows.Controls;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Helpers;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class ClientsView : UserControl
{
    private readonly UserRepository _users = new();
    private readonly BalanceService _balance = new();
    private readonly TransactionRepository _tx = new();

    private List<ClientListRow> _all = new();
    private User? _sel;

    public ClientsView()
    {
        InitializeComponent();
        TabGroups.Content = "Группы 0";
    }

    private async void ClientsView_OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(AppState.PendingClientSearchQuery))
        {
            TxtTableSearch.Text = AppState.PendingClientSearchQuery;
            AppState.PendingClientSearchQuery = null;
        }

        if (AppState.OpenClientCreatePanel)
        {
            AppState.OpenClientCreatePanel = false;
            PnlRegister.Visibility = Visibility.Visible;
        }

        UpdateSearchHint();
        await ReloadGridAsync();
    }

    private static string DigitsOnly(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return new string(s.Where(char.IsDigit).ToArray());
    }

    private async Task ReloadGridAsync()
    {
        try
        {
            var users = (await _users.GetClients()).ToList();
            var visits = await _users.GetLastClientVisitsAsync();
            var list = users.Select(u => ClientListRow.FromUser(u, visits.TryGetValue(u.Id, out var lv) ? lv : null)).ToList();

            await Dispatcher.InvokeAsync(() =>
            {
                _all = list;
                TabClients.Content = $"Клиенты {_all.Count}";
                ApplyFilter();
            });
        }
        catch (Exception ex)
        {
            await Dispatcher.InvokeAsync(() =>
                MessageBox.Show($"Не удалось загрузить клиентов:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error));
        }
    }

    private void ApplyFilter()
    {
        var q = TxtTableSearch.Text.Trim();
        IEnumerable<ClientListRow> rows = _all;

        if (q.Length > 0)
        {
            var qd = DigitsOnly(q);
            rows = _all.Where(r =>
            {
                if (r.Username.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
                if (!string.IsNullOrEmpty(r.Phone) && r.Phone.Contains(q, StringComparison.OrdinalIgnoreCase)) return true;
                if (qd.Length == 4 && q.All(char.IsDigit))
                {
                    var phoneD = DigitsOnly(r.Phone);
                    if (phoneD.Length >= 4 && phoneD.EndsWith(qd, StringComparison.Ordinal)) return true;
                }

                return false;
            });
        }

        GridClients.ItemsSource = rows.ToList();
    }

    private void TxtTableSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateSearchHint();
        ApplyFilter();
    }

    private void UpdateSearchHint() =>
        TblSearchHint.Visibility = string.IsNullOrEmpty(TxtTableSearch.Text) ? Visibility.Visible : Visibility.Collapsed;

    private void TabClients_OnChecked(object sender, RoutedEventArgs e)
    {
        if (TabClients.IsChecked != true) return;
        // Checked срабатывает во время InitializeComponent(), когда вкладки в Row 0, а таблица/панель — в Row 1 и ещё null.
        if (GridClients is null || PnlGroupsEmpty is null) return;
        GridClients.Visibility = Visibility.Visible;
        PnlGroupsEmpty.Visibility = Visibility.Collapsed;
    }

    private void TabGroups_OnChecked(object sender, RoutedEventArgs e)
    {
        if (TabGroups.IsChecked != true) return;
        if (GridClients is null || PnlGroupsEmpty is null) return;
        GridClients.Visibility = Visibility.Collapsed;
        PnlGroupsEmpty.Visibility = Visibility.Visible;
    }

    private async void GridClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        try
        {
            if (GridClients.SelectedItem is not ClientListRow row) return;
            _sel = await _users.GetById(row.Id);
            if (_sel != null)
            {
                LblSelected.Text = $"{_sel.FullName}  |  Баланс: {_sel.Balance:N0}₽";
                await LoadHistory(_sel.Id);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Клиенты", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task LoadHistory(int userId)
    {
        try
        {
            var hist = (await _tx.GetByUser(userId)).Select(t => new
            {
                t.CreatedAt,
                TypeName = t.Type switch { TransactionType.Deposit => "Пополнение", TransactionType.SessionPayment => "Сессия", TransactionType.Purchase => "Покупка", _ => "" },
                t.Amount,
                MethodName = t.PaymentMethod switch { PaymentMethod.Cash => "Наличные", PaymentMethod.Card => "Карта", PaymentMethod.SBP => "СБП", _ => "" },
                t.Description
            }).ToList();
            await Dispatcher.InvokeAsync(() => GridHistory.ItemsSource = hist);
        }
        catch
        {
            await Dispatcher.InvokeAsync(() => GridHistory.ItemsSource = null);
        }
    }

    private async void BtnDeposit_Click(object sender, RoutedEventArgs e)
    {
        if (_sel == null)
        {
            MessageBox.Show("Выберите клиента в таблице");
            return;
        }

        if (!decimal.TryParse(TxtAmount.Text, out var amt) || amt <= 0)
        {
            MessageBox.Show("Некорректная сумма");
            return;
        }

        var m = CmbMethod.SelectedIndex switch { 0 => PaymentMethod.Cash, 1 => PaymentMethod.Card, 2 => PaymentMethod.SBP, _ => PaymentMethod.Cash };
        try
        {
            await _balance.Deposit(_sel.Id, amt, m);
            MessageBox.Show($"Пополнено на {amt:N0}₽");
            TxtAmount.Clear();
            _sel = await _users.GetById(_sel.Id);
            LblSelected.Text = $"{_sel!.FullName}  |  Баланс: {_sel.Balance:N0}₽";
            await ReloadGridAsync();
            if (_sel != null) await LoadHistory(_sel.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void BtnRegister_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(TxtNewLogin.Text) || string.IsNullOrEmpty(TxtNewPass.Password) || string.IsNullOrEmpty(TxtNewName.Text))
        {
            MessageBox.Show("Заполните логин, пароль и имя");
            return;
        }

        try
        {
            await _users.Create(new User
            {
                Username = TxtNewLogin.Text.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(TxtNewPass.Password),
                Role = UserRole.Client,
                FullName = TxtNewName.Text.Trim(),
                Phone = PhoneMaskHelper.ToStorage(TxtNewPhone.Text)
            });
            TxtNewLogin.Clear();
            TxtNewPass.Clear();
            TxtNewName.Clear();
            TxtNewPhone.Clear();
            PnlRegister.Visibility = Visibility.Collapsed;
            await ReloadGridAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private void BtnShowCreate_Click(object sender, RoutedEventArgs e)
    {
        PnlRegister.Visibility = Visibility.Visible;
        TabClients.IsChecked = true;
    }

    private void BtnHideCreate_Click(object sender, RoutedEventArgs e) => PnlRegister.Visibility = Visibility.Collapsed;
}
