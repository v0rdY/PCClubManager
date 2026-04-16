using PCClubManager.Data;
using PCClubManager.Forms;

namespace PCClubManager;

static class Program
{
    [STAThread]
    static async Task Main()
    {
        ApplicationConfiguration.Initialize();

        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pcclub.db");
        DatabaseManager.Initialize(dbPath);

        try
        {
            await DatabaseManager.EnsureDatabaseCreated();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Ошибка инициализации базы данных:\n\n{ex.Message}",
                "Ошибка БД",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        while (true)
        {
            using var loginForm = new LoginForm();
            if (loginForm.ShowDialog() != DialogResult.OK)
                break;

            using var mainForm = new MainForm();
            var result = mainForm.ShowDialog();

            if (result != DialogResult.Retry)
                break;
        }
    }
}
