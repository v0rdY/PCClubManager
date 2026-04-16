using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class QuickStockWindow : Window
{
    private readonly ProductRepository _products = new();
    private readonly TransactionRepository _tx = new();
    private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private List<Product> _all = new();
    private Product? _selected;

    public QuickStockWindow()
    {
        InitializeComponent();
        _debounce.Tick += (_, _) => { _debounce.Stop(); ApplyFilter(); };
        Loaded += async (_, _) =>
        {
            try
            {
                _all = (await _products.GetAll()).ToList();
                ApplyFilter();
                TxtSearch.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        _debounce.Stop();
        _debounce.Start();
    }

    private void ApplyFilter()
    {
        var q = TxtSearch.Text.Trim();
        IEnumerable<Product> rows = _all;
        if (q.Length > 0)
        {
            rows = _all.Where(p =>
                p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.Category.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        LstProducts.ItemsSource = rows.ToList();
    }

    private void LstProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LstProducts.SelectedItem is Product p)
        {
            _selected = p;
            LblSelected.Text = $"Выбран: {p.Name} ({p.Category}) — на складе {p.StockQuantity}";
            LblSelected.Foreground = (System.Windows.Media.Brush)FindResource("TextPrimary");
        }
    }

    private async void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null)
        {
            MessageBox.Show("Выберите товар из списка", "Внесение на склад", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(TxtQty.Text, out var qty) || qty <= 0)
        {
            MessageBox.Show("Некорректное количество (целое > 0)", "Внесение на склад", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        decimal? cost = null;
        if (!string.IsNullOrWhiteSpace(TxtCost.Text))
        {
            if (!decimal.TryParse(TxtCost.Text.Replace(',', '.'),
                    NumberStyles.Number, CultureInfo.InvariantCulture, out var c) || c < 0)
            {
                MessageBox.Show("Некорректная цена закупа", "Внесение на склад",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            cost = c;
        }

        try
        {
            _selected.StockQuantity += qty;
            _selected.IsAvailable = true;
            await _products.Update(_selected);

            if (cost is { } total && total > 0 && AppState.CurrentUser is { } admin)
            {
                await _tx.Create(new Transaction
                {
                    UserId = admin.Id,
                    Amount = -(double)total,
                    Type = TransactionType.Deposit,
                    PaymentMethod = PaymentMethod.Cash,
                    Description = $"Внесение на склад: {_selected.Name} x{qty}",
                    AdminId = admin.Id,
                    ShiftId = AppState.CurrentShift?.Id
                });
            }

            MessageBox.Show($"{_selected.Name}: +{qty} шт.", "Внесение на склад",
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
