using Microsoft.EntityFrameworkCore;

namespace VirtualCasino.Data
{
    public static class DbContextFactory
    {
        public static string GetDatabasePath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var folder = Path.Combine(appData, "VirtualCasino");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "casino.db");
        }

        public static CasinoDbContext Create()
        {
            var dbPath = GetDatabasePath();
            var options = new DbContextOptionsBuilder<CasinoDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            var context = new CasinoDbContext(options);

            MigrateSchema(context);

            return context;
        }

        private static void MigrateSchema(CasinoDbContext context)
        {
            context.Database.EnsureCreated();

            var conn = context.Database.GetDbConnection();
            conn.Open();

            var migrations = new[]
            {
                "ALTER TABLE Players ADD COLUMN FirstName TEXT NOT NULL DEFAULT ''",
                "ALTER TABLE Players ADD COLUMN LastName TEXT NOT NULL DEFAULT ''",
                "ALTER TABLE Players ADD COLUMN Email TEXT NOT NULL DEFAULT ''",
                "ALTER TABLE Players ADD COLUMN DateOfBirth TEXT NOT NULL DEFAULT '2000-01-01'",
            };

            foreach (var sql in migrations)
            {
                try
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                }
                catch
                {

                }
            }

            conn.Close();
        }
    }
}