using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Services;

public class BalanceService
{
    private readonly UserRepository _users = new();
    private readonly TransactionRepository _transactions = new();

    public async Task<User?> FindClient(string query)
    {
        var results = await _users.SearchClients(query);
        return results.FirstOrDefault();
    }

    public async Task<IEnumerable<User>> SearchClients(string query)
    {
        return await _users.SearchClients(query);
    }

    public async Task Deposit(int userId, decimal amount, PaymentMethod method)
    {
        if (amount <= 0) throw new Exception("Сумма должна быть больше 0");

        var user = await _users.GetById(userId)
            ?? throw new Exception("Пользователь не найден");

        await _users.UpdateBalance(userId, user.Balance + amount);

        string methodName = method switch
        {
            PaymentMethod.Cash => "наличные",
            PaymentMethod.Card => "карта",
            PaymentMethod.SBP => "СБП",
            _ => "другое"
        };

        int? adminId = method == PaymentMethod.SBP ? null : AppState.CurrentUser?.Id;

        await _transactions.Create(new Transaction
        {
            UserId = userId,
            Amount = (double)amount,
            Type = TransactionType.Deposit,
            PaymentMethod = method,
            Description = $"Пополнение ({methodName})",
            AdminId = adminId,
            ShiftId = AppState.CurrentShift?.Id
        });
    }

    public async Task<IEnumerable<Transaction>> GetHistory(int userId)
    {
        return await _transactions.GetByUser(userId);
    }
}
