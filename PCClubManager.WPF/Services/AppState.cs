using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Services;

public static class AppState
{
    public static User? CurrentUser { get; set; }
    public static Shift? CurrentShift { get; set; }

    /// <summary>После перехода на «Клиенты» подставить строку в локальный поиск.</summary>
    public static string? PendingClientSearchQuery { get; set; }

    /// <summary>Показать панель создания клиента на вкладке «Клиенты».</summary>
    public static bool OpenClientCreatePanel { get; set; }

    public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public static bool IsOperator => CurrentUser?.Role == UserRole.Operator;
    public static bool IsClient => CurrentUser?.Role == UserRole.Client;
    public static bool IsStaff => IsAdmin || IsOperator;
}
