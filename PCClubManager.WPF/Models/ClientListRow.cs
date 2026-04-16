using System.Globalization;

namespace PCClubManager.WPF.Models;

/// <summary>Строка списка клиентов (вкладка «Клиенты», стиль SmartShell).</summary>
public sealed class ClientListRow
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public int Id { get; init; }
    public string Username { get; init; } = "";
    public string Phone { get; init; } = "";
    public decimal Balance { get; init; }
    public DateTime? LastVisit { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsActive { get; init; }

    public string DiscountText => "0%";
    public string GroupText => "—";
    public string BonusText => "0";
    public string StatusLabel => IsActive ? "Активен" : "Неактивен";

    public string LastVisitText =>
        LastVisit == null ? "—" : LastVisit.Value.ToString("d MMM HH:mm", Ru);

    public string RegistrationText => CreatedAt.ToString("d MMMM yyyy HH:mm", Ru);

    public string AvatarLetter
    {
        get
        {
            if (string.IsNullOrEmpty(Username)) return "?";
            var c = Username.Trim()[0];
            return char.ToUpperInvariant(c).ToString();
        }
    }

    public static ClientListRow FromUser(User u, DateTime? lastVisit) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Phone = u.Phone ?? "",
        Balance = u.Balance,
        LastVisit = lastVisit,
        CreatedAt = u.CreatedAt,
        IsActive = u.IsActive
    };
}
