namespace PCClubManager.WPF.Models;

public class Tariff
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ZoneId { get; set; }
    public decimal PricePerHour { get; set; }
    public bool IsNight { get; set; }
    public string? NightStart { get; set; }
    public string? NightEnd { get; set; }
    public int? PackageHours { get; set; }
    public decimal? PackagePrice { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation
    public string? ZoneName { get; set; }

    public string DisplayName =>
        PackageHours.HasValue
            ? $"{Name} ({PackageHours}ч — {PackagePrice:N0}₽)"
            : $"{Name} ({PricePerHour:N0}₽/ч)";
}
