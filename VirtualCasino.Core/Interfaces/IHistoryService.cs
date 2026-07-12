using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Interfaces
{
    public interface IHistoryService
    {
        Task<GameSession> RecordSessionAsync(int playerId, GameType gameType, decimal bet, decimal win, SessionResult result, string? details = null);
        Task<IEnumerable<GameSession>> GetSessionsAsync(int playerId, int page = 1, int pageSize = 20);
        Task<PlayerStats> GetStatsAsync(int playerId);
    }

    public class PlayerStats
    {
        public int TotalGames { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Pushes { get; set; }
        public decimal TotalWon { get; set; }
        public decimal TotalLost { get; set; }
        public decimal NetProfit => TotalWon - TotalLost;
        public decimal WinRate => TotalGames > 0 ? (decimal)Wins / TotalGames * 100 : 0;
        public decimal BiggestWin { get; set; }
        public GameType? FavoriteGame { get; set; }
    }
}
