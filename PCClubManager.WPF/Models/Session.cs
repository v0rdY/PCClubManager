namespace PCClubManager.WPF.Models;

public enum SessionStatus
{
    Active,
    Completed,
    Cancelled
}

public class Session
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ComputerId { get; set; }
    public int TariffId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public decimal TotalCost { get; set; }
    public SessionStatus Status { get; set; }
    public int? ShiftId { get; set; }

    // Navigation
    public string? UserName { get; set; }
    public string? ComputerName { get; set; }
    public string? TariffName { get; set; }

    public TimeSpan Elapsed => (EndTime ?? DateTime.Now) - StartTime;

    public string ElapsedFormatted =>
        $"{(int)Elapsed.TotalHours:D2}:{Elapsed.Minutes:D2}:{Elapsed.Seconds:D2}";
}
