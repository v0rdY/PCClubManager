namespace PCClubManager.WPF.Models;

public class Shift
{
    public int Id { get; set; }
    public int AdminId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation
    public string? AdminName { get; set; }

    // Revenue by payment method (only deposits — real money in)
    public decimal CashRevenue { get; set; }
    public decimal CardRevenue { get; set; }
    public decimal SbpRevenue { get; set; }

    // Revenue by category
    public decimal DepositRevenue { get; set; }
    public decimal ShopRevenue { get; set; }

    // Spent from deposit (session payments + purchases from balance — already counted at deposit time)
    public decimal DepositSpent { get; set; }

    // Real revenue = only money that came in (deposits + direct cash/card shop sales)
    public decimal TotalRevenue => CashRevenue + CardRevenue + SbpRevenue;

    public string Duration
    {
        get
        {
            var elapsed = (EndTime ?? DateTime.Now) - StartTime;
            return $"{(int)elapsed.TotalHours:D2}:{elapsed.Minutes:D2}";
        }
    }
}
