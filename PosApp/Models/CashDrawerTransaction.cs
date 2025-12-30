namespace PosApp.Models;

public class CashDrawerTransaction
{
    public int Id { get; set; }
    public string TransactionType { get; set; } = string.Empty; // "Sale" or "Withdrawal"
    public decimal Amount { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

