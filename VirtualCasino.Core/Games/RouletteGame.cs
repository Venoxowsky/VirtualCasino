using System.Security.Cryptography;

namespace VirtualCasino.Core.Games
{
    public enum BetType
    {
        StraightUp,
        Red,
        Black,
        Even,
        Odd,
        Low,
        High,
        Dozen1,
        Dozen2,
        Dozen3,
        Column1,
        Column2,
        Column3,
        Split,
        Street,
        Corner,
        SixLine,
        Basket,
    }

    public class RouletteBet
    {
        public BetType Type { get; init; }
        public int? Number { get; init; }
        public int[]? Numbers { get; init; }
        public decimal Amount { get; set; }

        public string Label => Type switch
        {
            BetType.StraightUp => $"Liczba {Number}",
            BetType.Split => $"Split {string.Join("-", Numbers ?? Array.Empty<int>())}",
            BetType.Street => $"Street {string.Join("-", Numbers ?? Array.Empty<int>())}",
            BetType.Corner => $"Corner {string.Join("-", Numbers ?? Array.Empty<int>())}",
            BetType.SixLine => $"Six Line {string.Join("-", Numbers ?? Array.Empty<int>())}",
            BetType.Basket => "Basket (0-1-2-3)",
            BetType.Red => "Czerwony",
            BetType.Black => "Czarny",
            BetType.Even => "Parzyste",
            BetType.Odd => "Nieparzyste",
            BetType.Low => "1–18",
            BetType.High => "19–36",
            BetType.Dozen1 => "1. Dziesiątka (1–12)",
            BetType.Dozen2 => "2. Dziesiątka (13–24)",
            BetType.Dozen3 => "3. Dziesiątka (25–36)",
            BetType.Column1 => "1. Kolumna",
            BetType.Column2 => "2. Kolumna",
            BetType.Column3 => "3. Kolumna",
            _ => "?"
        };

        public int Payout => Type switch
        {
            BetType.StraightUp => 35,
            BetType.Split => 17,
            BetType.Street => 11,
            BetType.Corner => 8,
            BetType.SixLine => 5,
            BetType.Basket => 8,
            BetType.Dozen1 or BetType.Dozen2 or BetType.Dozen3 => 2,
            BetType.Column1 or BetType.Column2 or BetType.Column3 => 2,
            _ => 1
        };

        public bool IsWinner(int result)
        {
            if (result == 0)
                return Type == BetType.Basket;


            return Type switch
            {
                BetType.StraightUp => result == Number,
                BetType.Split or BetType.Street or
                BetType.Corner or BetType.SixLine => Numbers?.Contains(result) ?? false,
                BetType.Basket => result <= 3,
                BetType.Red => RouletteGame.RedNumbers.Contains(result),
                BetType.Black => !RouletteGame.RedNumbers.Contains(result) && result != 0,
                BetType.Even => result % 2 == 0,
                BetType.Odd => result % 2 == 1,
                BetType.Low => result >= 1 && result <= 18,
                BetType.High => result >= 19 && result <= 36,
                BetType.Dozen1 => result >= 1 && result <= 12,
                BetType.Dozen2 => result >= 13 && result <= 24,
                BetType.Dozen3 => result >= 25 && result <= 36,
                BetType.Column1 => result % 3 == 1,
                BetType.Column2 => result % 3 == 2,
                BetType.Column3 => result % 3 == 0,
                _ => false
            };
        }

        public bool IsWinnerWithZero(int result) =>
            (Type == BetType.StraightUp && Number == 0 && result == 0) ||
            (Type == BetType.Basket && result == 0) ||
            (Type == BetType.Split && (Numbers?.Contains(0) ?? false) && result == 0);
    }

    public class SpinResult
    {
        public int Number { get; init; }
        public bool IsRed { get; init; }
        public bool IsZero => Number == 0;
        public string ColorName => IsZero ? "Zielony" : IsRed ? "Czerwony" : "Czarny";

        public List<RouletteBet> WinningBets { get; init; } = new();
        public List<RouletteBet> LosingBets { get; init; } = new();
        public decimal TotalWin { get; init; }
        public decimal TotalStake { get; init; }
        public decimal NetResult { get; init; }
    }

    public class RouletteGame
    {
        public static readonly int[] WheelOrder =
        {
            0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36,
            11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9,
            22, 18, 29, 7, 28, 12, 35, 3, 26
        };

        public static readonly HashSet<int> RedNumbers = new()
        {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };

        private static int SecureNext(int min, int max)
        {
            uint range = (uint)(max - min);
            uint threshold = (uint.MaxValue / range) * range;
            uint result;
            do { result = BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)); }
            while (result >= threshold);
            return (int)(result % range) + min;
        }

        public List<RouletteBet> Bets { get; } = new();
        public decimal Balance { get; private set; }
        public int? LastResult { get; private set; }

        public decimal TotalStaked => Bets.Sum(b => b.Amount);

        public RouletteGame(decimal balance) => Balance = balance;

        public void PlaceBet(BetType type, decimal amount, int? number = null, int[]? numbers = null)
        {
            if (amount <= 0) throw new ArgumentException("Kwota musi być dodatnia.");
            if (amount > Balance) throw new InvalidOperationException("Niewystarczające środki.");
            if (type == BetType.StraightUp && (number == null || number < 0 || number > 36))
                throw new ArgumentException("Nieprawidłowy numer.");

            var key = numbers != null ? string.Join(",", numbers.OrderBy(n => n)) : null;
            var existing = Bets.FirstOrDefault(b => b.Type == type &&
                (numbers == null ? b.Number == number
                    : key == string.Join(",", (b.Numbers ?? Array.Empty<int>()).OrderBy(n => n))));

            if (existing != null)
                existing.Amount += amount;
            else
                Bets.Add(new RouletteBet { Type = type, Number = number, Numbers = numbers, Amount = amount });

            Balance -= amount;
        }

        public void RemoveBet(BetType type, int? number = null, int[]? numbers = null)
        {
            var key = numbers != null ? string.Join(",", numbers.OrderBy(n => n)) : null;
            var bet = Bets.FirstOrDefault(b => b.Type == type &&
                (numbers == null ? b.Number == number
                    : key == string.Join(",", (b.Numbers ?? Array.Empty<int>()).OrderBy(n => n))));
            if (bet == null) return;
            Balance += bet.Amount;
            Bets.Remove(bet);
        }

        public void ClearBets()
        {
            Balance += TotalStaked;
            Bets.Clear();
        }

        public SpinResult Spin()
        {
            return SpinWithResult(SecureNext(0, 37));
        }

        public SpinResult SpinWithResult(int result)
        {
            if (Bets.Count == 0) throw new InvalidOperationException("Brak zakładów.");
            LastResult = result;

            bool isRed = RedNumbers.Contains(result);

            var winning = new List<RouletteBet>();
            var losing = new List<RouletteBet>();
            decimal totalWin = 0;
            decimal totalStake = TotalStaked;

            foreach (var bet in Bets)
            {
                bool won = result == 0 ? bet.IsWinnerWithZero(result) : bet.IsWinner(result);
                if (won)
                {
                    decimal win = bet.Amount * (bet.Payout + 1);
                    totalWin += win;
                    Balance += win;
                    winning.Add(bet);
                }
                else
                {
                    losing.Add(bet);
                }
            }

            Bets.Clear();

            return new SpinResult
            {
                Number = result,
                IsRed = isRed,
                WinningBets = winning,
                LosingBets = losing,
                TotalWin = totalWin,
                TotalStake = totalStake,
                NetResult = totalWin - totalStake
            };
        }

        public static int WheelIndexOf(int number) =>
            Array.IndexOf(WheelOrder, number);
    }
}