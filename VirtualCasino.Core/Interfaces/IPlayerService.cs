using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Interfaces
{
    public interface IPlayerService
    {
        Task<(Player? player, string? error)> RegisterAsync(
            string username, string password,
            string firstName, string lastName,
            string email, DateTime dateOfBirth);
        Task<Player?> LoginAsync(string username, string password);
        Task<bool> UpdateBalanceAsync(int playerId, decimal amount, TransactionType transactionType, string? description = null);
        Task<Player?> GetByIdAsync(int playerId);
        Task<bool> UsernameExistsAsync(string username);
        Task<bool> EmailExistsAsync(string email);
        Task<List<Transaction>> GetTransactionsAsync(int playerId, int limit = 50);
    }
}