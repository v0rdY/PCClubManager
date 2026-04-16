using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data.Repositories;

public class UserRepository
{
    public async Task<User?> GetByUsername(string username)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM users WHERE username = @username AND is_active = 1",
            new { username });
    }

    public async Task<User?> GetById(int id)
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM users WHERE id = @id", new { id });
    }

    public async Task<IEnumerable<User>> GetAll()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<User>(
            "SELECT * FROM users ORDER BY role DESC, full_name");
    }

    public async Task<IEnumerable<User>> GetClients()
    {
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<User>(
            "SELECT * FROM users WHERE role = 0 AND is_active = 1 ORDER BY full_name");
    }

    public async Task<IEnumerable<User>> SearchClients(string query)
    {
        var trim = query.Trim();
        if (trim.Length == 0) return Array.Empty<User>();

        using var conn = DatabaseManager.GetConnection();
        var like = $"%{trim}%";
        var is4 = trim.Length == 4 && trim.All(char.IsDigit) ? 1 : 0;

        return await conn.QueryAsync<User>(@"
            SELECT * FROM users
            WHERE role = 0 AND is_active = 1
              AND (
                username LIKE @like OR full_name LIKE @like OR phone LIKE @like
                OR (@is4 = 1 AND replace(replace(replace(trim(coalesce(phone,'')), ' ', ''), '-', ''), '+', '') LIKE '%' || @trim)
              )
            ORDER BY full_name",
            new { like, is4, trim });
    }

    /// <summary>Последнее посещение (сеанс) по каждому user_id.</summary>
    public async Task<Dictionary<int, DateTime?>> GetLastClientVisitsAsync()
    {
        using var conn = DatabaseManager.GetConnection();
        var rows = await conn.QueryAsync<(int user_id, string? last_visit)>(@"
            SELECT user_id, MAX(COALESCE(end_time, start_time)) AS last_visit
            FROM sessions
            GROUP BY user_id");

        var d = new Dictionary<int, DateTime?>();
        foreach (var (uid, lv) in rows)
        {
            if (string.IsNullOrWhiteSpace(lv))
            {
                d[uid] = null;
                continue;
            }

            d[uid] = DateTime.TryParse(lv, out var dt) ? dt : null;
        }

        return d;
    }

    public async Task<int> Create(User user)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO users (username, password_hash, role, full_name, phone, email, balance)
            VALUES (@Username, @PasswordHash, @Role, @FullName, @Phone, @Email, @Balance)", user);
        return await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");
    }

    public async Task Update(User user)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(@"
            UPDATE users SET full_name = @FullName, phone = @Phone, email = @Email,
                             role = @Role, is_active = @IsActive
            WHERE id = @Id", user);
    }

    public async Task UpdateBalance(int userId, decimal newBalance)
    {
        using var conn = DatabaseManager.GetConnection();
        await conn.ExecuteAsync(
            "UPDATE users SET balance = @balance WHERE id = @userId",
            new { userId, balance = newBalance });
    }
}
