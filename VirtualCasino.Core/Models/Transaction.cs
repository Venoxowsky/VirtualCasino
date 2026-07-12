namespace VirtualCasino.Core.Models
{
    public enum TransactionType
    {
        Deposit,
        Withdrawal,
        Bet,
        Win,
        Refund
    }

    public class Transaction
    {
        public int Id { get; set; }
        public int PlayerId { get; set; }
        public TransactionType Type { get; set; }
        public decimal Amount { get; set; }
        public decimal BalanceAfter { get; set; }
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Player Player { get; set; } = null!;
    }
}