using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Services;

public class ShopService
{
    private readonly ProductRepository _products = new();
    private readonly ProductSaleRepository _sales = new();
    private readonly UserRepository _users = new();
    private readonly TransactionRepository _transactions = new();

    public async Task<IEnumerable<Product>> GetAvailableProducts()
    {
        return await _products.GetAvailable();
    }

    public async Task SellProduct(int productId, int quantity, int? userId, PaymentMethod method)
    {
        var products = await _products.GetAll();
        var product = products.FirstOrDefault(p => p.Id == productId)
            ?? throw new Exception("Товар не найден");

        if (product.StockQuantity < quantity)
            throw new Exception($"Недостаточно на складе. Осталось: {product.StockQuantity}");

        var totalPrice = product.Price * quantity;

        if (userId.HasValue && method == PaymentMethod.Cash)
        {
            var user = await _users.GetById(userId.Value);
            if (user != null && user.Balance < totalPrice)
                throw new Exception($"Недостаточно средств. Баланс: {user.Balance:N0}₽");

            if (user != null)
            {
                await _users.UpdateBalance(user.Id, user.Balance - totalPrice);
                await _transactions.Create(new Transaction
                {
                    UserId = user.Id,
                    Amount = (double)totalPrice,
                    Type = TransactionType.Purchase,
                    PaymentMethod = method,
                    Description = $"Покупка: {product.Name} x{quantity}",
                    AdminId = AppState.CurrentUser?.Id,
                    ShiftId = AppState.CurrentShift?.Id
                });
            }
        }

        await _products.DecrementStock(productId, quantity);

        await _sales.Create(new ProductSale
        {
            ProductId = productId,
            UserId = userId,
            Quantity = quantity,
            TotalPrice = (double)totalPrice,
            PaymentMethod = method,
            AdminId = AppState.CurrentUser?.Id,
            ShiftId = AppState.CurrentShift?.Id
        });
    }
}
