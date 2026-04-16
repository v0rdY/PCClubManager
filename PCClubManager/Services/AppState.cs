using PCClubManager.Models;

namespace PCClubManager.Services;

public static class AppState
{
    public static User? CurrentUser { get; set; }
    public static Shift? CurrentShift { get; set; }

    public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public static bool IsOperator => CurrentUser?.Role == UserRole.Operator;
    public static bool IsClient => CurrentUser?.Role == UserRole.Client;
    public static bool IsStaff => IsAdmin || IsOperator;
}
