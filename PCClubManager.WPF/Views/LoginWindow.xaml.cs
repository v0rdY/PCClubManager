using System.Windows;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class LoginWindow : Window
{
    private readonly AuthService _auth = new();

    public LoginWindow()
    {
        InitializeComponent();
        TxtUsername.Focus();
    }

    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        LblError.Text = "";
        BtnLogin.IsEnabled = false;
        BtnLogin.Content = "Вход...";

        try
        {
            var user = await _auth.Login(TxtUsername.Text.Trim(), TxtPassword.Password);
            if (user == null)
            {
                LblError.Text = "Неверный логин или пароль";
                return;
            }

            var main = new MainWindow();
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            LblError.Text = ex.Message;
        }
        finally
        {
            BtnLogin.IsEnabled = true;
            BtnLogin.Content = "Войти";
        }
    }
}
