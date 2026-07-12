using Microsoft.EntityFrameworkCore;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.Data.Services
{
    public class HistoryService : IHistoryService
    {
        private readonly CasinoDbContext _db;
        public HistoryService(CasinoDbContext db) { _db = db; }

        public async Task<GameSession> RecordSessionAsync(int playerId, GameType gameType,
            decimal bet, decimal win, SessionResult result, string? details = null)
        {
            var session = new GameSession
            {
                PlayerId = playerId,
                GameType = gameType,
                BetAmount = bet,
                WinAmount = win,
                NetResult = win - bet,
                Result = result,
                Details = details,
                PlayedAt = DateTime.UtcNow
            };
            _db.GameSessions.Add(session);
            await _db.SaveChangesAsync();
            return session;
        }

        public async Task<IEnumerable<GameSession>> GetSessionsAsync(int playerId, int page = 1, int pageSize = 20)
        {
            return await _db.GameSessions
                .Where(s => s.PlayerId == playerId)
                .OrderByDescending(s => s.PlayedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<PlayerStats> GetStatsAsync(int playerId)
        {
            var sessions = await _db.GameSessions.Where(s => s.PlayerId == playerId).ToListAsync();
            if (!sessions.Any()) return new PlayerStats();
            var favoriteGame = sessions.GroupBy(s => s.GameType).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
            return new PlayerStats
            {
                TotalGames = sessions.Count,
                Wins = sessions.Count(s => s.Result == SessionResult.Win),
                Losses = sessions.Count(s => s.Result == SessionResult.Loss),
                Pushes = sessions.Count(s => s.Result == SessionResult.Push),
                TotalWon = sessions.Where(s => s.NetResult > 0).Sum(s => s.NetResult),
                TotalLost = Math.Abs(sessions.Where(s => s.NetResult < 0).Sum(s => s.NetResult)),
                BiggestWin = sessions.Max(s => s.WinAmount),
                FavoriteGame = favoriteGame
            };
        }
        
    }
}
