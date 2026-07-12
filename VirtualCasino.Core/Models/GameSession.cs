namespace VirtualCasino.Core.Models
{
    public enum GameType
    {
        Blackjack,
        Poker,
        Roulette
    }

    public enum SessionResult
    {
        Win,
        Loss,
        Push
    }

    public class GameSession
    {
        public int Id { get; set; }
        public int PlayerId { get; set; }
        public GameType GameType { get; set; }
        public decimal BetAmount { get; set; }
        public decimal WinAmount { get; set; }
        public decimal NetResult { get; set; }
        public SessionResult Result { get; set; }
        public string? Details { get; set; }
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow;
        public Player Player { get; set; } = null!;
    }
}