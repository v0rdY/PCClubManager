namespace PCClubManager.WPF.Models;

public class Zone
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal HourlyRate { get; set; }
    public string Color { get; set; } = "#3498db";
}
