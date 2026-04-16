namespace PCClubManager.WPF.Models;

public enum InventoryStatus
{
    Ok,
    Broken,
    Repair
}

public class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int? ComputerId { get; set; }
    public string? SerialNumber { get; set; }
    public InventoryStatus Status { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public string? Notes { get; set; }

    // Navigation
    public string? ComputerName { get; set; }
}
