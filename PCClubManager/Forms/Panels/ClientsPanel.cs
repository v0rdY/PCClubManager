using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;
using PCClubManager.Services;

namespace PCClubManager.Forms.Panels;

public class ClientsPanel : UserControl
{
    private readonly UserRepository _users = new();
    private readonly BalanceService _balanceService = new();
    private readonly TransactionRepository _transactions = new();

    private DataGridView _gridClients = null!;
    private DataGridView _gridHistory = null!;
    private TextBox _txtSearch = null!;
    private TextBox _txtAmount = null!;
    private ComboBox _cmbMethod = null!;
    private Label _lblSelected = null!;
    private User? _selectedClient;

    private TextBox _txtNewLogin = null!;
    private TextBox _txtNewPassword = null!;
    private TextBox _txtNewName = null!;
    private TextBox _txtNewPhone = null!;

    public ClientsPanel()
    {
        InitializeComponent();
        _ = LoadClients();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BackColor = UIHelper.BackDark,
            SplitterDistance = 580,
            SplitterWidth = 6
        };

        // LEFT
        var left = new Panel { Dock = DockStyle.Fill, BackColor = UIHelper.BackDark };

        var lblTitle = UIHelper.CreateLabel("Клиенты", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var searchRow = UIHelper.CreateToolbar();
        searchRow.Controls.Add(UIHelper.CreateLabel("Поиск (логин / посл. 4 цифры тел.):"));
        _txtSearch = UIHelper.CreateTextBox(220);
        _txtSearch.TextChanged += async (_, _) => await SearchClients();
        searchRow.Controls.Add(_txtSearch);

        _gridClients = UIHelper.CreateGrid();
        _gridClients.Dock = DockStyle.Fill;
        _gridClients.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Username", HeaderText = "Логин", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "FullName", HeaderText = "Имя", Width = 130 },
            new DataGridViewTextBoxColumn { Name = "Phone", HeaderText = "Телефон", Width = 110 },
            new DataGridViewTextBoxColumn { Name = "Balance", HeaderText = "Баланс", Width = 80 }
        );
        _gridClients.SelectionChanged += GridClients_SelectionChanged;

        var depositCard = new Panel { Dock = DockStyle.Bottom, Height = 80, BackColor = UIHelper.BackCard, Padding = new Padding(10) };
        _lblSelected = UIHelper.CreateLabel("Выберите клиента");
        _lblSelected.ForeColor = UIHelper.TextSecondary;
        _lblSelected.Dock = DockStyle.Top;

        var depositRow = UIHelper.CreateToolbar();
        depositRow.Dock = DockStyle.Fill;
        depositRow.Controls.Add(UIHelper.CreateLabel("Сумма:"));
        _txtAmount = UIHelper.CreateTextBox(100);
        depositRow.Controls.Add(_txtAmount);
        depositRow.Controls.Add(UIHelper.CreateLabel("Способ:"));
        _cmbMethod = UIHelper.CreateComboBox(120);
        _cmbMethod.Items.AddRange(new object[] { "Наличные", "Карта", "СБП (онлайн)" });
        _cmbMethod.SelectedIndex = 0;
        depositRow.Controls.Add(_cmbMethod);
        var btnDeposit = UIHelper.CreateButton("Пополнить", UIHelper.Success, 110);
        btnDeposit.Click += BtnDeposit_Click;
        depositRow.Controls.Add(btnDeposit);

        depositCard.Controls.Add(depositRow);
        depositCard.Controls.Add(_lblSelected);

        var regCard = new Panel { Dock = DockStyle.Bottom, Height = 75, BackColor = UIHelper.BackCard, Padding = new Padding(10), Margin = new Padding(0, 4, 0, 0) };
        var regTitle = UIHelper.CreateLabel("Регистрация клиента", UIHelper.FontSmall);
        regTitle.ForeColor = UIHelper.TextSecondary;
        regTitle.Dock = DockStyle.Top;

        var regRow = UIHelper.CreateToolbar();
        regRow.Dock = DockStyle.Fill;
        _txtNewLogin = UIHelper.CreateTextBox(95); _txtNewLogin.PlaceholderText = "Логин";
        _txtNewPassword = UIHelper.CreateTextBox(95); _txtNewPassword.PlaceholderText = "Пароль";
        _txtNewName = UIHelper.CreateTextBox(110); _txtNewName.PlaceholderText = "Имя";
        _txtNewPhone = UIHelper.CreateTextBox(100); _txtNewPhone.PlaceholderText = "Телефон";
        var btnReg = UIHelper.CreateButton("Создать", UIHelper.Accent, 90);
        btnReg.Click += BtnRegister_Click;
        regRow.Controls.AddRange([_txtNewLogin, _txtNewPassword, _txtNewName, _txtNewPhone, btnReg]);

        regCard.Controls.Add(regRow);
        regCard.Controls.Add(regTitle);

        left.Controls.Add(_gridClients);
        left.Controls.Add(depositCard);
        left.Controls.Add(regCard);
        left.Controls.Add(searchRow);
        left.Controls.Add(lblTitle);

        // RIGHT
        var right = new Panel { Dock = DockStyle.Fill, BackColor = UIHelper.BackDark };
        var lblHist = UIHelper.CreateLabel("История операций", UIHelper.FontSubtitle);
        lblHist.Dock = DockStyle.Top;
        lblHist.Padding = new Padding(4, 4, 0, 6);

        _gridHistory = UIHelper.CreateGrid();
        _gridHistory.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Date", HeaderText = "Дата", Width = 110 },
            new DataGridViewTextBoxColumn { Name = "Type", HeaderText = "Тип", Width = 80 },
            new DataGridViewTextBoxColumn { Name = "Amount", HeaderText = "Сумма", Width = 70 },
            new DataGridViewTextBoxColumn { Name = "Method", HeaderText = "Способ", Width = 80 },
            new DataGridViewTextBoxColumn { Name = "Desc", HeaderText = "Описание", Width = 150 }
        );

        right.Controls.Add(_gridHistory);
        right.Controls.Add(lblHist);

        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(right);
        Controls.Add(split);
    }

    private async Task LoadClients() => FillClientGrid(await _users.GetClients());

    private async Task SearchClients()
    {
        var q = _txtSearch.Text.Trim();
        FillClientGrid(q.Length >= 2 ? await _users.SearchClients(q) : await _users.GetClients());
    }

    private void FillClientGrid(IEnumerable<User> clients)
    {
        _gridClients.Rows.Clear();
        foreach (var c in clients)
            _gridClients.Rows.Add(c.Id, c.Username, c.FullName, c.Phone, $"{c.Balance:N0}₽");
    }

    private async void GridClients_SelectionChanged(object? sender, EventArgs e)
    {
        if (_gridClients.SelectedRows.Count == 0) return;
        var id = (int)_gridClients.SelectedRows[0].Cells["Id"].Value;
        _selectedClient = await _users.GetById(id);
        if (_selectedClient != null)
        {
            _lblSelected.Text = $"{_selectedClient.FullName}  |  Баланс: {_selectedClient.Balance:N0}₽";
            _lblSelected.ForeColor = UIHelper.Success;
            await LoadHistory(_selectedClient.Id);
        }
    }

    private async Task LoadHistory(int userId)
    {
        var history = await _transactions.GetByUser(userId);
        _gridHistory.Rows.Clear();
        foreach (var t in history)
        {
            string type = t.Type switch { TransactionType.Deposit => "Пополнение", TransactionType.SessionPayment => "Сессия", TransactionType.Purchase => "Покупка", _ => "" };
            string method = t.PaymentMethod switch { PaymentMethod.Cash => "Наличные", PaymentMethod.Card => "Карта", PaymentMethod.SBP => "СБП", _ => "" };
            _gridHistory.Rows.Add(t.CreatedAt.ToString("dd.MM.yy HH:mm"), type, $"{t.Amount:N0}₽", method, t.Description ?? "");
        }
    }

    private async void BtnDeposit_Click(object? sender, EventArgs e)
    {
        if (_selectedClient == null) { UIHelper.ShowError("Выберите клиента"); return; }
        if (!decimal.TryParse(_txtAmount.Text, out var amount) || amount <= 0) { UIHelper.ShowError("Введите корректную сумму"); return; }
        var method = _cmbMethod.SelectedIndex switch { 0 => PaymentMethod.Cash, 1 => PaymentMethod.Card, 2 => PaymentMethod.SBP, _ => PaymentMethod.Cash };
        try
        {
            await _balanceService.Deposit(_selectedClient.Id, amount, method);
            UIHelper.ShowSuccess($"Пополнено на {amount:N0}₽");
            _txtAmount.Clear();
            _selectedClient = await _users.GetById(_selectedClient.Id);
            _lblSelected.Text = $"{_selectedClient!.FullName}  |  Баланс: {_selectedClient.Balance:N0}₽";
            await SearchClients(); await LoadHistory(_selectedClient.Id);
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnRegister_Click(object? sender, EventArgs e)
    {
        var login = _txtNewLogin.Text.Trim();
        var pass = _txtNewPassword.Text;
        var name = _txtNewName.Text.Trim();
        var phone = _txtNewPhone.Text.Trim();
        if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(name)) { UIHelper.ShowError("Заполните логин, пароль и имя"); return; }
        try
        {
            await _users.Create(new User { Username = login, PasswordHash = BCrypt.Net.BCrypt.HashPassword(pass), Role = UserRole.Client, FullName = name, Phone = phone });
            UIHelper.ShowSuccess($"Клиент {login} создан");
            _txtNewLogin.Clear(); _txtNewPassword.Clear(); _txtNewName.Clear(); _txtNewPhone.Clear();
            await LoadClients();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }
}
