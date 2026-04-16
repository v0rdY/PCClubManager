using PCClubManager.Helpers;
using PCClubManager.Services;

namespace PCClubManager.Forms;

public class LoginForm : Form
{
    private readonly AuthService _auth = new();
    private TextBox _txtUsername = null!;
    private TextBox _txtPassword = null!;
    private Button _btnLogin = null!;
    private Label _lblError = null!;

    public LoginForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "PC Club Manager — Вход";
        ClientSize = new Size(400, 360);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = UIHelper.BackDark;

        var card = new Panel
        {
            Location = new Point(10, 10),
            Size = new Size(380, 340),
            BackColor = UIHelper.BackPanel
        };
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(UIHelper.Border);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };

        int x = 40;
        int w = 300;

        var lblTitle = new Label
        {
            Text = "PC CLUB MANAGER",
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = UIHelper.Accent,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(x, 20),
            Size = new Size(w, 40)
        };

        var lblSub = new Label
        {
            Text = "Войдите в систему управления",
            Font = UIHelper.FontSmall,
            ForeColor = UIHelper.TextSecondary,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(x, 60),
            Size = new Size(w, 20)
        };

        var lblUser = new Label
        {
            Text = "Логин",
            Font = UIHelper.FontBody,
            ForeColor = UIHelper.TextPrimary,
            Location = new Point(x, 96),
            AutoSize = true
        };

        _txtUsername = new TextBox
        {
            Location = new Point(x, 122),
            Size = new Size(w, 30),
            BackColor = UIHelper.BackInput,
            ForeColor = UIHelper.TextPrimary,
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblPass = new Label
        {
            Text = "Пароль",
            Font = UIHelper.FontBody,
            ForeColor = UIHelper.TextPrimary,
            Location = new Point(x, 161),
            AutoSize = true
        };

        _txtPassword = new TextBox
        {
            Location = new Point(x, 187),
            Size = new Size(w, 30),
            BackColor = UIHelper.BackInput,
            ForeColor = UIHelper.TextPrimary,
            Font = new Font("Segoe UI", 11),
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = true
        };

        _btnLogin = UIHelper.CreateButton("Войти", UIHelper.Accent, w, 42);
        _btnLogin.Location = new Point(x, 240);
        _btnLogin.Click += BtnLogin_Click;

        _lblError = new Label
        {
            Text = "",
            ForeColor = UIHelper.Danger,
            Font = UIHelper.FontSmall,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(x, 292),
            Size = new Size(w, 30)
        };

        card.Controls.AddRange([lblTitle, lblSub, lblUser, _txtUsername, lblPass, _txtPassword, _btnLogin, _lblError]);
        Controls.Add(card);

        AcceptButton = _btnLogin;
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        _lblError.Text = "";
        _btnLogin.Enabled = false;
        _btnLogin.Text = "Вход...";

        try
        {
            var user = await _auth.Login(_txtUsername.Text.Trim(), _txtPassword.Text);
            if (user == null)
            {
                _lblError.Text = "Неверный логин или пароль";
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _lblError.Text = ex.Message;
        }
        finally
        {
            _btnLogin.Enabled = true;
            _btnLogin.Text = "Войти";
        }
    }
}
