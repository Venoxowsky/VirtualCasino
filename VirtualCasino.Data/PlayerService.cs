using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;
using VirtualCasino.Data;

namespace VirtualCasino.Core.Services
{
    public class PlayerService : IPlayerService
    {
        private readonly CasinoDbContext _db;

        public PlayerService(CasinoDbContext db) { _db = db; }

        public async Task<(Player? player, string? error)> RegisterAsync(
            string username, string password,
            string firstName, string lastName,
            string email, DateTime dateOfBirth)
        {
            var age = (int)((DateTime.Today - dateOfBirth.Date).TotalDays / 365.25);
            if (age < 18)
                return (null, "Musisz mieć ukończone 18 lat, aby zarejestrować konto.");

            if (password.Length < 8)
                return (null, "Hasło musi mieć minimum 8 znaków.");
            if (!Regex.IsMatch(password, @"[A-Z]"))
                return (null, "Hasło musi zawierać co najmniej 1 wielką literę.");
            if (!Regex.IsMatch(password, @"[0-9]"))
                return (null, "Hasło musi zawierać co najmniej 1 cyfrę.");
            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\|,.<>\/?]"))
                return (null, "Hasło musi zawierać co najmniej 1 znak specjalny.");

            if (await UsernameExistsAsync(username))
                return (null, "Ta nazwa użytkownika jest już zajęta.");

            if (await EmailExistsAsync(email))
                return (null, "Ten adres e-mail jest już zarejestrowany.");

            var player = new Player
            {
                Username = username.Trim(),
                PasswordHash = HashPassword(password),
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                Email = email.Trim().ToLowerInvariant(),
                DateOfBirth = dateOfBirth.Date,
                Balance = 1000m,
                CreatedAt = DateTime.UtcNow,
                LastLoginAt = DateTime.UtcNow
            };

            _db.Players.Add(player);
            await _db.SaveChangesAsync();

            _db.Transactions.Add(new Transaction
            {
                PlayerId = player.Id,
                Type = TransactionType.Deposit,
                Amount = 1000m,
                BalanceAfter = 1000m,
                Description = "Bonus powitalny",
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();

            return (player, null);
        }

        public async Task<Player?> LoginAsync(string username, string password)
        {
            var player = await _db.Players
                .FirstOrDefaultAsync(p => p.Username == username.Trim());

            if (player == null || !VerifyPassword(password, player.PasswordHash))
                return null;

            player.LastLoginAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return player;
        }

        public async Task<bool> UpdateBalanceAsync(int playerId, decimal amount,
            TransactionType transactionType, string? description = null)
        {
            var player = await _db.Players.FindAsync(playerId);
            if (player == null) return false;

            if (transactionType == TransactionType.Bet && player.Balance < Math.Abs(amount))
                return false;

            player.Balance += amount;
            if (player.Balance < 0) player.Balance = 0;

            _db.Transactions.Add(new Transaction
            {
                PlayerId = playerId,
                Type = transactionType,
                Amount = Math.Abs(amount),
                BalanceAfter = player.Balance,
                Description = description,
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<Player?> GetByIdAsync(int playerId)
            => await _db.Players.FindAsync(playerId);

        public async Task<bool> UsernameExistsAsync(string username)
            => await _db.Players.AnyAsync(p => p.Username == username.Trim());

        public async Task<bool> EmailExistsAsync(string email)
            => await _db.Players.AnyAsync(p => p.Email == email.Trim().ToLowerInvariant());

        public async Task<List<Transaction>> GetTransactionsAsync(int playerId, int limit = 50)
            => await _db.Transactions
                .Where(t => t.PlayerId == playerId)
                .OrderByDescending(t => t.CreatedAt)
                .Take(limit)
                .ToListAsync();

        private static string HashPassword(string password)
        {
            var salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password + salt)));
            return $"{salt}:{hash}";
        }

        private static bool VerifyPassword(string password, string storedHash)
        {
            var parts = storedHash.Split(':');
            if (parts.Length != 2) return false;
            var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(password + parts[0])));
            return hash == parts[1];
        }
    }
}