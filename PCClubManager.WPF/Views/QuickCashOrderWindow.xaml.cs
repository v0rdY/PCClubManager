using System.Globalization;
using System.Windows;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class QuickCashOrderWindow : Window
{
    public enum OrderKind { Income, Expense }

    private readonly TransactionRepository _tx = new();
    private readonly OrderKind _kind;

    public QuickCashOrderWindow(OrderKind kind)
    {
        InitializeComponent();
        _kind = kind;

        if (_kind == OrderKind.Income)
        {
            Title = "Приходный ордер";
            LblTitle.Text = "Приходный ордер";
            BtnOk.Content = "Оприходовать";
        }
        else
        {
            Title = "Расходный ордер";
            LblTitle.Text = "Расходный ордер";
            BtnOk.Content = "Списать";
            BtnOk.Style = (Style)FindResource("DangerButton");
            LblHint.Text = "Операция будет записана со знаком «минус» в журнал транзакций за текущую смену.";
        }

        TxtAmount.Focus();
    }

    private async void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(TxtAmount.Text.Replace(',', '.'),
                NumberStyles.Number, CultureInfo.InvariantCulture, out var amt) || amt <= 0)
        {
            MessageBox.Show("Введите корректную сумму больше 0", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var description = TxtDescription.Text.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            MessageBox.Show("Укажите описание / основание", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var method = CmbMethod.SelectedIndex switch
        {
            0 => PaymentMethod.Cash,
            1 => PaymentMethod.Card,
            2 => PaymentMethod.SBP,
            _ => PaymentMethod.Cash
        };

        var admin = AppState.CurrentUser;
        if (admin == null)
        {
            MessageBox.Show("Нет активного пользователя сессии", Title, MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        double signed = _kind == OrderKind.Income ? (double)amt : -(double)amt;
        string prefix = _kind == OrderKind.Income ? "Приходный ордер" : "Расходный ордер";

        try
        {
            await _tx.Create(new Transaction
            {
                UserId = admin.Id,
                Amount = signed,
                Type = TransactionType.Deposit,
                PaymentMethod = method,
                Description = $"{prefix}: {description}",
                AdminId = admin.Id,
                ShiftId = AppState.CurrentShift?.Id
            });

            MessageBox.Show($"{prefix} на {amt:N0}₽ сохранён.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
