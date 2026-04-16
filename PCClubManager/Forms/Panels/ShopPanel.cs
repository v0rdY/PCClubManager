using PCClubManager.Data.Repositories;
using PCClubManager.Helpers;
using PCClubManager.Models;
using PCClubManager.Services;

namespace PCClubManager.Forms.Panels;

public class ShopPanel : UserControl
{
    private readonly ShopService _shop = new();
    private readonly ProductRepository _products = new();
    private readonly UserRepository _users = new();

    private DataGridView _gridProducts = null!;
    private TextBox _txtClient = null!;
    private Label _lblClient = null!;
    private NumericUpDown _numQty = null!;
    private ComboBox _cmbPayment = null!;
    private User? _selectedClient;

    private TextBox _txtProdName = null!;
    private TextBox _txtProdPrice = null!;
    private TextBox _txtProdStock = null!;
    private ComboBox _cmbProdCategory = null!;

    public ShopPanel()
    {
        InitializeComponent();
        _ = LoadProducts();
    }

    private void InitializeComponent()
    {
        Dock = DockStyle.Fill;
        BackColor = UIHelper.BackDark;

        var lblTitle = UIHelper.CreateLabel("Магазин", UIHelper.FontTitle);
        lblTitle.Dock = DockStyle.Top;
        lblTitle.Padding = new Padding(4, 4, 0, 8);

        var saleRow = UIHelper.CreateToolbar();
        saleRow.Controls.Add(UIHelper.CreateLabel("Клиент:"));
        _txtClient = UIHelper.CreateTextBox(170);
        _txtClient.PlaceholderText = "Логин / телефон";
        _txtClient.TextChanged += async (_, _) => await SearchClient();
        saleRow.Controls.Add(_txtClient);
        _lblClient = UIHelper.CreateLabel("");
        _lblClient.ForeColor = UIHelper.TextSecondary;
        _lblClient.MinimumSize = new Size(180, 0);
        saleRow.Controls.Add(_lblClient);

        saleRow.Controls.Add(UIHelper.CreateLabel("Кол-во:"));
        _numQty = new NumericUpDown
        {
            Size = new Size(60, 30), Minimum = 1, Maximum = 100, Value = 1,
            BackColor = UIHelper.BackInput, ForeColor = UIHelper.TextPrimary, Margin = new Padding(4)
        };
        saleRow.Controls.Add(_numQty);

        saleRow.Controls.Add(UIHelper.CreateLabel("Оплата:"));
        _cmbPayment = UIHelper.CreateComboBox(120);
        _cmbPayment.Items.AddRange(new object[] { "Наличные", "Карта", "С баланса" });
        _cmbPayment.SelectedIndex = 0;
        saleRow.Controls.Add(_cmbPayment);

        var btnSell = UIHelper.CreateButton("Продать", UIHelper.Success, 100);
        btnSell.Click += BtnSell_Click;
        saleRow.Controls.Add(btnSell);

        var addCard = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = UIHelper.BackCard, Padding = new Padding(8, 4, 8, 4) };
        var addRow = UIHelper.CreateToolbar();
        addRow.Dock = DockStyle.Fill;

        _txtProdName = UIHelper.CreateTextBox(130); _txtProdName.PlaceholderText = "Название";
        _cmbProdCategory = UIHelper.CreateComboBox(100);
        _cmbProdCategory.Items.AddRange(new object[] { "Напитки", "Снеки", "Еда", "Другое" });
        _cmbProdCategory.SelectedIndex = 0;
        _txtProdPrice = UIHelper.CreateTextBox(70); _txtProdPrice.PlaceholderText = "Цена";
        _txtProdStock = UIHelper.CreateTextBox(55); _txtProdStock.PlaceholderText = "Кол-во";
        var btnAdd = UIHelper.CreateButton("Добавить", UIHelper.Accent, 95);
        btnAdd.Click += BtnAddProduct_Click;

        addRow.Controls.AddRange([UIHelper.CreateLabel("Новый товар:"), _txtProdName, _cmbProdCategory, _txtProdPrice, _txtProdStock, btnAdd]);
        addCard.Controls.Add(addRow);

        _gridProducts = UIHelper.CreateGrid();
        _gridProducts.Columns.AddRange(
            new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "ID", Width = 40 },
            new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Название", Width = 180 },
            new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Группа", Width = 90 },
            new DataGridViewTextBoxColumn { Name = "Price", HeaderText = "Цена", Width = 70 },
            new DataGridViewTextBoxColumn { Name = "Stock", HeaderText = "Остаток", Width = 70 },
            new DataGridViewTextBoxColumn { Name = "Available", HeaderText = "Доступен", Width = 70 }
        );

        Controls.Add(_gridProducts);
        Controls.Add(addCard);
        Controls.Add(saleRow);
        Controls.Add(lblTitle);
    }

    private async Task LoadProducts()
    {
        try
        {
            var products = await _products.GetAll();
            _gridProducts.Rows.Clear();
            foreach (var p in products)
                _gridProducts.Rows.Add(p.Id, p.Name, p.Category, $"{p.Price:N0}₽", p.StockQuantity, p.IsAvailable ? "Да" : "Нет");
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async Task SearchClient()
    {
        var q = _txtClient.Text.Trim();
        if (q.Length < 2) { _lblClient.Text = ""; _selectedClient = null; return; }
        var results = (await _users.SearchClients(q)).ToList();
        if (results.Count > 0)
        {
            _selectedClient = results[0];
            _lblClient.Text = $"{_selectedClient.FullName} ({_selectedClient.Balance:N0}₽)";
            _lblClient.ForeColor = UIHelper.Success;
        }
        else { _selectedClient = null; _lblClient.Text = "Не найден"; _lblClient.ForeColor = UIHelper.Danger; }
    }

    private async void BtnSell_Click(object? sender, EventArgs e)
    {
        if (_gridProducts.SelectedRows.Count == 0) { UIHelper.ShowError("Выберите товар"); return; }
        var productId = (int)_gridProducts.SelectedRows[0].Cells["Id"].Value;
        var method = _cmbPayment.SelectedIndex switch { 0 => PaymentMethod.Cash, 1 => PaymentMethod.Card, _ => PaymentMethod.Cash };
        try
        {
            await _shop.SellProduct(productId, (int)_numQty.Value, _selectedClient?.Id, method);
            UIHelper.ShowSuccess("Продажа оформлена");
            await LoadProducts();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }

    private async void BtnAddProduct_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtProdName.Text)) { UIHelper.ShowError("Введите название"); return; }
        if (!decimal.TryParse(_txtProdPrice.Text, out var price)) { UIHelper.ShowError("Некорректная цена"); return; }
        int.TryParse(_txtProdStock.Text, out var stock);
        try
        {
            await _products.Create(new Product { Name = _txtProdName.Text.Trim(), Category = _cmbProdCategory.SelectedItem?.ToString() ?? "Другое", Price = price, StockQuantity = stock, IsAvailable = true });
            _txtProdName.Clear(); _txtProdPrice.Clear(); _txtProdStock.Clear();
            await LoadProducts();
        }
        catch (Exception ex) { UIHelper.ShowError(ex.Message); }
    }
}
