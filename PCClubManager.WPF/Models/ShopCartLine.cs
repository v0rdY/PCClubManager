using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PCClubManager.WPF.Models;

/// <summary>Строка корзины магазина с редактируемым количеством.</summary>
public sealed class ShopCartLine : INotifyPropertyChanged
{
    public ShopCartLine(Product product, int qty = 1)
    {
        Product = product;
        _qty = Math.Max(1, qty);
    }

    public Product Product { get; }

    private int _qty;

    public int Qty
    {
        get => _qty;
        set
        {
            var v = value < 1 ? 1 : value;
            if (_qty == v) return;
            _qty = v;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LineTotal));
        }
    }

    public decimal LineTotal => Product.Price * Qty;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
