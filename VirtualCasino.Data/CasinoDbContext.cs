using Microsoft.EntityFrameworkCore;
using VirtualCasino.Core.Models;

namespace VirtualCasino.Data
{
    public class CasinoDbContext : DbContext
    {
        public DbSet<Player> Players { get; set; }
        public DbSet<GameSession> GameSessions { get; set; }
        public DbSet<Transaction> Transactions { get; set; }

        public CasinoDbContext(DbContextOptions<CasinoDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Player>(e =>
            {
                e.HasKey(p => p.Id);
                e.HasIndex(p => p.Username).IsUnique();
                e.HasIndex(p => p.Email).IsUnique();
                e.Property(p => p.Username).HasMaxLength(50).IsRequired();
                e.Property(p => p.PasswordHash).IsRequired();
                e.Property(p => p.FirstName).HasMaxLength(100).IsRequired();
                e.Property(p => p.LastName).HasMaxLength(100).IsRequired();
                e.Property(p => p.Email).HasMaxLength(200).IsRequired();
                e.Property(p => p.DateOfBirth).IsRequired();
                e.Property(p => p.Balance).HasColumnType("decimal(18,2)");
                e.Ignore(p => p.FullName);
                e.Ignore(p => p.Age);
            });
            modelBuilder.Entity<GameSession>(e =>
            {
                e.HasKey(s => s.Id);
                e.Property(s => s.BetAmount).HasColumnType("decimal(18,2)");
                e.Property(s => s.WinAmount).HasColumnType("decimal(18,2)");
                e.Property(s => s.NetResult).HasColumnType("decimal(18,2)");
                e.Property(s => s.GameType).HasConversion<string>();
                e.Property(s => s.Result).HasConversion<string>();
                e.HasOne(s => s.Player)
                 .WithMany(p => p.GameSessions)
                 .HasForeignKey(s => s.PlayerId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
            modelBuilder.Entity<Transaction>(e =>
            {
                e.HasKey(t => t.Id);
                e.Property(t => t.Amount).HasColumnType("decimal(18,2)");
                e.Property(t => t.BalanceAfter).HasColumnType("decimal(18,2)");
                e.Property(t => t.Type).HasConversion<string>();
                e.HasOne(t => t.Player)
                 .WithMany(p => p.Transactions)
                 .HasForeignKey(t => t.PlayerId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}