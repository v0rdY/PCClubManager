using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class ShiftRepository
{
    public async Task<int> StartShift(int adminId)
    {
        using var conn = DatabaseManager.GetConnection();

        await conn.ExecuteAsync(
            "UPDATE shifts SET is_active = 0, end_time = datetime('now','localtime') WHERE admin_id = @adminId AND is_active = 1",
            new { adminId });

        await conn.ExecuteAsync(
            "INSERT INTO shifts (admin_id, start_time, is_active) VALUES (@adminId, datetime('now','localtime'), 1)",
            new { adminId });
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task EndShift(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(
            "UPDATE shifts SET is_active = 0, end_time = datetime('now','localtime') WHERE id = @shiftId",
            new { shiftId });
    }

    public async Task<Shift?> GetActiveByAdmin(int adminId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<Shift>(@"
            SELECT s.*, u.full_name AS AdminName
            FROM shifts s JOIN users u ON u.id = s.admin_id
            WHERE s.admin_id = @adminId AND s.is_active = 1", new { adminId });
    }

    public async Task<Shift?> GetById(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<Shift>(@"
            SELECT s.*, u.full_name AS AdminName
            FROM shifts s JOIN users u ON u.id = s.admin_id
            WHERE s.id = @id", new { id });
    }

    public async Task<IEnumerable<Shift>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Shift>(@"
            SELECT s.*, u.full_name AS AdminName
            FROM shifts s JOIN users u ON u.id = s.admin_id
            ORDER BY s.start_time DESC");
    }

    public async Task<IEnumerable<Shift>> GetByStartTimeRange(DateTime startInclusive, DateTime endExclusive)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Shift>(@"
            SELECT s.*, u.full_name AS AdminName
            FROM shifts s JOIN users u ON u.id = s.admin_id
            WHERE s.start_time >= @from AND s.start_time < @to
            ORDER BY s.start_time DESC",
            new
            {
                from = startInclusive.ToString("yyyy-MM-dd HH:mm:ss"),
                to = endExclusive.ToString("yyyy-MM-dd HH:mm:ss")
            });
    }

    public async Task<Shift> GetShiftWithRevenue(int shiftId)
    {
        using var conn = DatabaseManager.GetConnection();
        var shift = await conn.QueryFirstOrDefaultAsync<Shift>(@"
            SELECT s.*, u.full_name AS AdminName
            FROM shifts s JOIN users u ON u.id = s.admin_id
            WHERE s.id = @shiftId", new { shiftId });

        if (shift == null) return new Shift();

        // type: 0=Deposit, 1=SessionPayment, 2=Purchase
        // payment_method: 0=Cash, 1=Card, 2=SBP
        var rows = await conn.QueryAsync(@"
            SELECT type, payment_method, COALESCE(SUM(amount), 0) AS total
            FROM transactions WHERE shift_id = @shiftId
            GROUP BY type, payment_method", new { shiftId });

        foreach (var r in rows)
        {
            decimal amount = (decimal)(double)r.total;
            long type = (long)r.type;
            long method = (long)r.payment_method;

            if (type == 0) // Deposit — real money coming in
            {
                shift.DepositRevenue += amount;
                switch (method)
                {
                    case 0: shift.CashRevenue += amount; break;
                    case 1: shift.CardRevenue += amount; break;
                    case 2: shift.SbpRevenue += amount; break;
                }
            }
            else // SessionPayment or Purchase — spent from deposit
            {
                shift.DepositSpent += amount;
            }
        }

        var shopSales = await conn.ExecuteScalarAsync<double?>(
            "SELECT SUM(total_price) FROM product_sales WHERE shift_id = @shiftId",
            new { shiftId });
        shift.ShopRevenue = (decimal)(shopSales ?? 0);

        return shift;
    }
}
