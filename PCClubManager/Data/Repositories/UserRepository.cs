using Dapper;
using PCClubManager.Models;

namespace PCClubManager.Data.Repositories;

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
        using var conn = DatabaseManager.GetConnection();
        return await conn.QueryAsync<User>(@"
            SELECT * FROM users 
            WHERE role = 0 AND is_active = 1
              AND (username LIKE @q OR phone LIKE @phoneSuffix OR full_name LIKE @q)
            ORDER BY full_name",
            new { q = $"%{query}%", phoneSuffix = $"%{query}" });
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
