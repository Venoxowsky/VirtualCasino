using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Games
{
    public enum AiDifficulty { Easy, Medium, Hard }

    public enum PokerAction { Fold, Check, Call, Raise }

    public class PokerAI
    {
        private readonly AiDifficulty _difficulty;
        private readonly Random _rng = new();

        private int _bluffsThisRound = 0;

        public PokerAI(AiDifficulty difficulty) => _difficulty = difficulty;

        public void ResetRound() => _bluffsThisRound = 0;

        public (PokerAction action, decimal raiseAmount) Decide(
            List<Card> holeCards,
            List<Card> communityCards,
            decimal pot,
            decimal callAmount,
            decimal aiStack,
            decimal minRaise,
            PokerStreet street)
        {
            float handStrength = EvaluateHandStrength(holeCards, communityCards);
            bool canCheck = callAmount == 0;
            float bluffChance = GetBluffChance(street);
            bool willBluff = _rng.NextDouble() < bluffChance && _bluffsThisRound == 0;

            if (aiStack < minRaise * 2) willBluff = false;

            float effectiveStrength = willBluff ? 0.75f : handStrength;

            if (willBluff) _bluffsThisRound++;

            return _difficulty switch
            {
                AiDifficulty.Easy => DecideEasy(effectiveStrength, canCheck, callAmount, aiStack, minRaise, pot),
                AiDifficulty.Medium => DecideMedium(effectiveStrength, canCheck, callAmount, aiStack, minRaise, pot, street),
                AiDifficulty.Hard => DecideHard(effectiveStrength, canCheck, callAmount, aiStack, minRaise, pot, street),
                _ => (PokerAction.Fold, 0)
            };
        }

        private (PokerAction, decimal) DecideEasy(float str, bool canCheck,
            decimal call, decimal stack, decimal minRaise, decimal pot)
        {
            if (str >= 0.75f) return (PokerAction.Raise, minRaise);
            if (str >= 0.45f) return canCheck ? (PokerAction.Check, 0) : (PokerAction.Call, call);
            if (canCheck) return (PokerAction.Check, 0);
            if (str >= 0.25f && call <= pot * 0.3m) return (PokerAction.Call, call);
            return (PokerAction.Fold, 0);
        }

        private (PokerAction, decimal) DecideMedium(float str, bool canCheck,
            decimal call, decimal stack, decimal minRaise, decimal pot, PokerStreet street)
        {
            float potOdds = call == 0 ? 0 : (float)(call / (pot + call));
            bool callIsProfitable = str > potOdds;

            if (str >= 0.80f)
            {
                decimal raise = Math.Min(stack, pot * 0.75m);
                raise = Math.Max(raise, minRaise);
                return (PokerAction.Raise, raise);
            }
            if (str >= 0.55f) return canCheck ? (PokerAction.Check, 0) : (PokerAction.Raise, minRaise);
            if (str >= 0.35f && callIsProfitable) return (PokerAction.Call, call);
            if (canCheck) return (PokerAction.Check, 0);
            return (PokerAction.Fold, 0);
        }

        private (PokerAction, decimal) DecideHard(float str, bool canCheck,
            decimal call, decimal stack, decimal minRaise, decimal pot, PokerStreet street)
        {
            float potOdds = call == 0 ? 0 : (float)(call / (pot + call));

            if (street == PokerStreet.Preflop)
            {
                if (str >= 0.70f)
                {
                    decimal raise = Math.Min(stack, pot * 1.5m);
                    raise = Math.Max(raise, minRaise * 3);
                    return (PokerAction.Raise, raise);
                }
                if (str >= 0.40f) return canCheck ? (PokerAction.Check, 0) : (PokerAction.Call, call);
                if (canCheck) return (PokerAction.Check, 0);
                return (PokerAction.Fold, 0);
            }

            if (str >= 0.85f)
            {
                if (_rng.NextDouble() < 0.25) return (PokerAction.Call, call);
                decimal raise = Math.Min(stack, pot * 0.9m);
                return (PokerAction.Raise, Math.Max(raise, minRaise));
            }
            if (str >= 0.60f)
            {
                decimal raise = Math.Min(stack, pot * 0.6m);
                return (PokerAction.Raise, Math.Max(raise, minRaise));
            }
            if (str >= 0.35f && str > potOdds) return canCheck ? (PokerAction.Check, 0) : (PokerAction.Call, call);
            if (canCheck) return (PokerAction.Check, 0);
            return (PokerAction.Fold, 0);
        }

        private static float EvaluateHandStrength(List<Card> hole, List<Card> community)
        {
            if (hole.Count < 2) return 0;

            var all = hole.Concat(community).ToList();

            if (all.Count >= 5)
            {
                var result = PokerHandEvaluator.Evaluate(all);
                return result.Rank switch
                {
                    HandRank.RoyalFlush => 1.00f,
                    HandRank.StraightFlush => 0.97f,
                    HandRank.FourOfAKind => 0.94f,
                    HandRank.FullHouse => 0.88f,
                    HandRank.Flush => 0.80f,
                    HandRank.Straight => 0.74f,
                    HandRank.ThreeOfAKind => 0.65f,
                    HandRank.TwoPair => 0.55f,
                    HandRank.OnePair => 0.40f + (float)((int)result.Tiebreakers[0] - 2) / 100f,
                    HandRank.HighCard => 0.15f + (float)((int)result.Tiebreakers[0] - 2) / 80f,
                    _ => 0.2f
                };
            }

            return EvaluatePreflopHole(hole);
        }

        private static float EvaluatePreflopHole(List<Card> hole)
        {
            int r1 = (int)hole[0].Rank, r2 = (int)hole[1].Rank;
            int hi = Math.Max(r1, r2), lo = Math.Min(r1, r2);
            bool suited = hole[0].Suit == hole[1].Suit;
            bool isPair = r1 == r2;

            if (isPair)
            {
                if (hi >= (int)Rank.Ten) return 0.85f;
                if (hi >= (int)Rank.Seven) return 0.65f;
                return 0.50f;
            }

            float base_ = 0;
            if (hi == (int)Rank.Ace)
            {
                if (lo >= (int)Rank.Jack) base_ = 0.75f;
                else if (lo >= (int)Rank.Eight) base_ = 0.60f;
                else base_ = 0.50f;
            }
            else if (hi >= (int)Rank.King && lo >= (int)Rank.Ten) base_ = 0.65f;
            else if (hi >= (int)Rank.Jack && lo >= (int)Rank.Nine) base_ = 0.52f;
            else if (hi - lo <= 2) base_ = 0.40f;
            else base_ = 0.25f;

            if (suited) base_ += 0.06f;
            return Math.Min(base_, 0.95f);
        }

        private float GetBluffChance(PokerStreet street) => _difficulty switch
        {
            AiDifficulty.Easy => 0.03f,
            AiDifficulty.Medium => street == PokerStreet.Flop ? 0.12f : 0.08f,
            AiDifficulty.Hard => street switch
            {
                PokerStreet.Preflop => 0.15f,
                PokerStreet.Flop => 0.20f,
                PokerStreet.Turn => 0.15f,
                PokerStreet.River => 0.12f,
                _ => 0.10f
            },
            _ => 0.05f
        };
    }
}