using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;

namespace PCClubManager.Forms.Panels;

public class TariffsPanel : UserControl
{
    private readonly TariffRepository _tariffs = new();
    private readonly ZoneRepository _zones = new();
    private DataGridView _grid = null!;

    private TextBox _txtName = null!;
    private ComboBox _cmbZone = null!;
    private TextBox _txtPrice = null!;
    private CheckBox _chkNight = null!;
    private TextBox _txtPkgHours = null!;
    private TextBox _txtPkgPrice = null!;

    public TariffsPanel()
    {
        InitializeComponent();
        _ = LoadData();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Тарифы", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var row1 = UIHelper.CreateToolbar();
        row1.Controls.Add(UIHelper.CreateLabel("Название:"));
        _txtName = UIHelper.CreateTextBox(140);
        row1.Controls.Add(_txtName);
        row1.Controls.Add(UIHelper.CreateLabel("Зона:"));
        _cmbZone = UIHelper.CreateComboBox(130);
        row1.Controls.Add(_cmbZone);
        row1.Controls.Add(UIHelper.CreateLabel("₽/час:"));
        _txtPrice = UIHelper.CreateTextBox(70);
        row1.Controls.Add(_txtPrice);
        _chkNight = new CheckBox { Text = "Ночной", ForeColor = UIHelper.TextPrimary, Font = UIHelper.FontBody, AutoSize = true, Margin = new Padding(8, 7, 4, 4) };
        row1.Controls.Add(_chkNight);

        var row2 = UIHelper.CreateToolbar();
        row2.Controls.Add(UIHelper.CreateLabel("Пакет (часы):"));
        _txtPkgHours = UIHelper.CreateTextBox(60);
        row2.Controls.Add(_txtPkgHours);
        row2.Controls.Add(UIHelper.CreateLabel("Пакет (₽):"));
        _txtPkgPrice = UIHelper.CreateTextBox(70);
        row2.Controls.Add(_txtPkgPrice);
        var btnAdd = UIHelper.CreateButton("Добавить тариф", UIHelper.Success, 150);
        btnAdd.Click += BtnAdd_Click;
        row2.Controls.Add(btnAdd);
        var btnDel = UIHelper.CreateButton("Удалить", UIHelper.Danger, 100);
        btnDel.Click += BtnDelete_Click;
        row2.Controls.Add(btnDel);

        _grid = UIHelper.CreateGrid();
        _grid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 140 },
            new DataGridViewTextBoxColumn { Name = "Zone", HeaderText = "Зона", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "₽/час", Width = 70 },
            new DataGridViewTextBoxColumn { Name = "Night", HeaderText = "Ночной", Width = 65 },
            new DataGridViewTextBoxColumn { Name = "PkgH", HeaderText = "Пакет (ч)", Width = 75 },
            new DataGridViewTextBoxColumn { Name = "PkgP", HeaderText = "Пакет (₽)", Width = 75 },
            new DataGridViewTextBoxColumn { Name = "Active", HeaderText = "Активен", Width = 65 }
        );

        Controls.Add(_grid);
        Controls.Add(row2);
        Controls.Add(row1);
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

            var tariffs = await _tariffs.GetAll();
            _grid.Rows.Clear();
            foreach (var t in tariffs)
                _grid.Rows.Add(t.Id, t.Name, t.ZoneName, $"{t.PricePerHour:N0}", t.IsNight ? "Да" : "Нет",
                    t.PackageHours?.ToString() ?? "—", t.PackagePrice?.ToString("N0") ?? "—", t.IsActive ? "Да" : "Нет");
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnAdd_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtName.Text)) { UIHelper.ShowError("Введите название"); return; }
        if (!decimal.TryParse(_txtPrice.Text, out var price)) { UIHelper.ShowError("Некорректная цена"); return; }
        if (_cmbZone.SelectedItem is not Zone zone) { UIHelper.ShowError("Выберите зону"); return; }
        int? pkgH = int.TryParse(_txtPkgHours.Text, out var h) ? h : null;
        decimal? pkgP = decimal.TryParse(_txtPkgPrice.Text, out var p) ? p : null;
        try
        {
            await _tariffs.Create(new Tariff
            {
                Name = _txtName.Text.Trim(), ZoneId = zone.Id, PricePerHour = price, IsNight = _chkNight.Checked,
                NightStart = _chkNight.Checked ? "23:00" : null, NightEnd = _chkNight.Checked ? "08:00" : null,
                PackageHours = pkgH, PackagePrice = pkgP
            });
            _txtName.Clear(); _txtPrice.Clear(); _txtPkgHours.Clear(); _txtPkgPrice.Clear();
            await LoadData();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0) return;
        if (!UIHelper.Confirm("Деактивировать тариф?")) return;
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        await _tariffs.Delete(id);
        await LoadData();
    }
}
