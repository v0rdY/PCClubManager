using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class SessionRepository
{
    public async Task<IEnumerable<Session>> GetActive()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Session>(@"
            SELECT s.*, u.full_name AS UserName, c.name AS ComputerName, t.name AS TariffName
            FROM sessions s
            JOIN users u ON u.id = s.user_id
            JOIN computers c ON c.id = s.computer_id
            JOIN tariffs t ON t.id = s.tariff_id
            WHERE s.status = 0
            ORDER BY s.start_time DESC");
    }

    public async Task<IEnumerable<Session>> GetByDateRange(DateTime from, DateTime to)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Session>(@"
            SELECT s.*, u.full_name AS UserName, c.name AS ComputerName, t.name AS TariffName
            FROM sessions s
            JOIN users u ON u.id = s.user_id
            JOIN computers c ON c.id = s.computer_id
            JOIN tariffs t ON t.id = s.tariff_id
            WHERE s.start_time >= @from AND s.start_time < @to
            ORDER BY s.start_time DESC",
            new { from = from.ToString("yyyy-MM-dd HH:mm:ss"), to = to.ToString("yyyy-MM-dd HH:mm:ss") });
    }

    public async Task<Session?> GetActiveByComputer(int computerId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<Session>(@"
            SELECT s.*, u.full_name AS UserName FROM sessions s
            JOIN users u ON u.id = s.user_id
            WHERE s.computer_id = @computerId AND s.status = 0",
            new { computerId });
    }

    public async Task<int> Create(Session session)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO sessions (user_id, computer_id, tariff_id, start_time, end_time, total_cost, status, shift_id)
            VALUES (@UserId, @ComputerId, @TariffId, @StartTime, @EndTime, @TotalCost, @Status, @ShiftId)",
            new
            {
                session.UserId,
                session.ComputerId,
                session.TariffId,
                StartTime = session.StartTime.ToString("yyyy-MM-dd HH:mm:ss"),
                EndTime = session.EndTime?.ToString("yyyy-MM-dd HH:mm:ss"),
                session.TotalCost,
                Status = (int)session.Status,
                session.ShiftId
            });
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Complete(int id, decimal totalCost)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE sessions SET status = 1, end_time = datetime('now','localtime'), total_cost = @totalCost
            WHERE id = @id", new { id, totalCost });
    }

    public async Task Cancel(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(
            "UPDATE sessions SET status = 2, end_time = datetime('now','localtime') WHERE id = @id", new { id });
    }
}
