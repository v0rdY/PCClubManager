using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class TariffRepository
{
    public async Task<IEnumerable<Tariff>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Tariff>(@"
            SELECT t.*, z.name AS ZoneName FROM tariffs t
            JOIN zones z ON z.id = t.zone_id
            ORDER BY z.id, t.price_per_hour");
    }

    public async Task<IEnumerable<Tariff>> GetByZone(int zoneId)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<Tariff>(@"
            SELECT t.*, z.name AS ZoneName FROM tariffs t
            JOIN zones z ON z.id = t.zone_id
            WHERE t.zone_id = @zoneId AND t.is_active = 1
            ORDER BY t.price_per_hour", new { zoneId });
    }

    public async Task<Tariff?> GetById(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<Tariff>(
            "SELECT * FROM tariffs WHERE id = @id", new { id });
    }

    public async Task<int> Create(Tariff tariff)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO tariffs (name, zone_id, price_per_hour, is_night, night_start, night_end, package_hours, package_price)
            VALUES (@Name, @ZoneId, @PricePerHour, @IsNight, @NightStart, @NightEnd, @PackageHours, @PackagePrice)", tariff);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(Tariff tariff)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE tariffs SET name = @Name, zone_id = @ZoneId, price_per_hour = @PricePerHour,
                               is_night = @IsNight, night_start = @NightStart, night_end = @NightEnd,
                               package_hours = @PackageHours, package_price = @PackagePrice, is_active = @IsActive
            WHERE id = @Id", tariff);
    }

    public async Task Delete(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync("UPDATE tariffs SET is_active = 0 WHERE id = @id", new { id });
    }
}
