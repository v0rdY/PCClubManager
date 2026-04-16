using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;
using PCClubManager.Services;

namespace PCClubManager.Forms.Panels;

public class SessionsPanel : UserControl
{
    private readonly SessionService _sessionService = new();
    private readonly SessionRepository _sessions = new();
    private readonly ComputerRepository _computers = new();
    private readonly ZoneRepository _zones = new();
    private readonly TariffRepository _tariffs = new();
    private readonly UserRepository _users = new();

    private DataGridView _grid = null!;
    private ComboBox _cmbZone = null!;
    private ComboBox _cmbComputer = null!;
    private ComboBox _cmbTariff = null!;
    private TextBox _txtClient = null!;
    private Label _lblClientInfo = null!;
    private System.Windows.Forms.Timer _timer = null!;
    private User? _selectedClient;

    public SessionsPanel()
    {
        InitializeComponent();
        _ = LoadData();
        StartTimer();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Управление сессиями", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var fieldsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            ColumnCount = 8,
            RowCount = 1,
            BackColor = UIHelper.BackDark,
            Padding = new Padding(0, 0, 0, 4)
        };
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbZone = UIHelper.CreateComboBox(166);
        _cmbZone.Dock = DockStyle.Fill;
        _cmbZone.SelectedIndexChanged += async (_, _) => await OnZoneChanged();

        _cmbComputer = UIHelper.CreateComboBox(136);
        _cmbComputer.Dock = DockStyle.Fill;

        _cmbTariff = UIHelper.CreateComboBox(206);
        _cmbTariff.Dock = DockStyle.Fill;

        fieldsTable.Controls.Add(UIHelper.CreateLabel("Зона:"), 0, 0);
        fieldsTable.Controls.Add(_cmbZone, 1, 0);
        fieldsTable.Controls.Add(UIHelper.CreateLabel("ПК:"), 2, 0);
        fieldsTable.Controls.Add(_cmbComputer, 3, 0);
        fieldsTable.Controls.Add(UIHelper.CreateLabel("Тариф:"), 4, 0);
        fieldsTable.Controls.Add(_cmbTariff, 5, 0);

        var clientRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 40,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = UIHelper.BackDark
        };
        clientRow.Controls.Add(UIHelper.CreateLabel("Клиент:"));
        _txtClient = UIHelper.CreateTextBox(200);
        _txtClient.PlaceholderText = "Логин или последние 4 цифры тел.";
        _txtClient.TextChanged += async (_, _) => await SearchClient();
        clientRow.Controls.Add(_txtClient);
        _lblClientInfo = UIHelper.CreateLabel("");
        _lblClientInfo.ForeColor = UIHelper.TextSecondary;
        clientRow.Controls.Add(_lblClientInfo);

        var btnRow = UIHelper.CreateToolbar();
        var btnStart = UIHelper.CreateButton("Запустить сессию", UIHelper.Success, 170);
        btnStart.Click += BtnStart_Click;
        var btnStop = UIHelper.CreateButton("Завершить", UIHelper.Danger, 120);
        btnStop.Click += BtnStop_Click;
        var btnCancel = UIHelper.CreateButton("Отменить", UIHelper.Warning, 110);
        btnCancel.Click += BtnCancel_Click;
        var btnRefresh = UIHelper.CreateButton("Обновить", UIHelper.BackHover, 100);
        btnRefresh.Click += async (_, _) => await RefreshGrid();
        btnRow.Controls.AddRange([btnStart, btnStop, btnCancel, btnRefresh]);

        _grid = UIHelper.CreateGrid();
        _grid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 50 },
            new DataGridViewTextBoxColumn { Name = "ComputerName", HeaderText = "ПК", Width = 80 },
            new DataGridViewTextBoxColumn { Name = "UserName", HeaderText = "Клиент", Width = 150 },
            new DataGridViewTextBoxColumn { Name = "TariffName", HeaderText = "Тариф", Width = 130 },
            new DataGridViewTextBoxColumn { Name = "StartTime", HeaderText = "Начало", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "Elapsed", HeaderText = "Прошло", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "EndTime", HeaderText = "Конец", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "Cost", HeaderText = "Стоимость", Width = 90 }
        );

        Controls.Add(_grid);
        Controls.Add(btnRow);
        Controls.Add(clientRow);
        Controls.Add(fieldsTable);
        Controls.Add(lblTitle);
    }

    private async Task LoadData()
    {
        try
        {
            var zones = (await _zones.GetAll()).ToList();
            _cmbZone.DataSource = zones;
            _cmbZone.DisplayMember = "Name";
            _cmbZone.ValueMember = "Id";
            await RefreshGrid();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task OnZoneChanged()
    {
        if (_cmbZone.SelectedItem is not Zone zone) return;
        var freePCs = (await _computers.GetFreeByZone(zone.Id)).ToList();
        _cmbComputer.DataSource = freePCs;
        _cmbComputer.DisplayMember = "Name";
        _cmbComputer.ValueMember = "Id";

        var tariffList = (await _tariffs.GetByZone(zone.Id)).ToList();
        _cmbTariff.DataSource = tariffList;
        _cmbTariff.DisplayMember = "DisplayName";
        _cmbTariff.ValueMember = "Id";
    }

    private async Task SearchClient()
    {
        var query = _txtClient.Text.Trim();
        if (query.Length < 2) { _lblClientInfo.Text = ""; _selectedClient = null; return; }
        var results = (await _users.SearchClients(query)).ToList();
        if (results.Count > 0)
        {
            _selectedClient = results[0];
            _lblClientInfo.Text = $"{_selectedClient.FullName}  |  {_selectedClient.Balance:N0}₽";
            _lblClientInfo.ForeColor = UIHelper.Success;
        }
        else
        {
            _selectedClient = null;
            _lblClientInfo.Text = "Не найден";
            _lblClientInfo.ForeColor = UIHelper.Danger;
        }
    }

    private async void BtnStart_Click(object? sender, EventArgs e)
    {
        if (_selectedClient == null) { UIHelper.ShowError("Выберите клиента"); return; }
        if (_cmbComputer.SelectedItem is not Computer pc) { UIHelper.ShowError("Выберите ПК"); return; }
        if (_cmbTariff.SelectedItem is not Tariff tariff) { UIHelper.ShowError("Выберите тариф"); return; }
        try
        {
            await _sessionService.StartSession(_selectedClient.Id, pc.Id, tariff.Id);
            UIHelper.ShowSuccess($"Сессия: {pc.Name} → {_selectedClient.FullName}");
            _txtClient.Clear(); _lblClientInfo.Text = ""; _selectedClient = null;
            await OnZoneChanged();
            await RefreshGrid();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnStop_Click(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0) { UIHelper.ShowError("Выберите сессию"); return; }
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        try
        {
            var cost = await _sessionService.StopSession(id);
            UIHelper.ShowSuccess($"Списано: {cost:N0}₽");
            await OnZoneChanged(); await RefreshGrid();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnCancel_Click(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0) return;
        if (!UIHelper.Confirm("Отменить сессию без оплаты?")) return;
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        try { await _sessionService.CancelSession(id); await OnZoneChanged(); await RefreshGrid(); }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task RefreshGrid()
    {
        var active = await _sessions.GetActive();
        _grid.Rows.Clear();
        foreach (var s in active)
            _grid.Rows.Add(s.Id, s.ComputerName, s.UserName, s.TariffName,
                s.StartTime.ToString("HH:mm:ss"), s.ElapsedFormatted,
                s.EndTime?.ToString("HH:mm:ss") ?? "—", $"{s.TotalCost:N0}₽");
    }

    private void StartTimer()
    {
        _timer = new System.Windows.Forms.Timer { Interval = 5000 };
        _timer.Tick += async (_, _) => await RefreshGrid();
        _timer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer?.Stop(); _timer?.Dispose(); }
        base.Dispose(disposing);
    }
}
