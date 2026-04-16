using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class ProductSaleRepository
{
    public async Task<int> Create(ProductSale sale)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO product_sales (product_id, user_id, quantity, total_price, payment_method, admin_id, shift_id)
            VALUES (@ProductId, @UserId, @Quantity, @TotalPrice, @PaymentMethod, @AdminId, @ShiftId)",
            new
            {
                sale.ProductId,
                sale.UserId,
                sale.Quantity,
                sale.TotalPrice,
                PaymentMethod = (int)sale.PaymentMethod,
                sale.AdminId,
                sale.ShiftId
            });
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task<IEnumerable<ProductSale>> GetByShift(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<ProductSale>(@"
            SELECT ps.*, p.name AS ProductName, u.full_name AS UserName
            FROM product_sales ps
            JOIN products p ON p.id = ps.product_id
            LEFT JOIN users u ON u.id = ps.user_id
            WHERE ps.shift_id = @shiftId
            ORDER BY ps.created_at DESC", new { shiftId });
    }

    public async Task<IEnumerable<ProductSale>> GetByDateRange(DateTime from, DateTime to)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<ProductSale>(@"
            SELECT ps.*, p.name AS ProductName, u.full_name AS UserName
            FROM product_sales ps
            JOIN products p ON p.id = ps.product_id
            LEFT JOIN users u ON u.id = ps.user_id
            WHERE ps.created_at >= @from AND ps.created_at < @to
            ORDER BY ps.created_at DESC",
            new { from = from.ToString("yyyy-MM-dd HH:mm:ss"), to = to.ToString("yyyy-MM-dd HH:mm:ss") });
    }

    public async Task<decimal> GetTotalByShift(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        var result = await conn.ExecuteScalarAsync<double?>(
            "SELECT SUM(total_price) FROM product_sales WHERE shift_id = @shiftId",
            new { shiftId });
        return (decimal)(result ?? 0);
    }
}
