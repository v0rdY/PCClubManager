namespace PCClubManager.WPF.Models;

public enum ComputerStatus
{
    Free,
    Occupied,
    Maintenance,
    Reserved
}

public class Computer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ZoneId { get; set; }
    public ComputerStatus Status { get; set; }
    public string? Specs { get; set; }
    public string? IpAddress { get; set; }

    // Navigation
    public string? ZoneName { get; set; }
    public string? ZoneColor { get; set; }
    public string? CurrentUser { get; set; }
    public DateTime? SessionEnd { get; set; }
}
