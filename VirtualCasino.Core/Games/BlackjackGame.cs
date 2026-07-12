using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Games
{
    public enum BlackjackState
    {
        WaitingForBet,
        PlayerTurn,
        DealerTurn,
        RoundOver
    }

    public enum BlackjackOutcome
    {
        None,
        PlayerWin,
        PlayerBlackjack,
        DealerWin,
        Push
    }

    public class HandResult
    {
        public List<Card> Hand { get; set; } = new();
        public BlackjackOutcome Outcome { get; set; }
        public decimal Bet { get; set; }
        public decimal Payout { get; set; }
        public string Label { get; set; } = "";
    }

    public class BlackjackGame
    {
        private Deck _deck;
        private readonly int _numberOfDecks;

        public List<Card> PlayerHand => SplitHands.Count > 0
            ? SplitHands[ActiveHandIndex]
            : _mainHand;

        private readonly List<Card> _mainHand = new();
        public List<Card> DealerHand { get; } = new();

        public List<List<Card>> SplitHands { get; } = new();
        public int ActiveHandIndex { get; private set; } = 0;
        public bool IsSplit => SplitHands.Count > 0;
        public List<decimal> SplitBets { get; } = new();
        public List<HandResult> SplitResults { get; } = new();

        public BlackjackState State { get; private set; } = BlackjackState.WaitingForBet;
        public BlackjackOutcome Outcome { get; private set; } = BlackjackOutcome.None;
        public decimal CurrentBet { get; private set; }

        public decimal Payout { get; private set; }
        public string StatusMessage { get; private set; } = "Postaw zakład, aby rozpocząć.";

        public bool CanDouble => State == BlackjackState.PlayerTurn && PlayerHand.Count == 2
                                 && (!IsSplit);
        public bool CanSurrender => State == BlackjackState.PlayerTurn
                                    && _mainHand.Count == 2 && !IsSplit;
        public bool CanSplit => State == BlackjackState.PlayerTurn
                                && PlayerHand.Count == 2
                                && !IsSplit
                                && PlayerHand[0].Rank == PlayerHand[1].Rank;

        public TableConfig? Table { get; private set; }

        public BlackjackGame(TableConfig? table = null)
        {
            Table = table;
            _numberOfDecks = table?.NumberOfDecks ?? 6;
            _deck = new Deck(_numberOfDecks);
        }

        public void PlaceBet(decimal amount)
        {
            if (State != BlackjackState.WaitingForBet)
                throw new InvalidOperationException("Nie można teraz postawić zakładu.");
            CurrentBet = amount;
            Deal();
        }

        private void Deal()
        {
            _mainHand.Clear();
            DealerHand.Clear();
            SplitHands.Clear();
            SplitBets.Clear();
            SplitResults.Clear();
            ActiveHandIndex = 0;
            Outcome = BlackjackOutcome.None;
            Payout = 0;

            if (_deck.Remaining < 52)
                _deck = new Deck(_numberOfDecks);

            _mainHand.Add(_deck.Draw());
            DealerHand.Add(_deck.Draw());
            _mainHand.Add(_deck.Draw());
            DealerHand.Add(_deck.DrawFaceDown());

            State = BlackjackState.PlayerTurn;

            if (GetHandValue(_mainHand) == 21)
            {
                StatusMessage = "BLACKJACK! 🎉";
                EndRound();
                return;
            }

            StatusMessage = $"Twoje punkty: {GetHandValue(_mainHand)}. Hit czy Stand?";
        }

        public void Hit()
        {
            if (State != BlackjackState.PlayerTurn)
                throw new InvalidOperationException("Nie Twoja kolej.");

            PlayerHand.Add(_deck.Draw());
            int value = GetHandValue(PlayerHand);

            if (value > 21)
            {
                if (IsSplit)
                {
                    StatusMessage = $"Ręka {ActiveHandIndex + 1}: Bust! ({value} pkt)";
                    AdvanceSplitHand();
                }
                else
                {
                    StatusMessage = $"Bust! Przekroczyłeś 21 ({value} pkt).";
                    EndRound();
                }
            }
            else if (value == 21)
            {
                StatusMessage = IsSplit
                    ? $"Ręka {ActiveHandIndex + 1}: 21!"
                    : "21! Stand.";
                Stand();
            }
            else
            {
                StatusMessage = IsSplit
                    ? $"Ręka {ActiveHandIndex + 1}: {value} pkt. Hit czy Stand?"
                    : $"Twoje punkty: {value}. Hit czy Stand?";
            }
        }

        public void Stand()
        {
            if (State != BlackjackState.PlayerTurn)
                throw new InvalidOperationException("Nie Twoja kolej.");

            if (IsSplit)
            {
                StatusMessage = $"Ręka {ActiveHandIndex + 1}: Stand ({GetHandValue(PlayerHand)} pkt).";
                AdvanceSplitHand();
            }
            else
            {
                State = BlackjackState.DealerTurn;
                DealerPlay();
            }
        }

        public void DoubleDown()
        {
            if (!CanDouble)
                throw new InvalidOperationException("Nie można teraz podwoić.");

            CurrentBet *= 2;
            _mainHand.Add(_deck.Draw());

            int value = GetHandValue(_mainHand);
            StatusMessage = value > 21
                ? $"Double Down — Bust! ({value} pkt)"
                : $"Double Down — {value} pkt.";

            Stand();
        }

        public void Surrender()
        {
            if (!CanSurrender)
                throw new InvalidOperationException("Nie można teraz skapitulować.");

            Payout = CurrentBet / 2;
            Outcome = BlackjackOutcome.DealerWin;
            State = BlackjackState.RoundOver;
            foreach (var c in DealerHand) c.IsFaceDown = false;
            StatusMessage = "Skapitulowałeś. Odzyskujesz połowę zakładu.";
        }

        public void Split()
        {
            if (!CanSplit)
                throw new InvalidOperationException("Nie można teraz podzielić ręki.");

            var hand1 = new List<Card> { _mainHand[0] };
            var hand2 = new List<Card> { _mainHand[1] };

            hand1.Add(_deck.Draw());
            hand2.Add(_deck.Draw());

            SplitHands.Add(hand1);
            SplitHands.Add(hand2);
            SplitBets.Add(CurrentBet);
            SplitBets.Add(CurrentBet);

            _mainHand.Clear();
            ActiveHandIndex = 0;

            bool splitAces = SplitHands[0][0].Rank == Rank.Ace;
            if (splitAces)
            {
                StatusMessage = "Split Asów — każda ręka dostaje jedną kartę.";
                State = BlackjackState.DealerTurn;
                DealerPlay();
                return;
            }

            StatusMessage = $"Podzielono! Grasz ręką 1: {GetHandValue(SplitHands[0])} pkt.";
        }

        private void AdvanceSplitHand()
        {
            if (ActiveHandIndex < SplitHands.Count - 1)
            {
                ActiveHandIndex++;
                int val = GetHandValue(SplitHands[ActiveHandIndex]);
                StatusMessage = $"Ręka {ActiveHandIndex + 1}: {val} pkt. Hit czy Stand?";
            }
            else
            {
                State = BlackjackState.DealerTurn;
                DealerPlay();
            }
        }

        private void DealerPlay()
        {
            foreach (var c in DealerHand) c.IsFaceDown = false;
            while (GetHandValue(DealerHand) < 17)
                DealerHand.Add(_deck.Draw());
            EndRound();
        }

        private void EndRound()
        {
            foreach (var c in DealerHand) c.IsFaceDown = false;
            int dealerValue = GetHandValue(DealerHand);
            bool dealerBust = dealerValue > 21;

            if (IsSplit)
            {
                decimal totalPayout = 0;
                SplitResults.Clear();

                for (int i = 0; i < SplitHands.Count; i++)
                {
                    var hand = SplitHands[i];
                    var bet = SplitBets[i];
                    int playerValue = GetHandValue(hand);
                    bool playerBust = playerValue > 21;

                    BlackjackOutcome outcome;
                    decimal payout;

                    if (playerBust)
                    {
                        outcome = BlackjackOutcome.DealerWin;
                        payout = 0;
                    }
                    else if (dealerBust || playerValue > dealerValue)
                    {
                        outcome = BlackjackOutcome.PlayerWin;
                        payout = bet * 2;
                    }
                    else if (playerValue < dealerValue)
                    {
                        outcome = BlackjackOutcome.DealerWin;
                        payout = 0;
                    }
                    else
                    {
                        outcome = BlackjackOutcome.Push;
                        payout = bet;
                    }

                    totalPayout += payout;
                    SplitResults.Add(new HandResult
                    {
                        Hand = hand,
                        Outcome = outcome,
                        Bet = bet,
                        Payout = payout,
                        Label = $"Ręka {i + 1}: {playerValue} pkt"
                    });
                }

                Payout = totalPayout;
                decimal totalBet = SplitBets.Sum();
                decimal net = totalPayout - totalBet * 2;

                int wins = SplitResults.Count(r => r.Outcome == BlackjackOutcome.PlayerWin);
                int losses = SplitResults.Count(r => r.Outcome == BlackjackOutcome.DealerWin);

                Outcome = wins > losses ? BlackjackOutcome.PlayerWin
                        : wins < losses ? BlackjackOutcome.DealerWin
                        : BlackjackOutcome.Push;

                var parts = SplitResults.Select(r =>
                    $"{r.Label} — {r.Outcome switch
                    {
                        BlackjackOutcome.PlayerWin => "✅",
                        BlackjackOutcome.DealerWin => "❌",
                        _ => "🟡"
                    }} ({r.Payout:N0} zł)");
                StatusMessage = string.Join("   |   ", parts);
            }
            else
            {
                int playerValue = GetHandValue(_mainHand);
                bool playerBust = playerValue > 21;
                bool playerBlackjack = playerValue == 21 && _mainHand.Count == 2;

                if (playerBust)
                {
                    Outcome = BlackjackOutcome.DealerWin;
                    Payout = 0;
                    StatusMessage = $"Bust! Przegrałeś. Krupier: {dealerValue}";
                }
                else if (playerBlackjack && dealerValue != 21)
                {
                    Outcome = BlackjackOutcome.PlayerBlackjack;
                    Payout = CurrentBet + CurrentBet * 1.5m;
                    StatusMessage = $"BLACKJACK! Wygrywasz {Payout:N2} zł! 🎉";
                }
                else if (dealerBust)
                {
                    Outcome = BlackjackOutcome.PlayerWin;
                    Payout = CurrentBet * 2;
                    StatusMessage = $"Krupier bust ({dealerValue})! Wygrywasz {Payout:N2} zł! 🎊";
                }
                else if (playerValue > dealerValue)
                {
                    Outcome = BlackjackOutcome.PlayerWin;
                    Payout = CurrentBet * 2;
                    StatusMessage = $"Wygrywasz! {playerValue} vs {dealerValue}. +{Payout:N2} zł 🎊";
                }
                else if (playerValue < dealerValue)
                {
                    Outcome = BlackjackOutcome.DealerWin;
                    Payout = 0;
                    StatusMessage = $"Przegrałeś. {playerValue} vs {dealerValue}.";
                }
                else
                {
                    Outcome = BlackjackOutcome.Push;
                    Payout = CurrentBet;
                    StatusMessage = $"Remis! ({playerValue} vs {dealerValue}). Zwrot zakładu.";
                }
            }

            State = BlackjackState.RoundOver;
        }

        public void NewRound()
        {
            State = BlackjackState.WaitingForBet;
            _mainHand.Clear();
            DealerHand.Clear();
            SplitHands.Clear();
            SplitBets.Clear();
            SplitResults.Clear();
            ActiveHandIndex = 0;
            Outcome = BlackjackOutcome.None;
            CurrentBet = 0;
            Payout = 0;
            StatusMessage = "Postaw zakład, aby rozpocząć.";
        }

        public static int GetHandValue(List<Card> hand)
        {
            int value = 0;
            int aces = 0;

            foreach (var card in hand)
            {
                if (card.IsFaceDown) continue;
                value += card.BlackjackValue;
                if (card.Rank == Rank.Ace) aces++;
            }

            while (value > 21 && aces > 0)
            {
                value -= 10;
                aces--;
            }

            return value;
        }
    }
}