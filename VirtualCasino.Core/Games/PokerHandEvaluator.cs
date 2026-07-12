using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Games
{
    public enum HandRank
    {
        HighCard = 0,
        OnePair,
        TwoPair,
        ThreeOfAKind,
        Straight,
        Flush,
        FullHouse,
        FourOfAKind,
        StraightFlush,
        RoyalFlush
    }

    public class PokerHandResult
    {
        public HandRank Rank { get; init; }
        public List<Card> BestHand { get; init; } = new();
        public List<int> Tiebreakers { get; init; } = new();

        public string Description => Rank switch
        {
            HandRank.RoyalFlush => "Poker Królewski",
            HandRank.StraightFlush => "Poker",
            HandRank.FourOfAKind => "Kareta",
            HandRank.FullHouse => "Full",
            HandRank.Flush => "Kolor",
            HandRank.Straight => "Strit",
            HandRank.ThreeOfAKind => "Trójka",
            HandRank.TwoPair => "Dwie Pary",
            HandRank.OnePair => "Para",
            HandRank.HighCard => "Wysoka Karta",
            _ => "?"
        };

        public int CompareTo(PokerHandResult other)
        {
            int rankCmp = Rank.CompareTo(other.Rank);
            if (rankCmp != 0) return rankCmp;

            for (int i = 0; i < Math.Min(Tiebreakers.Count, other.Tiebreakers.Count); i++)
            {
                int cmp = Tiebreakers[i].CompareTo(other.Tiebreakers[i]);
                if (cmp != 0) return cmp;
            }
            return 0;
        }
    }

    public static class PokerHandEvaluator
    {
        public static PokerHandResult Evaluate(IEnumerable<Card> cards)
        {
            var cardList = cards.ToList();
            if (cardList.Count < 5) throw new ArgumentException("Potrzeba minimum 5 kart.");

            PokerHandResult? best = null;
            foreach (var combo in Combinations(cardList, 5))
            {
                var result = EvaluateFive(combo);
                if (best == null || result.CompareTo(best) > 0)
                    best = result;
            }
            return best!;
        }

        private static PokerHandResult EvaluateFive(List<Card> hand)
        {
            var ranks = hand.Select(c => (int)c.Rank).OrderByDescending(r => r).ToList();
            var suits = hand.Select(c => c.Suit).ToList();
            var groups = ranks.GroupBy(r => r).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).ToList();

            bool isFlush = suits.Distinct().Count() == 1;
            bool isStraight = IsStraight(ranks, out int straightHigh);

            if (isFlush && isStraight && straightHigh == (int)Rank.Ace)
                return new PokerHandResult { Rank = HandRank.RoyalFlush, BestHand = hand, Tiebreakers = new List<int> { straightHigh } };

            if (isFlush && isStraight)
                return new PokerHandResult { Rank = HandRank.StraightFlush, BestHand = hand, Tiebreakers = new List<int> { straightHigh } };

            if (groups[0].Count() == 4)
                return new PokerHandResult
                {
                    Rank = HandRank.FourOfAKind,
                    BestHand = hand,
                    Tiebreakers = new List<int> { groups[0].Key, groups[1].Key }
                };

            if (groups[0].Count() == 3 && groups[1].Count() == 2)
                return new PokerHandResult
                {
                    Rank = HandRank.FullHouse,
                    BestHand = hand,
                    Tiebreakers = new List<int> { groups[0].Key, groups[1].Key }
                };

            if (isFlush)
                return new PokerHandResult { Rank = HandRank.Flush, BestHand = hand, Tiebreakers = ranks };

            if (isStraight)
                return new PokerHandResult { Rank = HandRank.Straight, BestHand = hand, Tiebreakers = new List<int> { straightHigh } };

            if (groups[0].Count() == 3)
                return new PokerHandResult
                {
                    Rank = HandRank.ThreeOfAKind,
                    BestHand = hand,
                    Tiebreakers = new List<int> { groups[0].Key }.Concat(groups.Skip(1).Select(g => g.Key)).ToList()
                };

            if (groups[0].Count() == 2 && groups[1].Count() == 2)
                return new PokerHandResult
                {
                    Rank = HandRank.TwoPair,
                    BestHand = hand,
                    Tiebreakers = new List<int> { groups[0].Key, groups[1].Key, groups[2].Key }
                };

            if (groups[0].Count() == 2)
                return new PokerHandResult
                {
                    Rank = HandRank.OnePair,
                    BestHand = hand,
                    Tiebreakers = new List<int> { groups[0].Key }.Concat(groups.Skip(1).Select(g => g.Key)).ToList()
                };

            return new PokerHandResult { Rank = HandRank.HighCard, BestHand = hand, Tiebreakers = ranks };
        }

        private static bool IsStraight(List<int> sortedDesc, out int high)
        {
            var unique = sortedDesc.Distinct().ToList();
            if (unique.Count < 5) { high = 0; return false; }

            if (unique[0] - unique[4] == 4)
            {
                high = unique[0];
                return true;
            }

            if (unique.Contains((int)Rank.Ace) &&
                unique.Contains((int)Rank.Five) &&
                unique.Contains((int)Rank.Four) &&
                unique.Contains((int)Rank.Three) &&
                unique.Contains((int)Rank.Two))
            {
                high = (int)Rank.Five;
                return true;
            }

            high = 0;
            return false;
        }

        private static IEnumerable<List<T>> Combinations<T>(List<T> list, int k)
        {
            if (k == 0) { yield return new List<T>(); yield break; }
            for (int i = 0; i <= list.Count - k; i++)
                foreach (var rest in Combinations(list.Skip(i + 1).ToList(), k - 1))
                    yield return new List<T> { list[i] }.Concat(rest).ToList();
        }

        public static string GetHandHint(List<Card> holeCards, List<Card> communityCards)
        {
            var all = holeCards.Concat(communityCards).ToList();
            if (all.Count < 5) return DescribePartialHand(holeCards, communityCards);
            var result = Evaluate(all);
            return result.Description;
        }

        private static string DescribePartialHand(List<Card> hole, List<Card> community)
        {
            var all = hole.Concat(community).ToList();
            var ranks = all.Select(c => c.Rank).ToList();
            var suits = all.Select(c => c.Suit).ToList();

            if (hole.Count == 2)
            {
                bool isPair = hole[0].Rank == hole[1].Rank;
                bool isSuited = hole[0].Suit == hole[1].Suit;
                int diff = Math.Abs((int)hole[0].Rank - (int)hole[1].Rank);
                bool isConnected = diff == 1;

                if (isPair)
                {
                    int v = (int)hole[0].Rank;
                    if (v >= (int)Rank.Ten) return $"Para wysokich kart ({hole[0].RankSymbol})";
                    if (v >= (int)Rank.Seven) return $"Para średnich ({hole[0].RankSymbol})";
                    return $"Para niskich ({hole[0].RankSymbol})";
                }
                if (isSuited && isConnected) return "Suited Connector — duży potencjał";
                if (isSuited) return "Suited — szansa na kolor";
                if (isConnected) return "Connector — szansa na strita";
                bool hasAce = hole.Any(c => c.Rank == Rank.Ace);
                bool hasFace = hole.Any(c => (int)c.Rank >= (int)Rank.Jack);
                if (hasAce) return "As — silna ręka startowa";
                if (hasFace) return "Figury — dobra ręka";
            }
            return "Obserwuj kartę wspólne";
        }
    }
}