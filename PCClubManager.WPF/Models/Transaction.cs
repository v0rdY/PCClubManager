namespace PCClubManager.WPF.Models;

public enum TransactionType
{
    Deposit,
    SessionPayment,
    Purchase
}

public enum PaymentMethod
{
    Cash,
    Card,
    SBP
}

public class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public double Amount { get; set; }
    public TransactionType Type { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string? Description { get; set; }
    public int? AdminId { get; set; }
    public int? ShiftId { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation
    public string? UserName { get; set; }
    public string? AdminName { get; set; }
}
