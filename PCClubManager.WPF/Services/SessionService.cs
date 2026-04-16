using PCClubManager.WPF.Data.Repositories;
using PCClubManager.WPF.Models;

namespace PCClubManager.WPF.Services;

public class SessionService
{
    private readonly SessionRepository _sessions = new();
    private readonly ComputerRepository _computers = new();
    private readonly UserRepository _users = new();
    private readonly TransactionRepository _transactions = new();
    private readonly TariffRepository _tariffs = new();

    public async Task<Session> StartSession(int userId, int computerId, int tariffId)
    {
        var tariff = await _tariffs.GetById(tariffId)
            ?? throw new Exception("Тариф не найден");

        var user = await _users.GetById(userId)
            ?? throw new Exception("Пользователь не найден");

        DateTime? endTime = null;
        decimal preCost = 0;

        if (tariff.PackageHours.HasValue)
        {
            endTime = DateTime.Now.AddHours(tariff.PackageHours.Value);
            preCost = tariff.PackagePrice ?? tariff.PricePerHour * tariff.PackageHours.Value;
        }

        if (user.Balance < preCost && preCost > 0)
            throw new Exception($"Недостаточно средств. Баланс: {user.Balance:N0}₽, нужно: {preCost:N0}₽");

        var session = new Session
        {
            UserId = userId,
            ComputerId = computerId,
            TariffId = tariffId,
            StartTime = DateTime.Now,
            EndTime = endTime,
            TotalCost = preCost,
            Status = SessionStatus.Active,
            ShiftId = AppState.CurrentShift?.Id
        };

        session.Id = await _sessions.Create(session);
        await _computers.UpdateStatus(computerId, ComputerStatus.Occupied);

        return session;
    }

    public async Task<decimal> StopSession(int sessionId)
    {
        var activeSessions = await _sessions.GetActive();
        var session = activeSessions.FirstOrDefault(s => s.Id == sessionId)
            ?? throw new Exception("Сессия не найдена");

        var tariff = await _tariffs.GetById(session.TariffId)
            ?? throw new Exception("Тариф не найден");

        var elapsed = DateTime.Now - session.StartTime;
        decimal cost;

        if (tariff.PackageHours.HasValue && tariff.PackagePrice.HasValue)
        {
            cost = tariff.PackagePrice.Value;
        }
        else
        {
            var hours = (decimal)elapsed.TotalHours;
            cost = Math.Ceiling(hours * 2) / 2 * tariff.PricePerHour; // round up to 30 min
        }

        await _sessions.Complete(sessionId, cost);
        await _computers.UpdateStatus(session.ComputerId, ComputerStatus.Free);

        var user = await _users.GetById(session.UserId);
        if (user != null)
        {
            await _users.UpdateBalance(user.Id, user.Balance - cost);
            await _transactions.Create(new Transaction
            {
                UserId = user.Id,
                Amount = (double)cost,
                Type = TransactionType.SessionPayment,
                PaymentMethod = PaymentMethod.Cash,
                Description = $"Оплата сессии ({session.ComputerName ?? "ПК"}, {elapsed:hh\\:mm})",
                ShiftId = AppState.CurrentShift?.Id
            });
        }

        return cost;
    }

    public async Task CancelSession(int sessionId)
    {
        var activeSessions = await _sessions.GetActive();
        var session = activeSessions.FirstOrDefault(s => s.Id == sessionId)
            ?? throw new Exception("Сессия не найдена");

        await _sessions.Cancel(sessionId);
        await _computers.UpdateStatus(session.ComputerId, ComputerStatus.Free);
    }
}
