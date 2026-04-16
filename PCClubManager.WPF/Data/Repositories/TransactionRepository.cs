using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class TransactionRepository
{
    public async Task<int> Create(Transaction tx)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO transactions (user_id, amount, type, payment_method, description, admin_id, shift_id, created_at)
            VALUES (@UserId, @Amount, @Type, @PaymentMethod, @Description, @AdminId, @ShiftId, datetime('now','localtime'))",
            new
            {
                tx.UserId,
                tx.Amount,
                Type = (int)tx.Type,
                PaymentMethod = (int)tx.PaymentMethod,
                tx.Description,
                tx.AdminId,
                tx.ShiftId
            });
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task<IEnumerable<Transaction>> GetByUser(int userId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Transaction>(@"
            SELECT t.*, u.full_name AS UserName, a.full_name AS AdminName
            FROM transactions t
            JOIN users u ON u.id = t.user_id
            LEFT JOIN users a ON a.id = t.admin_id
            WHERE t.user_id = @userId
            ORDER BY t.created_at DESC", new { userId });
    }

    public async Task<IEnumerable<Transaction>> GetByShift(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Transaction>(@"
            SELECT t.*, u.full_name AS UserName, a.full_name AS AdminName
            FROM transactions t
            JOIN users u ON u.id = t.user_id
            LEFT JOIN users a ON a.id = t.admin_id
            WHERE t.shift_id = @shiftId
            ORDER BY t.created_at DESC", new { shiftId });
    }

    public async Task<IEnumerable<Transaction>> GetByDateRange(DateTime from, DateTime to)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Transaction>(@"
            SELECT t.*, u.full_name AS UserName, a.full_name AS AdminName
            FROM transactions t
            JOIN users u ON u.id = t.user_id
            LEFT JOIN users a ON a.id = t.admin_id
            WHERE t.created_at >= @from AND t.created_at < @to
            ORDER BY t.created_at DESC",
            new { from = from.ToString("yyyy-MM-dd HH:mm:ss"), to = to.ToString("yyyy-MM-dd HH:mm:ss") });
    }

    public async Task<(decimal cash, decimal card, decimal sbp)> GetRevenueSummaryByShift(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        var rows = await conn.QueryAsync(@"
            SELECT payment_method, COALESCE(SUM(amount), 0) AS total
            FROM transactions WHERE shift_id = @shiftId
            GROUP BY payment_method", new { shiftId });

        decimal cash = 0, card = 0, sbp = 0;
        foreach (var r in rows)
        {
            switch ((long)r.payment_method)
            {
                case 0: cash = (decimal)(double)r.total; break;
                case 1: card = (decimal)(double)r.total; break;
                case 2: sbp = (decimal)(double)r.total; break;
            }
        }
        return (cash, card, sbp);
    }
}
