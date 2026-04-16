using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class InventoryRepository
{
    public async Task<IEnumerable<InventoryItem>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<InventoryItem>(@"
            SELECT i.*, c.name AS ComputerName FROM inventory i
            LEFT JOIN computers c ON c.id = i.computer_id
            ORDER BY i.category, i.name");
    }

    public async Task<int> Create(InventoryItem item)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO inventory (name, category, computer_id, serial_number, status, purchase_date, notes)
            VALUES (@Name, @Category, @ComputerId, @SerialNumber, @Status, @PurchaseDate, @Notes)", item);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(InventoryItem item)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE inventory SET name = @Name, category = @Category, computer_id = @ComputerId,
                                 serial_number = @SerialNumber, status = @Status,
                                 purchase_date = @PurchaseDate, notes = @Notes
            WHERE id = @Id", item);
    }

    public async Task Delete(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync("DELETE FROM inventory WHERE id = @id", new { id });
    }
}
