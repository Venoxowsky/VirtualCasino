using VirtualCasino.Core.Models;

namespace VirtualCasino.Core.Games
{
    public enum PokerStreet { Preflop, Flop, Turn, River, Showdown }
    public enum PokerGameState { WaitingForBet, PlayerTurn, AiTurn, Showdown, RoundOver }
    public enum PokerRoundResult { PlayerWin, AiWin, Split }

    public class PokerPlayer
    {
        public string Name { get; init; } = "";
        public bool IsHuman { get; init; }
        public List<Card> HoleCards { get; } = new();
        public decimal Stack { get; set; }
        public decimal CurrentBet { get; set; }
        public bool HasFolded { get; set; }
        public bool IsAllIn => Stack == 0;
        public AiDifficulty Difficulty { get; init; } = AiDifficulty.Medium;
    }

    public class PokerGame
    {
        private Deck _deck;
        private readonly PokerAI _ai;

        public PokerPlayer Human { get; }
        public PokerPlayer Ai { get; }

        public List<Card> Community { get; } = new();
        public decimal Pot { get; private set; }
        public PokerStreet Street { get; private set; } = PokerStreet.Preflop;
        public PokerGameState State { get; private set; } = PokerGameState.WaitingForBet;
        public PokerRoundResult? Result { get; private set; }

        public decimal CurrentBetLevel { get; private set; }
        public decimal MinRaise { get; private set; }
        public decimal CallAmount => Math.Max(0, CurrentBetLevel - Human.CurrentBet);
        public bool PlayerCanCheck => CallAmount == 0;

        public decimal SmallBlind { get; private init; }
        public decimal BigBlind { get; private init; }

        private bool _humanIsDealer = true;
        private int _actionCount = 0;
        private bool _bigBlindHadAction = false;

        public decimal LastPot { get; private set; }
        public decimal HumanTotalBet { get; private set; }
        public string StatusMessage { get; private set; } = "";
        public PokerHandResult? HumanPokerHandResult { get; private set; }
        public PokerHandResult? AiPokerHandResult { get; private set; }

        public PokerGame(decimal humanStack, decimal aiStack, AiDifficulty difficulty,
            decimal smallBlind = 10m)
        {
            SmallBlind = smallBlind;
            BigBlind = smallBlind * 2;
            MinRaise = BigBlind;

            Human = new PokerPlayer { Name = "Gracz", IsHuman = true, Stack = humanStack };
            Ai = new PokerPlayer { Name = "Krupier", IsHuman = false, Stack = aiStack, Difficulty = difficulty };
            _ai = new PokerAI(difficulty);
            _deck = new Deck(1);
        }

        public void StartRound()
        {
            if (Human.Stack <= 0 || Ai.Stack <= 0)
                throw new InvalidOperationException("Brak środków do gry.");

            _deck = new Deck(1);
            Human.HoleCards.Clear();
            Ai.HoleCards.Clear();
            Community.Clear();
            Pot = 0;
            Human.CurrentBet = 0;
            Ai.CurrentBet = 0;
            HumanTotalBet = 0;
            Human.HasFolded = false;
            Ai.HasFolded = false;
            CurrentBetLevel = 0;
            MinRaise = BigBlind;
            Street = PokerStreet.Preflop;
            Result = null;
            HumanPokerHandResult = null;
            AiPokerHandResult = null;
            _actionCount = 0;
            _bigBlindHadAction = false;
            _ai.ResetRound();

            Human.HoleCards.Add(_deck.Draw());
            Ai.HoleCards.Add(_deck.DrawFaceDown());
            Human.HoleCards.Add(_deck.Draw());
            Ai.HoleCards.Add(_deck.DrawFaceDown());

            for (int i = 0; i < 5; i++)
                Community.Add(_deck.DrawFaceDown());

            PostBlinds();
        }

        private void PostBlinds()
        {
            PokerPlayer sbPlayer = _humanIsDealer ? Human : Ai;
            PokerPlayer bbPlayer = _humanIsDealer ? Ai : Human;

            PostBet(sbPlayer, Math.Min(SmallBlind, sbPlayer.Stack));
            PostBet(bbPlayer, Math.Min(BigBlind, bbPlayer.Stack));
            CurrentBetLevel = bbPlayer.CurrentBet;
            MinRaise = BigBlind;

            if (_humanIsDealer)
            {
                State = PokerGameState.PlayerTurn;
                StatusMessage = $"Twój blind: {SmallBlind:N0} zł. Krupier blind: {BigBlind:N0} zł. Twój ruch.";
            }
            else
            {
                State = PokerGameState.AiTurn;
                StatusMessage = $"Twój blind: {BigBlind:N0} zł. Krupier blind: {SmallBlind:N0} zł. Krupier myśli...";
            }
        }

        private void PostBet(PokerPlayer player, decimal amount)
        {
            amount = Math.Min(amount, player.Stack);
            player.Stack -= amount;
            player.CurrentBet += amount;
            Pot += amount;
            if (player.IsHuman) HumanTotalBet += amount;
        }

        public void PlayerFold()
        {
            Human.HasFolded = true;
            foreach (var c in Ai.HoleCards) c.IsFaceDown = false;
            AwardPot(Ai);
            State = PokerGameState.RoundOver;
            Result = PokerRoundResult.AiWin;
            StatusMessage = "Spasowałeś. Krupier wygrywa pulę.";
        }

        public void PlayerCheck()
        {
            if (!PlayerCanCheck) throw new InvalidOperationException("Nie można czekować — sprawdź.");
            RecordAction(Human);
            AdvanceAfterAction();
        }

        public void PlayerCall()
        {
            if (CallAmount <= 0) throw new InvalidOperationException("Nic do sprawdzenia.");
            PostBet(Human, CallAmount);
            RecordAction(Human);
            AdvanceAfterAction();
        }

        public void PlayerRaise(decimal amount)
        {
            decimal total = amount;
            if (total < CurrentBetLevel + MinRaise)
                total = CurrentBetLevel + MinRaise;
            total = Math.Min(total, Human.CurrentBet + Human.Stack);

            decimal extra = total - Human.CurrentBet;
            PostBet(Human, extra);

            MinRaise = total - CurrentBetLevel;
            CurrentBetLevel = total;
            _actionCount = 0;
            RecordAction(Human);
            AdvanceAfterAction();
        }

        public (PokerAction action, decimal amount) ExecuteAiTurn()
        {
            if (State != PokerGameState.AiTurn)
                throw new InvalidOperationException("Nie tura Krupiera.");

            decimal aiCall = Math.Max(0, CurrentBetLevel - Ai.CurrentBet);
            var (action, raiseAmount) = _ai.Decide(
                Ai.HoleCards, Community, Pot, aiCall, Ai.Stack, MinRaise, Street);

            if (action == PokerAction.Raise && Ai.Stack < MinRaise) action = PokerAction.Call;
            if (action == PokerAction.Call && aiCall > Ai.Stack) action = PokerAction.Call;

            switch (action)
            {
                case PokerAction.Fold:
                    Ai.HasFolded = true;
                    AwardPot(Human);
                    State = PokerGameState.RoundOver;
                    Result = PokerRoundResult.PlayerWin;
                    StatusMessage = "Krupier spasował. Wygrywasz pulę! 🎉";
                    break;

                case PokerAction.Check:
                    RecordAction(Ai);
                    AdvanceAfterAction();
                    if (State != PokerGameState.Showdown && State != PokerGameState.RoundOver)
                        StatusMessage = $"Krupier czeka. {GetStreetPrompt()}";
                    break;

                case PokerAction.Call:
                    PostBet(Ai, aiCall);
                    RecordAction(Ai);
                    AdvanceAfterAction();
                    if (State != PokerGameState.Showdown && State != PokerGameState.RoundOver)
                        StatusMessage = $"Krupier sprawdza ({aiCall:N0} zł). {GetStreetPrompt()}";
                    break;

                case PokerAction.Raise:
                    decimal total = Math.Min(Ai.CurrentBet + Ai.Stack, Ai.CurrentBet + raiseAmount);
                    decimal extra = total - Ai.CurrentBet;
                    PostBet(Ai, extra);
                    MinRaise = total - CurrentBetLevel;
                    CurrentBetLevel = total;
                    _actionCount = 0;
                    RecordAction(Ai);
                    AdvanceAfterAction();
                    StatusMessage = $"Krupier podbija do {total:N0} zł. Twój ruch.";
                    break;
            }

            return (action, action == PokerAction.Raise ? raiseAmount : aiCall);
        }

        private void RecordAction(PokerPlayer player)
        {
            _actionCount++;
            if (!player.IsHuman && Street == PokerStreet.Preflop)
                _bigBlindHadAction = true;
        }

        private void AdvanceAfterAction()
        {
            if (Human.HasFolded || Ai.HasFolded) return;

            bool betsEqual = Human.CurrentBet == Ai.CurrentBet;
            bool bothActed = _actionCount >= 2;

            bool streetOver = betsEqual && bothActed;

            if (streetOver)
                AdvanceStreet();
            else
                SwitchTurn();
        }

        private void SwitchTurn()
        {
            if (State == PokerGameState.PlayerTurn)
            {
                State = PokerGameState.AiTurn;
                StatusMessage = "Krupier myśli...";
            }
            else
            {
                State = PokerGameState.PlayerTurn;
                StatusMessage = GetStreetPrompt();
            }
        }

        private void AdvanceStreet()
        {
            Human.CurrentBet = 0;
            Ai.CurrentBet = 0;
            CurrentBetLevel = 0;
            MinRaise = BigBlind;
            _actionCount = 0;
            _bigBlindHadAction = false;

            Street = Street switch
            {
                PokerStreet.Preflop => PokerStreet.Flop,
                PokerStreet.Flop => PokerStreet.Turn,
                PokerStreet.Turn => PokerStreet.River,
                PokerStreet.River => PokerStreet.Showdown,
                _ => PokerStreet.Showdown
            };

            switch (Street)
            {
                case PokerStreet.Flop:
                    Community[0].IsFaceDown = false;
                    Community[1].IsFaceDown = false;
                    Community[2].IsFaceDown = false;
                    break;
                case PokerStreet.Turn:
                    Community[3].IsFaceDown = false;
                    break;
                case PokerStreet.River:
                    Community[4].IsFaceDown = false;
                    break;
                case PokerStreet.Showdown:
                    DoShowdown();
                    return;
            }

            bool humanActsFirst = !_humanIsDealer;
            State = humanActsFirst ? PokerGameState.PlayerTurn : PokerGameState.AiTurn;
            StatusMessage = humanActsFirst ? GetStreetPrompt() : "Krupier myśli...";
        }

        private void DoShowdown()
        {
            foreach (var c in Ai.HoleCards) c.IsFaceDown = false;
            foreach (var c in Community) c.IsFaceDown = false;

            var humanAll = Human.HoleCards.Concat(Community).ToList();
            var aiAll = Ai.HoleCards.Concat(Community).ToList();

            HumanPokerHandResult = PokerHandEvaluator.Evaluate(humanAll);
            AiPokerHandResult = PokerHandEvaluator.Evaluate(aiAll);

            int cmp = HumanPokerHandResult.CompareTo(AiPokerHandResult);

            if (cmp > 0)
            {
                AwardPot(Human);
                Result = PokerRoundResult.PlayerWin;
                StatusMessage = $"Wygrywasz! {HumanPokerHandResult.Description} bije {AiPokerHandResult.Description}! 🎉";
            }
            else if (cmp < 0)
            {
                AwardPot(Ai);
                Result = PokerRoundResult.AiWin;
                StatusMessage = $"Przegrywa. Krupier ma {AiPokerHandResult.Description} vs Twój {HumanPokerHandResult.Description}.";
            }
            else
            {
                LastPot = Pot;
                decimal half = Math.Floor(Pot / 2);
                Human.Stack += half;
                Ai.Stack += Pot - half;
                Pot = 0;
                Result = PokerRoundResult.Split;
                StatusMessage = $"Remis! Obaj mają {HumanPokerHandResult.Description}. Pula dzielona.";
            }

            State = PokerGameState.Showdown;
            _humanIsDealer = true;
        }

        private void AwardPot(PokerPlayer winner)
        {
            LastPot = Pot;
            winner.Stack += Pot;
            Pot = 0;
        }

        public void ConfirmRoundOver()
        {
            State = PokerGameState.RoundOver;
        }

        private string GetStreetPrompt() => Street switch
        {
            PokerStreet.Preflop => "Preflop — Twój ruch.",
            PokerStreet.Flop => "Flop — Twój ruch.",
            PokerStreet.Turn => "Turn — Twój ruch.",
            PokerStreet.River => "River — Ostatnia szansa.",
            _ => "Twój ruch."
        };

        public string HandHint =>
            PokerHandEvaluator.GetHandHint(Human.HoleCards,
                Community.Where(c => !c.IsFaceDown).ToList());

        public bool IsGameOver =>
            Human.Stack <= 0 || Ai.Stack <= 0;
    }
}