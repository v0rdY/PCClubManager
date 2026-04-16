using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;

namespace PCClubManager.Forms.Panels;

public class InventoryPanel : UserControl
{
    private readonly InventoryRepository _inventory = new();
    private readonly ComputerRepository _computers = new();
    private DataGridView _grid = null!;

    private TextBox _txtName = null!;
    private ComboBox _cmbCategory = null!;
    private ComboBox _cmbComputer = null!;
    private TextBox _txtSerial = null!;
    private ComboBox _cmbStatus = null!;

    public InventoryPanel()
    {
        InitializeComponent();
        _ = LoadData();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Инвентарь", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var row1 = UIHelper.CreateToolbar();
        row1.Controls.Add(UIHelper.CreateLabel("Название:"));
        _txtName = UIHelper.CreateTextBox(140);
        row1.Controls.Add(_txtName);
        _cmbCategory = UIHelper.CreateComboBox(110);
        _cmbCategory.Items.AddRange(new object[] { "Монитор", "Клавиатура", "Мышь", "Наушники", "Кресло", "Геймпад", "Другое" });
        _cmbCategory.SelectedIndex = 0;
        row1.Controls.Add(_cmbCategory);
        _cmbComputer = UIHelper.CreateComboBox(110);
        row1.Controls.Add(_cmbComputer);
        _txtSerial = UIHelper.CreateTextBox(110); _txtSerial.PlaceholderText = "Серийный №";
        row1.Controls.Add(_txtSerial);
        _cmbStatus = UIHelper.CreateComboBox(100);
        _cmbStatus.Items.AddRange(new object[] { "Ок", "Сломан", "В ремонте" });
        _cmbStatus.SelectedIndex = 0;
        row1.Controls.Add(_cmbStatus);

        var btnRow = UIHelper.CreateToolbar();
        var btnAdd = UIHelper.CreateButton("Добавить", UIHelper.Success, 110);
        btnAdd.Click += BtnAdd_Click;
        var btnDel = UIHelper.CreateButton("Удалить", UIHelper.Danger, 100);
        btnDel.Click += BtnDelete_Click;
        btnRow.Controls.AddRange([btnAdd, btnDel]);

        _grid = UIHelper.CreateGrid();
        _grid.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 160 },
            new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Категория", Width = 100 },
            new DataGridViewTextBoxColumn { Name = "Computer", HeaderText = "ПК", Width = 80 },
            new DataGridViewTextBoxColumn { Name = "Serial", HeaderText = "Серийный №", Width = 120 },
            new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Статус", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "Date", HeaderText = "Дата покупки", Width = 100 }
        );

        Controls.Add(_grid);
        Controls.Add(btnRow);
        Controls.Add(row1);
        Controls.Add(lblTitle);
    }

    private async Task LoadData()
    {
        try
        {
            var computers = (await _computers.GetAll()).ToList();
            _cmbComputer.Items.Clear();
            _cmbComputer.Items.Add("— Нет —");
            foreach (var c in computers) _cmbComputer.Items.Add(c.Name);
            _cmbComputer.SelectedIndex = 0;

            var items = await _inventory.GetAll();
            _grid.Rows.Clear();
            foreach (var i in items)
            {
                string status = i.Status switch { InventoryStatus.Ok => "Ок", InventoryStatus.Broken => "Сломан", InventoryStatus.Repair => "В ремонте", _ => "" };
                _grid.Rows.Add(i.Id, i.Name, i.Category, i.ComputerName ?? "—", i.SerialNumber ?? "—", status, i.PurchaseDate?.ToString("dd.MM.yyyy") ?? "—");
            }
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnAdd_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtName.Text)) { UIHelper.ShowError("Введите название"); return; }
        int? computerId = null;
        if (_cmbComputer.SelectedIndex > 0)
        {
            var computers = (await _computers.GetAll()).ToList();
            computerId = computers.FirstOrDefault(c => c.Name == _cmbComputer.SelectedItem?.ToString())?.Id;
        }
        try
        {
            await _inventory.Create(new InventoryItem
            {
                Name = _txtName.Text.Trim(), Category = _cmbCategory.SelectedItem?.ToString() ?? "Другое",
                ComputerId = computerId, SerialNumber = string.IsNullOrWhiteSpace(_txtSerial.Text) ? null : _txtSerial.Text.Trim(),
                Status = (InventoryStatus)_cmbStatus.SelectedIndex, PurchaseDate = DateTime.Today
            });
            _txtName.Clear(); _txtSerial.Clear();
            await LoadData();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0) return;
        if (!UIHelper.Confirm("Удалить запись?")) return;
        var id = (int)_grid.SelectedRows[0].Cells["Id"].Value;
        await _inventory.Delete(id);
        await LoadData();
    }
}
