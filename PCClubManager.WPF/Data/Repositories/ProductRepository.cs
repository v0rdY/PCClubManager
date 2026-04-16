using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class ProductRepository
{
    public async Task<IEnumerable<Product>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Product>(
            "SELECT * FROM products ORDER BY category, name");
    }

    public async Task<IEnumerable<Product>> GetAvailable()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Product>(
            "SELECT * FROM products WHERE is_available = 1 AND stock_quantity > 0 ORDER BY category, name");
    }

    public async Task<int> Create(Product product)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO products (name, category, price, stock_quantity, is_available)
            VALUES (@Name, @Category, @Price, @StockQuantity, @IsAvailable)", product);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(Product product)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE products SET name = @Name, category = @Category, price = @Price,
                                stock_quantity = @StockQuantity, is_available = @IsAvailable
            WHERE id = @Id", product);
    }

    public async Task DecrementStock(int productId, int quantity)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(
            "UPDATE products SET stock_quantity = stock_quantity - @quantity WHERE id = @productId",
            new { productId, quantity });
    }

    public async Task Delete(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync("UPDATE products SET is_available = 0 WHERE id = @id", new { id });
    }
}
