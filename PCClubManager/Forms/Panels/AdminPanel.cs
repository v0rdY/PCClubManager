using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;

namespace PCClubManager.Forms.Panels;

public class AdminPanel : UserControl
{
    private readonly UserRepository _users = new();
    private readonly ZoneRepository _zones = new();
    private readonly ComputerRepository _computers = new();

    private TabControl _tabs = null!;
    private DataGridView _gridUsers = null!;
    private DataGridView _gridZones = null!;
    private DataGridView _gridPCs = null!;

    private TextBox _txtZoneName = null!;
    private TextBox _txtZoneRate = null!;
    private TextBox _txtZoneColor = null!;
    private TextBox _txtPCName = null!;
    private ComboBox _cmbPCZone = null!;
    private TextBox _txtPCSpecs = null!;

    public AdminPanel()
    {
        InitializeComponent();
        _ = LoadAll();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Управление", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        _tabs = new TabControl { Dock = DockStyle.Fill, Font = UIHelper.FontBody };
        _tabs.TabPages.Add(CreateUsersTab());
        _tabs.TabPages.Add(CreateZonesTab());
        _tabs.TabPages.Add(CreateComputersTab());

        Controls.Add(_tabs);
        Controls.Add(lblTitle);
    }

    private TabPage CreateUsersTab()
    {
        var tab = new TabPage("Пользователи") { BackColor = UIHelper.BackDark };

        var btnRow = UIHelper.CreateToolbar();
        var btnToggle = UIHelper.CreateButton("Вкл/Выкл", UIHelper.Warning, 110);
        btnToggle.Click += BtnToggleUser_Click;
        var btnRole = UIHelper.CreateButton("Сменить роль", UIHelper.Accent, 130);
        btnRole.Click += BtnSetRole_Click;
        btnRow.Controls.AddRange([btnToggle, btnRole]);

        _gridUsers = UIHelper.CreateGrid();
        _gridUsers.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Username", HeaderText = "Логин", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "FullName", HeaderText = "Имя", Width = 140 },
            new DataGridViewTextBoxColumn { Name = "Role", HeaderText = "Роль", Width = 85 },
            new DataGridViewTextBoxColumn { Name = "Phone", HeaderText = "Телефон", Width = 110 },
            new DataGridViewTextBoxColumn { Name = "Balance", HeaderText = "Баланс", Width = 75 },
            new DataGridViewTextBoxColumn { Name = "Active", HeaderText = "Активен", Width = 65 },
            new DataGridViewTextBoxColumn { Name = "Created", HeaderText = "Создан", Width = 85 }
        );

        tab.Controls.Add(_gridUsers);
        tab.Controls.Add(btnRow);
        return tab;
    }

    private TabPage CreateZonesTab()
    {
        var tab = new TabPage("Зоны") { BackColor = UIHelper.BackDark };

        var addRow = UIHelper.CreateToolbar();
        _txtZoneName = UIHelper.CreateTextBox(140); _txtZoneName.PlaceholderText = "Название";
        _txtZoneRate = UIHelper.CreateTextBox(70); _txtZoneRate.PlaceholderText = "₽/час";
        _txtZoneColor = UIHelper.CreateTextBox(80); _txtZoneColor.Text = "#3498db"; _txtZoneColor.PlaceholderText = "#hex";
        var btnAdd = UIHelper.CreateButton("Добавить", UIHelper.Success, 100);
        btnAdd.Click += BtnAddZone_Click;
        addRow.Controls.AddRange([_txtZoneName, _txtZoneRate, _txtZoneColor, btnAdd]);

        _gridZones = UIHelper.CreateGrid();
        _gridZones.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 140 },
            new DataGridViewTextBoxColumn { Name = "Desc", HeaderText = "Описание", Width = 200 },
            new DataGridViewTextBoxColumn { Name = "Rate", HeaderText = "₽/час", Width = 75 },
            new DataGridViewTextBoxColumn { Name = "Color", HeaderText = "Цвет", Width = 80 }
        );

        tab.Controls.Add(_gridZones);
        tab.Controls.Add(addRow);
        return tab;
    }

    private TabPage CreateComputersTab()
    {
        var tab = new TabPage("Компьютеры") { BackColor = UIHelper.BackDark };

        var addRow = UIHelper.CreateToolbar();
        _txtPCName = UIHelper.CreateTextBox(110); _txtPCName.PlaceholderText = "Имя ПК";
        _cmbPCZone = UIHelper.CreateComboBox(120);
        _txtPCSpecs = UIHelper.CreateTextBox(200); _txtPCSpecs.PlaceholderText = "Характеристики";
        var btnAdd = UIHelper.CreateButton("Добавить", UIHelper.Success, 100);
        btnAdd.Click += BtnAddPC_Click;
        var btnDel = UIHelper.CreateButton("Удалить", UIHelper.Danger, 90);
        btnDel.Click += BtnDeletePC_Click;
        addRow.Controls.AddRange([_txtPCName, _cmbPCZone, _txtPCSpecs, btnAdd, btnDel]);

        _gridPCs = UIHelper.CreateGrid();
        _gridPCs.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Имя", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "Zone", HeaderText = "Зона", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Статус", Width = 95 },
            new DataGridViewTextBoxColumn { Name = "Specs", HeaderText = "Характеристики", Width = 240 },
            new DataGridViewTextBoxColumn { Name = "IP", HeaderText = "IP", Width = 100 }
        );

        tab.Controls.Add(_gridPCs);
        tab.Controls.Add(addRow);
        return tab;
    }

    private async Task LoadAll() { await LoadUsers(); await LoadZones(); await LoadComputers(); }

    private async Task LoadUsers()
    {
        try
        {
            var users = await _users.GetAll();
            _gridUsers.Rows.Clear();
            foreach (var u in users)
            {
                string role = u.Role switch { UserRole.Admin => "Админ", UserRole.Operator => "Оператор", UserRole.Client => "Клиент", _ => "" };
                _gridUsers.Rows.Add(u.Id, u.Username, u.FullName, role, u.Phone, $"{u.Balance:N0}₽", u.IsActive ? "Да" : "Нет", u.CreatedAt.ToString("dd.MM.yy"));
            }
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task LoadZones()
    {
        try
        {
            var zones = (await _zones.GetAll()).ToList();
            _gridZones.Rows.Clear();
            foreach (var z in zones) _gridZones.Rows.Add(z.Id, z.Name, z.Description ?? "", $"{z.HourlyRate:N0}", z.Color);
            _cmbPCZone.DataSource = zones.ToList();
            _cmbPCZone.DisplayMember = "Name";
            _cmbPCZone.ValueMember = "Id";
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task LoadComputers()
    {
        try
        {
            var pcs = await _computers.GetAll();
            _gridPCs.Rows.Clear();
            foreach (var c in pcs)
            {
                string status = c.Status switch { ComputerStatus.Free => "Свободен", ComputerStatus.Occupied => "Занят", ComputerStatus.Maintenance => "Обслуживание", ComputerStatus.Reserved => "Забронирован", _ => "" };
                _gridPCs.Rows.Add(c.Id, c.Name, c.ZoneName, status, c.Specs ?? "", c.IpAddress ?? "");
            }
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnToggleUser_Click(object? sender, EventArgs e)
    {
        if (_gridUsers.SelectedRows.Count == 0) return;
        var user = await _users.GetById((int)_gridUsers.SelectedRows[0].Cells["Id"].Value);
        if (user == null) return;
        user.IsActive = !user.IsActive;
        await _users.Update(user); await LoadUsers();
    }

    private async void BtnSetRole_Click(object? sender, EventArgs e)
    {
        if (_gridUsers.SelectedRows.Count == 0) return;
        var user = await _users.GetById((int)_gridUsers.SelectedRows[0].Cells["Id"].Value);
        if (user == null) return;
        user.Role = user.Role switch { UserRole.Client => UserRole.Operator, UserRole.Operator => UserRole.Admin, _ => UserRole.Client };
        await _users.Update(user); await LoadUsers();
    }

    private async void BtnAddZone_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtZoneName.Text)) return;
        if (!decimal.TryParse(_txtZoneRate.Text, out var rate)) { UIHelper.ShowError("Некорректная ставка"); return; }
        await _zones.Create(new Zone { Name = _txtZoneName.Text.Trim(), HourlyRate = rate, Color = _txtZoneColor.Text.Trim() });
        _txtZoneName.Clear(); _txtZoneRate.Clear();
        await LoadZones();
    }

    private async void BtnAddPC_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtPCName.Text)) return;
        if (_cmbPCZone.SelectedItem is not Zone zone) return;
        await _computers.Create(new Computer { Name = _txtPCName.Text.Trim(), ZoneId = zone.Id, Specs = _txtPCSpecs.Text.Trim(), Status = ComputerStatus.Free });
        _txtPCName.Clear(); _txtPCSpecs.Clear();
        await LoadComputers();
    }

    private async void BtnDeletePC_Click(object? sender, EventArgs e)
    {
        if (_gridPCs.SelectedRows.Count == 0) return;
        if (!UIHelper.Confirm("Удалить компьютер?")) return;
        try { await _computers.Delete((int)_gridPCs.SelectedRows[0].Cells["Id"].Value); await LoadComputers(); }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }
}
