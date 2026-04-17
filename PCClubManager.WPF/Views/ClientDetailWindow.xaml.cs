using System.Windows;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class ClientDetailWindow : Window
{
    private readonly UserRepository _users = new();
    private readonly TransactionRepository _tx = new();
    private readonly int _userId;

    public ClientDetailWindow(int userId)
    {
        _userId = userId;
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var u = await _users.GetById(_userId);
            if (u == null)
            {
                MessageBox.Show("Клиент не найден.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                Close();
                return;
            }

            TxtName.Text = u.FullName;
            TxtLogin.Text = $"Логин: {u.Username}";
            TxtPhone.Text = string.IsNullOrWhiteSpace(u.Phone) ? "Телефон не указан" : $"Телефон: {u.Phone}";
            TxtBalance.Text = $"Баланс: {u.Balance:N0} ₽";
            TxtMeta.Text = $"Регистрация: {u.CreatedAt:dd.MM.yyyy}  ·  {(u.IsActive ? "Активен" : "Неактивен")}";

            var hist = (await _tx.GetByUser(u.Id)).Select(t => new
            {
                t.CreatedAt,
                TypeName = t.Type switch
                {
                    TransactionType.Deposit => "Пополнение",
                    TransactionType.SessionPayment => "Сессия",
                    TransactionType.Purchase => "Покупка",
                    _ => ""
                },
                t.Amount,
                MethodName = t.PaymentMethod switch
                {
                    PaymentMethod.Cash => "Наличные",
                    PaymentMethod.Card => "Карта",
                    PaymentMethod.SBP => "СБП",
                    _ => ""
                },
                t.Description
            }).ToList();

            GridTx.ItemsSource = hist;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnDeposit_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new QuickDepositWindow(_userId) { Owner = this };
        if (dlg.ShowDialog() == true)
            await LoadAsync();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
}
