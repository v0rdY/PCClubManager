using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Services;

public class AuthService
{
    private readonly UserRepository _users = new();
    private readonly ShiftRepository _shifts = new();

    public async Task<User?> Login(string username, string password)
    {
        var user = await _users.GetByUsername(username);
        if (user == null) return null;
        if (string.IsNullOrEmpty(user.PasswordHash)) return null;
        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash)) return null;

        AppState.CurrentUser = user;

        if (user.Role >= UserRole.Operator)
        {
            var existingShift = await _shifts.GetActiveByAdmin(user.Id);
            if (existingShift != null)
            {
                AppState.CurrentShift = existingShift;
            }
            else
            {
                var shiftId = await _shifts.StartShift(user.Id);
                AppState.CurrentShift = await _shifts.GetById(shiftId);
            }
        }

        return user;
    }

    public async Task Logout()
    {
        if (AppState.CurrentShift != null)
        {
            await _shifts.EndShift(AppState.CurrentShift.Id);
        }
        AppState.CurrentUser = null;
        AppState.CurrentShift = null;
    }
}
