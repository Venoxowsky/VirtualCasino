namespace VirtualCasino.Core.Models
{
    public class TableConfig
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public string Subtitle { get; init; } = "";
        public string Description { get; init; } = "";
        public decimal MinBet { get; init; }
        public decimal MaxBet { get; init; }
        public int NumberOfDecks { get; init; } = 6;
        public string Icon { get; init; } = "♠";
        public string ColorHex { get; init; } = "#0D3B2E";
        public static readonly TableConfig[] BlackjackTables =
        {
            new()
            {
                Id = "bj_beginner",
                Name = "Stół Początkujących",
                Subtitle = "Niskie stawki",
                Description = "Idealny na start.\nNiskie ryzyko, spokojna gra.",
                MinBet = 10,
                MaxBet = 100,
                NumberOfDecks = 4,
                Icon = "♣",
                ColorHex = "#0D3B2E"
            },
            new()
            {
                Id = "bj_standard",
                Name = "Stół Standardowy",
                Subtitle = "Klasyczna gra",
                Description = "Balans między ryzykiem\na potencjalną wygraną.",
                MinBet = 50,
                MaxBet = 500,
                NumberOfDecks = 6,
                Icon = "♠",
                ColorHex = "#1A2A1A"
            },
            new()
            {
                Id = "bj_vip",
                Name = "Stół VIP",
                Subtitle = "Wysokie stawki",
                Description = "Dla doświadczonych graczy.\nWyższe stawki, wyższe emocje.",
                MinBet = 200,
                MaxBet = 2000,
                NumberOfDecks = 6,
                Icon = "♦",
                ColorHex = "#2A1A08"
            },
            new()
            {
                Id = "bj_highroller",
                Name = "High Roller",
                Subtitle = "Bez limitów",
                Description = "Tylko dla najodważniejszych.\nMaksymalne stawki i emocje.",
                MinBet = 1000,
                MaxBet = 10000,
                NumberOfDecks = 8,
                Icon = "♥",
                ColorHex = "#2A0808"
            }
        };
    }
}