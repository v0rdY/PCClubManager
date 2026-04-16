using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class ZoneRepository
{
    public async Task<IEnumerable<Zone>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Zone>("SELECT * FROM zones ORDER BY id");
    }

    public async Task<Zone?> GetById(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<Zone>(
            "SELECT * FROM zones WHERE id = @id", new { id });
    }

    public async Task<int> Create(Zone zone)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO zones (name, description, hourly_rate, color)
            VALUES (@Name, @Description, @HourlyRate, @Color)", zone);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(Zone zone)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE zones SET name = @Name, description = @Description,
                             hourly_rate = @HourlyRate, color = @Color
            WHERE id = @Id", zone);
    }

    public async Task Delete(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync("DELETE FROM zones WHERE id = @id", new { id });
    }
}
