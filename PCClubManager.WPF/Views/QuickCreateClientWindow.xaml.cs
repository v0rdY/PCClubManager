using System.Globalization;
using System.Windows;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Helpers;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Views;

public partial class QuickCreateClientWindow : Window
{
    private readonly UserRepository _users = new();

    public QuickCreateClientWindow()
    {
        InitializeComponent();
        TxtLogin.Focus();
    }

    private async void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        var login = TxtLogin.Text.Trim();
        var password = TxtPassword.Password;
        var fullName = TxtFullName.Text.Trim();
        var phone = PhoneMaskHelper.ToStorage(TxtPhone.Text);

        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName))
        {
            MessageBox.Show("Заполните логин, пароль и ФИО", "Создать клиента",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        decimal balance = 0;
        if (!string.IsNullOrWhiteSpace(TxtBalance.Text))
        {
            if (!decimal.TryParse(TxtBalance.Text.Replace(',', '.'),
                    NumberStyles.Number, CultureInfo.InvariantCulture, out balance) || balance < 0)
            {
                MessageBox.Show("Некорректный стартовый баланс", "Создать клиента",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        try
        {
            var existing = await _users.GetByUsername(login);
            if (existing != null)
            {
                MessageBox.Show("Логин уже занят", "Создать клиента",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await _users.Create(new User
            {
                Username = login,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Client,
                FullName = fullName,
                Phone = phone,
                Balance = balance
            });

            MessageBox.Show($"Клиент «{fullName}» создан", "Готово",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
