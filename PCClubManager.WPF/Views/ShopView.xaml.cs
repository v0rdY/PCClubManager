using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;
using PCClubManager.WPF.Services;

namespace PCClubManager.WPF.Views;

public partial class ShopView : UserControl
{
    private readonly ShopService _shop = new();
    private readonly ProductRepository _products = new();
    private readonly ObservableCollection<ShopCartLine> _cart = new();
    private List<Product> _productsAll = new();
    private bool _payModeInternal;

    public ShopView()
    {
        InitializeComponent();
        CartList.ItemsSource = _cart;
        Loaded += ShopView_OnLoaded;
    }

    private async void ShopView_OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= ShopView_OnLoaded;
        await LoadProductsSafeAsync();
    }

    private async Task LoadProductsSafeAsync()
    {
        try
        {
            await LoadProductsCoreAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось загрузить каталог:\n{ex.Message}", "Магазин", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadProductsCoreAsync()
    {
        var list = (await _products.GetAll()).ToList();
        await Dispatcher.InvokeAsync(() =>
        {
            _productsAll = list;
            ApplyProductFilter();
            UpdatePaySummary();
        });
    }

    private void ApplyProductFilter()
    {
        var q = (TxtProductSearch?.Text ?? "").Trim();
        IEnumerable<Product> rows = _productsAll;
        if (q.Length > 0)
        {
            rows = _productsAll.Where(p =>
                (p.Name ?? "").Contains(q, StringComparison.OrdinalIgnoreCase)
                || (p.Category ?? "").Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = rows
            .OrderBy(p => p.Category ?? "", StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Name ?? "", StringComparer.OrdinalIgnoreCase)
            .ToList();
        var view = new ListCollectionView(new ObservableCollection<Product>(ordered));
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Product.Category)));
        ProductsGrid.ItemsSource = view;
        view.Refresh();
    }

    private void TxtProductSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyProductFilter();

    private void PayMode_Checked(object sender, RoutedEventArgs e)
    {
        if (_payModeInternal) return;
        if (sender is not ToggleButton { IsChecked: true } tb) return;
        if (PayCash is null || PayCard is null)
            return;

        _payModeInternal = true;
        try
        {
            if (tb != PayCash) PayCash.IsChecked = false;
            if (tb != PayCard) PayCard.IsChecked = false;

            if (PayCash.IsChecked != true && PayCard.IsChecked != true)
                PayCash.IsChecked = true;
        }
        finally
        {
            _payModeInternal = false;
        }
    }

    private PaymentMethod SelectedPaymentMethod() =>
        PayCard.IsChecked == true ? PaymentMethod.Card : PaymentMethod.Cash;

    private void ProductsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ProductsGrid.SelectedItem is Product p)
            AddOrIncrementCart(p);
    }

    private void AddOrIncrementCart(Product p)
    {
        var ex = _cart.FirstOrDefault(x => x.Product.Id == p.Id);
        if (ex != null)
            ex.Qty++;
        else
            _cart.Add(new ShopCartLine(p, 1));

        UpdatePaySummary();
    }

    private void CartQty_TextChanged(object sender, TextChangedEventArgs e) => UpdatePaySummary();

    private void CartRemove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not ShopCartLine line)
            return;
        _cart.Remove(line);
        UpdatePaySummary();
    }

    private void UpdatePaySummary()
    {
        if (BtnPay is null)
            return;

        try
        {
            var total = _cart.Sum(x => x.LineTotal);
            BtnPay.Content = total > 0 ? $"Оплатить {total:N0} ₽" : "Оплатить 0 ₽";
        }
        catch
        {
            BtnPay.Content = "Оплатить 0 ₽";
        }
    }

    private async void BtnPay_Click(object sender, RoutedEventArgs e)
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("Добавьте товары в корзину (двойной щелчок в каталоге).");
            return;
        }

        var method = SelectedPaymentMethod();
        var snapshot = _cart.ToList();
        foreach (var line in snapshot)
        {
            var fresh = _productsAll.FirstOrDefault(p => p.Id == line.Product.Id);
            var stock = fresh?.StockQuantity ?? 0;
            if (stock < line.Qty)
            {
                MessageBox.Show($"«{line.Product.Name}»: на складе {stock}, в корзине {line.Qty}.");
                return;
            }
        }

        try
        {
            foreach (var line in snapshot)
                await _shop.SellProduct(line.Product.Id, line.Qty, null, method);

            MessageBox.Show("Продажа оформлена");
            _cart.Clear();
            await LoadProductsCoreAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TxtProdName.Text) || !decimal.TryParse(TxtProdPrice.Text, out var price))
        {
            MessageBox.Show("Заполните название и цену");
            return;
        }

        int.TryParse(TxtProdStock.Text, out var stock);
        var cat = (CmbProdCat.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Другое";
        try
        {
            await _products.Create(new Product
            {
                Name = TxtProdName.Text.Trim(),
                Category = cat,
                Price = price,
                StockQuantity = stock,
                IsAvailable = true
            });
            TxtProdName.Clear();
            TxtProdPrice.Clear();
            TxtProdStock.Clear();
            await LoadProductsCoreAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }
}
