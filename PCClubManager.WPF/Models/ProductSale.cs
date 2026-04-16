namespace PCClubManager.WPF.Models;

public class ProductSale
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int? UserId { get; set; }
    public int Quantity { get; set; }
    public double TotalPrice { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public int? AdminId { get; set; }
    public int? ShiftId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation
    public string? ProductName { get; set; }
    public string? UserName { get; set; }
}
