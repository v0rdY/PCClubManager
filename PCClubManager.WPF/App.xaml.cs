using System.IO;
using System.Windows;
using PCClubManager.WPF.Data;

namespace PCClubManager.WPF;

public partial class App : Application
{
    private static readonly string LogDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PCClubManager");
    private static readonly string LogPath = Path.Combine(LogDir, "startup.log");

    public App()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, a) =>
        {
            var ex = a.ExceptionObject as Exception;
            var text = ex?.ToString() ?? a.ExceptionObject?.ToString() ?? "unknown";
            TryLog("UNHANDLED (non-UI): " + text);
#if DEBUG
            try { Console.Error.WriteLine(text); } catch { /* ignore */ }
#endif
            try
            {
                MessageBox.Show(
                    "Необработанная ошибка (см. также лог):\n" + text,
                    "PC Club",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch { /* ignore */ }
        };

        TryLog("App() ctor");
#if DEBUG
        try { Console.WriteLine("[PCClubManager] Старт приложения…"); } catch { }
#endif
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        TryLog("OnStartup begin");
        base.OnStartup(e);
        TryLog("OnStartup after base (окно по StartupUri должно создаваться)");

        DispatcherUnhandledException += (_, args) =>
        {
            TryLog("DispatcherUnhandled: " + args.Exception);
#if DEBUG
            try { Console.Error.WriteLine(args.Exception.ToString()); } catch { }
#endif
            try
            {
                MessageBox.Show(
                    $"{args.Exception.Message}\n\n{args.Exception.GetType().FullName}\n{args.Exception.StackTrace}",
                    "Критическая ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch
            {
                // ignore
            }

            args.Handled = true;
        };

        var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pcclub.db");
        DatabaseManager.Initialize(dbPath);
        TryLog("DB init path: " + dbPath);

        _ = InitializeDatabaseAsync();
    }

    private async Task InitializeDatabaseAsync()
    {
        try
        {
            await DatabaseManager.EnsureDatabaseCreated();
            TryLog("EnsureDatabaseCreated OK");
        }
        catch (Exception ex)
        {
            TryLog("EnsureDatabaseCreated FAIL: " + ex);
            await Dispatcher.InvokeAsync(() =>
            {
                MessageBox.Show($"Ошибка БД:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            });
        }
    }

    private static void TryLog(string line)
    {
        try
        {
            Directory.CreateDirectory(LogDir);
            File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {line}\n");
        }
        catch
        {
            // ignore
        }
    }
}
