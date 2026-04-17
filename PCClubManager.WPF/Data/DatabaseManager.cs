using System.Data;
using Microsoft.Data.Sqlite;
using Dapper;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Data;

public class DateTimeHandler : SqlMapper.TypeHandler<DateTime>
{
    public override void SetValue(IDbDataParameter parameter, DateTime value)
    {
        parameter.Value = value.ToString("yyyy-MM-dd HH:mm:ss");
    }

    public override DateTime Parse(object value)
    {
        if (value is DateTime dt) return dt;
        if (DateTime.TryParse(value?.ToString(), out var parsed)) return parsed;
        return DateTime.MinValue;
    }
}

public class NullableDateTimeHandler : SqlMapper.TypeHandler<DateTime?>
{
    public override void SetValue(IDbDataParameter parameter, DateTime? value)
    {
        parameter.Value = value?.ToString("yyyy-MM-dd HH:mm:ss") ?? (object)DBNull.Value;
    }

    public override DateTime? Parse(object value)
    {
        if (value == null || value is DBNull) return null;
        if (value is DateTime dt) return dt;
        if (DateTime.TryParse(value.ToString(), out var parsed)) return parsed;
        return null;
    }
}

public static class DatabaseManager
{
    private static string _connectionString = string.Empty;

    public static void Initialize(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateTimeHandler());
        SqlMapper.AddTypeHandler(new NullableDateTimeHandler());
    }

    public static SqliteConnection GetConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();
        return conn;
    }

    public static async Task EnsureDatabaseCreated()
    {
        await CreateSchema();
        await SeedData();
        await BackfillShiftsIfEmpty();
    }

    private static async Task BackfillShiftsIfEmpty()
    {
        using var conn = GetConnection();
        var shiftCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM shifts");
        if (shiftCount > 0) return;

        var adminId = await conn.QueryFirstOrDefaultAsync<int?>(@"
            SELECT id FROM users WHERE role >= @op ORDER BY role DESC, id LIMIT 1",
            new { op = (int)UserRole.Operator });
        if (adminId is null || adminId < 1) return;

        for (var day = 7; day >= 1; day--)
        {
            var date = DateTime.Today.AddDays(-day);
            var shiftStart = date.AddHours(10);
            var shiftEnd = date.AddHours(22);
            await conn.ExecuteAsync(
                "INSERT INTO shifts (admin_id, start_time, end_time, is_active) VALUES (@a, @s, @e, 0)",
                new
                {
                    a = adminId.Value,
                    s = shiftStart.ToString("yyyy-MM-dd HH:mm:ss"),
                    e = shiftEnd.ToString("yyyy-MM-dd HH:mm:ss")
                });
        }
    }

    private static async Task CreateSchema()
    {
        using var conn = GetConnection();

        await conn.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS zones (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                description TEXT,
                hourly_rate REAL NOT NULL,
                color TEXT DEFAULT '#3498db'
            );

            CREATE TABLE IF NOT EXISTS users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                username TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                role INTEGER NOT NULL DEFAULT 0,
                full_name TEXT NOT NULL,
                phone TEXT NOT NULL DEFAULT '',
                email TEXT,
                balance REAL NOT NULL DEFAULT 0,
                created_at TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                is_active INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS computers (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                zone_id INTEGER NOT NULL REFERENCES zones(id),
                status INTEGER NOT NULL DEFAULT 0,
                specs TEXT,
                ip_address TEXT
            );

            CREATE TABLE IF NOT EXISTS tariffs (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                zone_id INTEGER NOT NULL REFERENCES zones(id),
                price_per_hour REAL NOT NULL,
                is_night INTEGER NOT NULL DEFAULT 0,
                night_start TEXT,
                night_end TEXT,
                package_hours INTEGER,
                package_price REAL,
                is_active INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS shifts (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                admin_id INTEGER NOT NULL REFERENCES users(id),
                start_time TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                end_time TEXT,
                is_active INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS sessions (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                user_id INTEGER NOT NULL REFERENCES users(id),
                computer_id INTEGER NOT NULL REFERENCES computers(id),
                tariff_id INTEGER NOT NULL REFERENCES tariffs(id),
                start_time TEXT NOT NULL DEFAULT (datetime('now','localtime')),
                end_time TEXT,
                total_cost REAL NOT NULL DEFAULT 0,
                status INTEGER NOT NULL DEFAULT 0,
                shift_id INTEGER REFERENCES shifts(id)
            );

            CREATE TABLE IF NOT EXISTS transactions (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                user_id INTEGER NOT NULL REFERENCES users(id),
                amount REAL NOT NULL,
                type INTEGER NOT NULL,
                payment_method INTEGER NOT NULL DEFAULT 0,
                description TEXT,
                admin_id INTEGER REFERENCES users(id),
                shift_id INTEGER REFERENCES shifts(id),
                created_at TEXT NOT NULL DEFAULT (datetime('now','localtime'))
            );

            CREATE TABLE IF NOT EXISTS products (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                category TEXT NOT NULL DEFAULT 'Другое',
                price REAL NOT NULL,
                stock_quantity INTEGER NOT NULL DEFAULT 0,
                is_available INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS product_sales (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                product_id INTEGER NOT NULL REFERENCES products(id),
                user_id INTEGER REFERENCES users(id),
                quantity INTEGER NOT NULL DEFAULT 1,
                total_price REAL NOT NULL,
                payment_method INTEGER NOT NULL DEFAULT 0,
                admin_id INTEGER REFERENCES users(id),
                shift_id INTEGER REFERENCES shifts(id),
                created_at TEXT NOT NULL DEFAULT (datetime('now','localtime'))
            );

            CREATE TABLE IF NOT EXISTS inventory (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                name TEXT NOT NULL,
                category TEXT NOT NULL,
                computer_id INTEGER REFERENCES computers(id),
                serial_number TEXT,
                status INTEGER NOT NULL DEFAULT 0,
                purchase_date TEXT,
                notes TEXT
            );
        ");
    }

    private static async Task SeedData()
    {
        using var conn = GetConnection();

        var userCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM users");
        if (userCount == 0)
        {
            var adminHash = BCrypt.Net.BCrypt.HashPassword("admin123");
            var operatorHash = BCrypt.Net.BCrypt.HashPassword("oper123");

            await conn.ExecuteAsync(
                "INSERT INTO users (username, password_hash, role, full_name, phone) VALUES (@Username, @PasswordHash, @Role, @FullName, @Phone)",
                new { Username = "admin", PasswordHash = adminHash, Role = 2, FullName = "Администратор", Phone = "+79991234567" });

            await conn.ExecuteAsync(
                "INSERT INTO users (username, password_hash, role, full_name, phone) VALUES (@Username, @PasswordHash, @Role, @FullName, @Phone)",
                new { Username = "operator", PasswordHash = operatorHash, Role = 1, FullName = "Оператор Иван", Phone = "+79997654321" });
        }

        var zoneCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM zones");
        if (zoneCount > 0) return;

        await conn.ExecuteAsync(@"
            INSERT INTO zones (name, description, hourly_rate, color) VALUES
            ('Standard', 'Стандартная зона', 100, '#3498db'),
            ('VIP', 'VIP зона с топовым железом', 180, '#f39c12'),
            ('PS Zone', 'PlayStation 5', 200, '#e74c3c'),
            ('Lounge', 'Зона отдыха / стримерская', 250, '#9b59b6');
        ");

        await conn.ExecuteAsync(@"
            INSERT INTO computers (name, zone_id, status, specs) VALUES
            ('PC-01', 1, 0, 'i5-12400F / RTX 3060 / 16GB'),
            ('PC-02', 1, 0, 'i5-12400F / RTX 3060 / 16GB'),
            ('PC-03', 1, 0, 'i5-12400F / RTX 3060 / 16GB'),
            ('PC-04', 1, 0, 'i5-12400F / RTX 3060 / 16GB'),
            ('PC-05', 1, 0, 'i5-12400F / RTX 3060 / 16GB'),
            ('PC-06', 1, 0, 'i5-13600KF / RTX 4060 / 16GB'),
            ('PC-07', 1, 0, 'i5-13600KF / RTX 4060 / 16GB'),
            ('PC-08', 1, 0, 'i5-13600KF / RTX 4060 / 16GB'),
            ('VIP-01', 2, 0, 'i7-13700K / RTX 4070Ti / 32GB'),
            ('VIP-02', 2, 0, 'i7-13700K / RTX 4070Ti / 32GB'),
            ('VIP-03', 2, 0, 'i7-13700K / RTX 4070Ti / 32GB'),
            ('VIP-04', 2, 0, 'i7-13700K / RTX 4070Ti / 32GB'),
            ('VIP-05', 2, 0, 'i9-13900K / RTX 4080 / 32GB'),
            ('PS-01', 3, 0, 'PlayStation 5 / DualSense'),
            ('PS-02', 3, 0, 'PlayStation 5 / DualSense'),
            ('PS-03', 3, 0, 'PlayStation 5 / DualSense'),
            ('PS-04', 3, 0, 'PlayStation 5 / DualSense'),
            ('LNG-01', 4, 0, 'i9-14900K / RTX 4090 / 64GB / StreamDeck'),
            ('LNG-02', 4, 0, 'i9-14900K / RTX 4090 / 64GB / StreamDeck'),
            ('LNG-03', 4, 0, 'i9-14900K / RTX 4090 / 64GB / StreamDeck');
        ");

        await conn.ExecuteAsync(@"
            INSERT INTO tariffs (name, zone_id, price_per_hour, is_night, night_start, night_end, package_hours, package_price) VALUES
            ('Стандарт', 1, 100, 0, NULL, NULL, NULL, NULL),
            ('Стандарт Ночной', 1, 70, 1, '23:00', '08:00', NULL, NULL),
            ('Стандарт 3ч', 1, 80, 0, NULL, NULL, 3, 240),
            ('Стандарт 5ч', 1, 75, 0, NULL, NULL, 5, 375),
            ('VIP', 2, 180, 0, NULL, NULL, NULL, NULL),
            ('VIP Ночной', 2, 130, 1, '23:00', '08:00', NULL, NULL),
            ('VIP 3ч', 2, 150, 0, NULL, NULL, 3, 450),
            ('PS', 3, 200, 0, NULL, NULL, NULL, NULL),
            ('PS 2ч', 3, 180, 0, NULL, NULL, 2, 360),
            ('Lounge', 4, 250, 0, NULL, NULL, NULL, NULL),
            ('Lounge 3ч', 4, 220, 0, NULL, NULL, 3, 660);
        ");

        await conn.ExecuteAsync(@"
            INSERT INTO products (name, category, price, stock_quantity) VALUES
            ('Coca-Cola 0.5', 'Напитки', 120, 30),
            ('Pepsi 0.5', 'Напитки', 120, 25),
            ('Вода 0.5', 'Напитки', 60, 40),
            ('Red Bull 0.25', 'Напитки', 180, 20),
            ('Monster 0.5', 'Напитки', 170, 15),
            ('Сок Rich 1л', 'Напитки', 150, 10),
            ('Чай в стакане', 'Напитки', 50, 99),
            ('Кофе', 'Напитки', 80, 99),
            ('Сникерс', 'Снеки', 90, 30),
            ('Lay''s 80г', 'Снеки', 110, 25),
            ('Doritos 100г', 'Снеки', 130, 20),
            ('Лапша Доширак', 'Снеки', 70, 35),
            ('Шоколадка Alpen Gold', 'Снеки', 100, 20),
            ('Пицца порция', 'Еда', 250, 10),
            ('Хот-дог', 'Еда', 150, 15);
        ");

        await SeedClients(conn);
        await SeedInventory(conn);
        await SeedHistory(conn);
    }

    private static async Task SeedClients(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("client123");

        string[] names = [
            "Алексей Смирнов", "Дмитрий Козлов", "Максим Иванов", "Артём Новиков",
            "Кирилл Морозов", "Даниил Волков", "Егор Соловьёв", "Иван Лебедев",
            "Михаил Фёдоров", "Никита Попов", "Андрей Кузнецов", "Роман Петров",
            "Сергей Васильев", "Тимур Зайцев", "Влад Павлов", "Олег Семёнов",
            "Степан Голубев", "Денис Виноградов", "Илья Богданов", "Павел Воробьёв",
            "Марк Щербаков", "Глеб Медведев", "Тимофей Орлов", "Лев Комаров",
            "Матвей Макаров", "Ярослав Андреев", "Александр Ковалёв", "Владислав Ильин",
            "Фёдор Гусев", "Руслан Титов"
        ];
        string[] logins = [
            "alex_s", "dima_k", "max_iv", "artem_n", "kirill_m", "daniil_v",
            "egor_s", "ivan_l", "misha_f", "nikita_p", "andrey_k", "roma_pet",
            "sergey_v", "timur_z", "vlad_p", "oleg_s", "stepan_g", "denis_v",
            "ilya_b", "pavel_v", "mark_sh", "gleb_m", "timofey_o", "lev_k",
            "matvey_m", "yarik_a", "sasha_k", "vladik_i", "fedor_g", "ruslan_t"
        ];
        string[] phones = [
            "+79101234501", "+79101234502", "+79101234503", "+79101234504",
            "+79101234505", "+79101234506", "+79101234507", "+79101234508",
            "+79101234509", "+79101234510", "+79101234511", "+79101234512",
            "+79101234513", "+79101234514", "+79101234515", "+79101234516",
            "+79101234517", "+79101234518", "+79101234519", "+79101234520",
            "+79101234521", "+79101234522", "+79101234523", "+79101234524",
            "+79101234525", "+79101234526", "+79101234527", "+79101234528",
            "+79101234529", "+79101234530"
        ];

        var rnd = new Random(42);
        for (int i = 0; i < 30; i++)
        {
            decimal balance = rnd.Next(0, 30) * 50;
            await conn.ExecuteAsync(
                "INSERT INTO users (username, password_hash, role, full_name, phone, balance) VALUES (@u, @p, 0, @n, @ph, @b)",
                new { u = logins[i], p = hash, n = names[i], ph = phones[i], b = balance });
        }
    }

    private static async Task SeedInventory(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        await conn.ExecuteAsync(@"
            INSERT INTO inventory (name, category, computer_id, serial_number, status, purchase_date) VALUES
            ('ASUS VG249Q 144Hz', 'Монитор', 1, 'MON-2024-001', 0, '2024-01-15'),
            ('ASUS VG249Q 144Hz', 'Монитор', 2, 'MON-2024-002', 0, '2024-01-15'),
            ('ASUS VG249Q 144Hz', 'Монитор', 3, 'MON-2024-003', 0, '2024-01-15'),
            ('ASUS VG27AQ 165Hz', 'Монитор', 9, 'MON-2024-010', 0, '2024-02-10'),
            ('ASUS VG27AQ 165Hz', 'Монитор', 10, 'MON-2024-011', 0, '2024-02-10'),
            ('ASUS ROG XG27AQ 170Hz', 'Монитор', 18, 'MON-2024-020', 0, '2024-03-05'),
            ('HyperX Alloy Origins', 'Клавиатура', 1, 'KB-2024-001', 0, '2024-01-15'),
            ('HyperX Alloy Origins', 'Клавиатура', 2, 'KB-2024-002', 0, '2024-01-15'),
            ('SteelSeries Apex Pro', 'Клавиатура', 9, 'KB-2024-010', 0, '2024-02-10'),
            ('SteelSeries Apex Pro', 'Клавиатура', 10, 'KB-2024-011', 0, '2024-02-10'),
            ('Razer Huntsman V2', 'Клавиатура', 18, 'KB-2024-020', 0, '2024-03-05'),
            ('Logitech G Pro X Superlight', 'Мышь', 1, 'MS-2024-001', 0, '2024-01-15'),
            ('Logitech G Pro X Superlight', 'Мышь', 2, 'MS-2024-002', 0, '2024-01-15'),
            ('Logitech G Pro X Superlight', 'Мышь', 3, 'MS-2024-003', 1, '2024-01-15'),
            ('Razer DeathAdder V3', 'Мышь', 9, 'MS-2024-010', 0, '2024-02-10'),
            ('Razer Viper V2 Pro', 'Мышь', 18, 'MS-2024-020', 0, '2024-03-05'),
            ('HyperX Cloud II', 'Наушники', 1, 'HS-2024-001', 0, '2024-01-15'),
            ('HyperX Cloud II', 'Наушники', 2, 'HS-2024-002', 0, '2024-01-15'),
            ('HyperX Cloud II', 'Наушники', 3, 'HS-2024-003', 0, '2024-01-15'),
            ('SteelSeries Arctis 7+', 'Наушники', 9, 'HS-2024-010', 0, '2024-02-10'),
            ('SteelSeries Arctis 7+', 'Наушники', 10, 'HS-2024-011', 1, '2024-02-10'),
            ('Razer BlackShark V2 Pro', 'Наушники', 18, 'HS-2024-020', 0, '2024-03-05'),
            ('DualSense Wireless', 'Геймпад', 14, 'GP-2024-001', 0, '2024-01-20'),
            ('DualSense Wireless', 'Геймпад', 15, 'GP-2024-002', 0, '2024-01-20'),
            ('DualSense Wireless', 'Геймпад', 16, 'GP-2024-003', 0, '2024-01-20'),
            ('DualSense Wireless', 'Геймпад', 17, 'GP-2024-004', 2, '2024-01-20'),
            ('AeroCool Crown', 'Кресло', 1, 'CH-2024-001', 0, '2024-01-10'),
            ('AeroCool Crown', 'Кресло', 9, 'CH-2024-010', 0, '2024-01-10'),
            ('Cougar Armor Titan', 'Кресло', 18, 'CH-2024-020', 0, '2024-01-10'),
            ('Elgato Stream Deck MK.2', 'Другое', 18, 'SD-2024-001', 0, '2024-03-05');
        ");
    }

    private static async Task SeedHistory(Microsoft.Data.Sqlite.SqliteConnection conn)
    {
        var rnd = new Random(123);
        int adminId = 1;

        // 7 days of history
        for (int day = 7; day >= 1; day--)
        {
            var date = DateTime.Today.AddDays(-day);

            // Create a shift for each day
            var shiftStart = date.AddHours(10);
            var shiftEnd = date.AddHours(22);
            await conn.ExecuteAsync(
                "INSERT INTO shifts (admin_id, start_time, end_time, is_active) VALUES (@a, @s, @e, 0)",
                new { a = adminId, s = shiftStart.ToString("yyyy-MM-dd HH:mm:ss"), e = shiftEnd.ToString("yyyy-MM-dd HH:mm:ss") });
            var shiftId = await conn.ExecuteScalarAsync<int>("SELECT last_insert_rowid()");

            // 8-15 sessions per day
            int sessionCount = rnd.Next(8, 16);
            for (int s = 0; s < sessionCount; s++)
            {
                int clientId = rnd.Next(3, 33); // client IDs 3-32
                int pcId = rnd.Next(1, 21);
                int tariffId = rnd.Next(1, 12);
                int hours = rnd.Next(1, 5);
                decimal cost = rnd.Next(1, 6) * 100;

                var sessStart = date.AddHours(rnd.Next(10, 20)).AddMinutes(rnd.Next(0, 60));
                var sessEnd = sessStart.AddHours(hours);

                await conn.ExecuteAsync(
                    "INSERT INTO sessions (user_id, computer_id, tariff_id, start_time, end_time, total_cost, status, shift_id) VALUES (@u, @c, @t, @st, @en, @co, 1, @sh)",
                    new
                    {
                        u = clientId, c = pcId, t = tariffId,
                        st = sessStart.ToString("yyyy-MM-dd HH:mm:ss"),
                        en = sessEnd.ToString("yyyy-MM-dd HH:mm:ss"),
                        co = (double)cost, sh = shiftId
                    });

                // Session payment transaction
                await conn.ExecuteAsync(
                    "INSERT INTO transactions (user_id, amount, type, payment_method, description, shift_id, created_at) VALUES (@u, @a, 1, 0, @d, @sh, @t)",
                    new
                    {
                        u = clientId, a = (double)cost, d = $"Сессия ({hours}ч)",
                        sh = shiftId, t = sessEnd.ToString("yyyy-MM-dd HH:mm:ss")
                    });
            }

            // 5-12 deposits per day
            int depositCount = rnd.Next(5, 13);
            for (int d = 0; d < depositCount; d++)
            {
                int clientId = rnd.Next(3, 33);
                decimal amount = rnd.Next(1, 11) * 100;
                int method = rnd.Next(0, 3); // 0=cash, 1=card, 2=sbp
                string methodName = method switch { 0 => "наличные", 1 => "карта", _ => "СБП" };
                var time = date.AddHours(rnd.Next(10, 22)).AddMinutes(rnd.Next(0, 60));

                await conn.ExecuteAsync(
                    "INSERT INTO transactions (user_id, amount, type, payment_method, description, admin_id, shift_id, created_at) VALUES (@u, @a, 0, @m, @d, @adm, @sh, @t)",
                    new
                    {
                        u = clientId, a = (double)amount, m = method,
                        d = $"Пополнение ({methodName})",
                        adm = method == 2 ? (int?)null : adminId,
                        sh = shiftId,
                        t = time.ToString("yyyy-MM-dd HH:mm:ss")
                    });
            }

            // 3-8 product sales per day
            int saleCount = rnd.Next(3, 9);
            for (int p = 0; p < saleCount; p++)
            {
                int productId = rnd.Next(1, 16);
                int clientId = rnd.Next(3, 33);
                int qty = rnd.Next(1, 3);
                decimal price = rnd.Next(5, 25) * 10;
                var time = date.AddHours(rnd.Next(10, 22)).AddMinutes(rnd.Next(0, 60));

                await conn.ExecuteAsync(
                    "INSERT INTO product_sales (product_id, user_id, quantity, total_price, payment_method, admin_id, shift_id, created_at) VALUES (@pid, @uid, @q, @tp, 0, @adm, @sh, @t)",
                    new
                    {
                        pid = productId, uid = clientId, q = qty, tp = (double)price,
                        adm = adminId, sh = shiftId,
                        t = time.ToString("yyyy-MM-dd HH:mm:ss")
                    });
            }
        }
    }
}
