using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class ComputerRepository
{
    public async Task<IEnumerable<Computer>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Computer>(@"
            SELECT c.*, z.name AS ZoneName, z.color AS ZoneColor,
                   u.full_name AS CurrentUser, s.end_time AS SessionEnd
            FROM computers c
            JOIN zones z ON z.id = c.zone_id
            LEFT JOIN sessions s ON s.computer_id = c.id AND s.status = 0
            LEFT JOIN users u ON u.id = s.user_id
            ORDER BY z.id, c.name");
    }

    public async Task<IEnumerable<Computer>> GetByZone(int zoneId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Computer>(@"
            SELECT c.*, z.name AS ZoneName, z.color AS ZoneColor
            FROM computers c JOIN zones z ON z.id = c.zone_id
            WHERE c.zone_id = @zoneId ORDER BY c.name", new { zoneId });
    }

    public async Task<IEnumerable<Computer>> GetFreeByZone(int zoneId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Computer>(@"
            SELECT c.*, z.name AS ZoneName FROM computers c
            JOIN zones z ON z.id = c.zone_id
            WHERE c.zone_id = @zoneId AND c.status = 0
            ORDER BY c.name", new { zoneId });
    }

    public async Task UpdateStatus(int id, ComputerStatus status)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(
            "UPDATE computers SET status = @status WHERE id = @id",
            new { id, status = (int)status });
    }

    public async Task<int> Create(Computer pc)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO computers (name, zone_id, status, specs, ip_address)
            VALUES (@Name, @ZoneId, @Status, @Specs, @IpAddress)", pc);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(Computer pc)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE computers SET name = @Name, zone_id = @ZoneId,
                                 specs = @Specs, ip_address = @IpAddress
            WHERE id = @Id", pc);
    }

    public async Task Delete(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync("DELETE FROM computers WHERE id = @id", new { id });
    }
}
