namespace VirtualCasino.Core.Models
{
    public class Player
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public decimal Balance { get; set; } = 1000m;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastLoginAt { get; set; } = DateTime.UtcNow;
        public ICollection<GameSession> GameSessions { get; set; } = new List<GameSession>();
        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public string FullName => $"{FirstName} {LastName}";
        public int Age => (int)((DateTime.Today - DateOfBirth.Date).TotalDays / 365.25);
    }
}