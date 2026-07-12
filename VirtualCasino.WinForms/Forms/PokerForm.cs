using System.Drawing.Drawing2D;
using VirtualCasino.Core.Games;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class PokerForm : Form
    {
        private PokerGame _game = null!;
        private AiDifficulty _difficulty = AiDifficulty.Medium;
        private decimal _humanStartStack;
        private readonly IHistoryService _historyService;
        private readonly int _playerId;
        private readonly Action<decimal> _onBalanceChanged;
        private int _roundCount = 0;
        private bool _animating = false;

        private Label _lblBalance = null!;
        private Label _lblAiStack = null!;
        private Label _lblPot = null!;
        private Label _lblStatus = null!;
        private Label _lblStreet = null!;
        private Label _lblHint = null!;
        private Label _lblHumanResult = null!;
        private Label _lblAiResult = null!;
        private Button _btnNewRound = null!;
        private Button _btnFold = null!;
        private Button _btnCheck = null!;
        private Button _btnCall = null!;
        private Button _btnRaise = null!;
        private NumericUpDown _nudRaise = null!;
        private DataGridView _dgHistory = null!;
        private PokerCanvas _canvas = null!;
        private ComboBox _cboDifficulty = null!;
        private Label _lblPanelPot = null!;
        private Label _lblPanelHumanStack = null!;
        private Label _lblPanelAiStack = null!;

        public PokerForm(decimal playerBalance, IHistoryService historyService, int playerId,
            Action<decimal> onBalanceChanged)
        {
            _humanStartStack = playerBalance;
            _historyService = historyService;
            _playerId = playerId;
            _onBalanceChanged = onBalanceChanged;
            InitializeComponent();
            StartNewGame();
        }

        private void InitializeComponent()
        {
            Text = "Virtual Casino — Poker Texas Hold'em";
            Size = new Size(1200, 800);
            MinimumSize = new Size(960, 680);
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(8, 25, 15);
            Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildCanvas();
            BuildRightPanel();
            BuildHistory();

            Resize += (s, e) => RepositionLabels();
            Load += (s, e) => RepositionLabels();

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private void BuildHeader()
        {
            var pnl = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(5, 18, 10) };

            var lblTitle = new Label
            {
                Text = "♥  POKER — TEXAS HOLD'EM  ♥",
                Font = new Font("Georgia", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 60, 60),
                AutoSize = true,
                Location = new Point(20, 12)
            };

            _lblBalance = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            pnl.Resize += (s, e) => _lblBalance.Location = new Point(pnl.Width - _lblBalance.PreferredWidth - 130, 18);
            Load += (s, e) => _lblBalance.Location = new Point(pnl.Width - _lblBalance.PreferredWidth - 130, 18);

            var lblDiffLabel = new Label
            {
                Text = "Poziom AI:",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(110, 130, 100),
                AutoSize = true,
                Location = new Point(700, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _cboDifficulty = new ComboBox
            {
                Location = new Point(780, 33),
                Size = new Size(100, 24),
                BackColor = Color.FromArgb(20, 50, 30),
                ForeColor = Color.FromArgb(200, 185, 150),
                FlatStyle = FlatStyle.Flat,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _cboDifficulty.Items.AddRange(new object[] { "Łatwy", "Średni", "Trudny" });
            _cboDifficulty.SelectedIndex = 1;
            _cboDifficulty.SelectedIndexChanged += (s, e) =>
            {
                _difficulty = _cboDifficulty.SelectedIndex switch
                {
                    0 => AiDifficulty.Easy,
                    2 => AiDifficulty.Hard,
                    _ => AiDifficulty.Medium
                };
            };

            var btnBack = MakeSmallButton("← Lobby", 0, 18, 100, 28);
            btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBack.Click += (s, e) =>
            {
                _onBalanceChanged(_game.Human.Stack);
                Close();
            };

            var sep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(80, 30, 30) };
            pnl.Controls.AddRange(new Control[] { lblTitle, _lblBalance, lblDiffLabel, _cboDifficulty, btnBack, sep });
            Controls.Add(pnl);

            lblDiffLabel.Visible = false;
            _cboDifficulty.Visible = false;
            Load += (s, e) => btnBack.Left = pnl.Width - btnBack.Width - 12;
            Resize += (s, e) => btnBack.Left = pnl.Width - btnBack.Width - 12;
        }

        private void BuildCanvas()
        {
            _canvas = new PokerCanvas
            {
                Location = new Point(10, 72),
                Size = new Size(820, 480),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right
            };
            Controls.Add(_canvas);

            _lblAiStack = MakeOverlay("", 30, 80);
            _lblAiResult = MakeOverlay("", 200, 80);
            _lblAiResult.ForeColor = Color.FromArgb(230, 180, 60);
            _lblAiResult.Font = new Font("Georgia", 11f, FontStyle.Bold);

            _lblPot = MakeOverlay("", 0, 280);
            _lblPot.Font = new Font("Georgia", 14f, FontStyle.Bold);
            _lblPot.ForeColor = Color.FromArgb(210, 175, 60);
            _lblPot.TextAlign = ContentAlignment.MiddleCenter;

            _lblStreet = MakeOverlay("", 0, 255);
            _lblStreet.Font = new Font("Georgia", 10f, FontStyle.Italic);
            _lblStreet.ForeColor = Color.FromArgb(120, 160, 110);
            _lblStreet.TextAlign = ContentAlignment.MiddleCenter;

            _lblHumanResult = MakeOverlay("", 200, 460);
            _lblHumanResult.ForeColor = Color.FromArgb(80, 210, 100);
            _lblHumanResult.Font = new Font("Georgia", 11f, FontStyle.Bold);

            _lblHint = MakeOverlay("", 30, 460);
            _lblHint.ForeColor = Color.FromArgb(140, 180, 130);
            _lblHint.Font = new Font("Segoe UI", 9f, FontStyle.Italic);

            _lblStatus = new Label
            {
                Text = "",
                Font = new Font("Georgia", 10f, FontStyle.Italic),
                ForeColor = Color.FromArgb(190, 160, 80),
                BackColor = Color.Transparent,
                Location = new Point(10, 560),
                Size = new Size(820, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            Controls.AddRange(new Control[] {
                _lblAiStack, _lblAiResult, _lblPot, _lblStreet,
                _lblHumanResult, _lblHint, _lblStatus
            });
        }

        private Label MakeOverlay(string text, int x, int y) => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(200, 185, 150),
            Font = new Font("Segoe UI", 9.5f)
        };

        private void RepositionLabels()
        {
            if (_canvas == null) return;
            int cx = _canvas.Left, cy = _canvas.Top;
            int cw = _canvas.Width, ch = _canvas.Height;

            _lblAiStack.Location = new Point(cx + 15, cy + 8);
            _lblAiResult.Location = new Point(cx + 200, cy + 8);
            _lblPot.Location = new Point(cx, cy + (int)(ch * 0.43f));
            _lblPot.Width = cw;
            _lblStreet.Location = new Point(cx, cy + (int)(ch * 0.38f));
            _lblStreet.Width = cw;
            _lblHumanResult.Location = new Point(cx + 200, cy + ch - 28);
            _lblHint.Location = new Point(cx + 15, cy + ch - 28);
            _lblStatus.Location = new Point(cx, cy + ch + 6);
            _lblStatus.Width = cw;
        }

        private void BuildRightPanel()
        {
            var pnl = new Panel
            {
                Location = new Point(838, 72),
                Size = new Size(340, 520),
                BackColor = Color.FromArgb(6, 20, 12),
                Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom
            };

            Resize += (s, e) =>
            {
                pnl.Left = ClientSize.Width - pnl.Width - 10;
                pnl.Height = Math.Max(380, ClientSize.Height - 72 - 145);
            };

            var sep0 = new Panel { Location = new Point(0, 0), Size = new Size(340, 1), BackColor = Color.FromArgb(60, 30, 10) };

            _btnNewRound = MakeRedButton("🃏  NOWA RUNDA", 15, 15, 310, 46);
            _btnNewRound.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _btnNewRound.Click += (s, e) => OnNewRound();

            var sep1 = new Panel { Location = new Point(10, 70), Size = new Size(320, 1), BackColor = Color.FromArgb(40, 30, 10) };
            var lblBet = MakeLabel("PODBICIE (ZŁ)", 15, 82);

            _nudRaise = new NumericUpDown
            {
                Location = new Point(15, 100),
                Size = new Size(160, 32),
                DecimalPlaces = 0,
                Minimum = 0,
                Maximum = 100000,
                BackColor = Color.FromArgb(18, 45, 28),
                ForeColor = Color.FromArgb(230, 220, 195),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };

            var sep2 = new Panel { Location = new Point(10, 140), Size = new Size(320, 1), BackColor = Color.FromArgb(40, 30, 10) };

            _btnFold = MakeActionButton("FOLD", Color.FromArgb(80, 15, 15), 15, 152, 93, 40);
            _btnCheck = MakeActionButton("CHECK", Color.FromArgb(15, 55, 30), 116, 152, 93, 40);
            _btnCall = MakeActionButton("CALL", Color.FromArgb(15, 50, 55), 219, 152, 93, 40);
            _btnRaise = MakeGoldButton("RAISE  ↑", 15, 202, 297, 40);

            _btnFold.Click += (s, e) => OnFold();
            _btnCheck.Click += (s, e) => OnCheck();
            _btnCall.Click += (s, e) => OnCall();
            _btnRaise.Click += (s, e) => OnRaise();

            var sep3 = new Panel
            {
                Location = new Point(10, 252),
                Size = new Size(320, 1),
                BackColor = Color.FromArgb(40, 30, 10)
            };

            _lblPanelPot = new Label
            {
                Text = "",
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(210, 175, 60),
                Location = new Point(15, 260),
                AutoSize = true
            };

            _lblPanelHumanStack = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                Location = new Point(15, 282),
                AutoSize = true
            };

            _lblPanelAiStack = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(170, 155, 120),
                Location = new Point(15, 302),
                AutoSize = true
            };

            var sep4 = new Panel
            {
                Location = new Point(10, 326),
                Size = new Size(320, 1),
                BackColor = Color.FromArgb(40, 30, 10)
            };

            var lblRules = new Label
            {
                Text = "ZASADY\n• Blind: małe=SB, duże=BB\n• Check: bez zakładu\n• Call: wyrównaj zakład\n• Raise: podbij zakład\n• Fold: pasuj\n\nUKŁADY (słabszy → silniejszy)\nWysoka karta → Para → Dwie pary\n→ Trójka → Strit → Kolor\n→ Full → Kareta → Poker",
                Font = new Font("Segoe UI", 8f),
                ForeColor = Color.FromArgb(80, 105, 75),
                Location = new Point(15, 334),
                Size = new Size(310, 185)
            };

            pnl.Controls.AddRange(new Control[] {
    sep0, _btnNewRound, sep1,
    lblBet, _nudRaise, sep2,
    _btnFold, _btnCheck, _btnCall, _btnRaise,
    sep3, _lblPanelPot, _lblPanelHumanStack, _lblPanelAiStack,
    sep4, lblRules
});
            Controls.Add(pnl);
        }

        private void BuildHistory()
        {
            var pnl = new Panel { Dock = DockStyle.Bottom, Height = 130, BackColor = Color.FromArgb(5, 16, 10) };
            var topLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(60, 25, 10) };
            var lblTitle = new Label
            {
                Text = "HISTORIA RĄK",
                Font = new Font("Georgia", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 90, 50),
                Location = new Point(10, 5),
                AutoSize = true
            };

            _dgHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(5, 16, 10),
                ForeColor = Color.FromArgb(200, 185, 150),
                GridColor = Color.FromArgb(25, 40, 20),
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 8.5f),
                ColumnHeadersHeight = 24,
                RowTemplate = { Height = 22 }
            };
            _dgHistory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(8, 22, 12);
            _dgHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(140, 110, 60);
            _dgHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _dgHistory.DefaultCellStyle.BackColor = Color.FromArgb(7, 18, 10);
            _dgHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(20, 45, 25);
            _dgHistory.DefaultCellStyle.SelectionForeColor = Color.FromArgb(220, 200, 150);
            _dgHistory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(10, 26, 14);

            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Rnd", HeaderText = "#", Width = 36 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "HoleCards", HeaderText = "Twoje karty", Width = 100 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Community", HeaderText = "Stół", Width = 150 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "HandRank", HeaderText = "Układ", Width = 110 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Bet", HeaderText = "Zakład", Width = 70 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Pot", HeaderText = "Pula", Width = 70 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", HeaderText = "Wynik", Width = 110 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Stack", HeaderText = "Saldo", Width = 90 });

            var pnlTitle = new Panel { Dock = DockStyle.Top, Height = 22, BackColor = Color.FromArgb(5, 16, 10) };
            pnlTitle.Controls.Add(lblTitle);

            pnl.Controls.Add(_dgHistory);
            pnl.Controls.Add(pnlTitle);
            pnl.Controls.Add(topLine);
            Controls.Add(pnl);
        }

        private void StartNewGame()
        {
            _game = new PokerGame(_humanStartStack, _humanStartStack, _difficulty, smallBlind: 10m);
            _canvas.SetGame(_game);
            RefreshBalance();
        }

        private void OnNewRound()
        {
            if (_game.IsGameOver)
            {
                _humanStartStack = _game.Human.Stack > 0 ? _game.Human.Stack : _humanStartStack;
                StartNewGame();
                return;
            }

            if (_game.State != PokerGameState.RoundOver &&
                _game.State != PokerGameState.Showdown &&
                _game.State != PokerGameState.WaitingForBet)
                return;

            try
            {
                _game.StartRound();
                _lblAiResult.Text = "";
                _lblHumanResult.Text = "";
                UpdateNudRaise();
                UpdateUI();
                _canvas.AnimateDeal();

                if (_game.State == PokerGameState.AiTurn)
                    _ = RunAiTurnAfterDealAsync();
            }
            catch (Exception ex)
            {
                ShowStatus($"Błąd: {ex.Message}", Color.FromArgb(210, 80, 80));
            }
        }

        private async void OnFold()
        {
            if (_game.State != PokerGameState.PlayerTurn) return;
            DisableActions();
            _game.PlayerFold();
            _canvas.Refresh();
            UpdateUI();
            _btnNewRound.Enabled = false;
            await Task.Delay(1200);
            FinalizeRound();
        }

        private void OnCheck()
        {
            if (_game.State != PokerGameState.PlayerTurn) return;
            if (!_game.PlayerCanCheck) { ShowStatus("Nie możesz czekować — jest zakład!", Color.FromArgb(210, 150, 40)); return; }
            var prevStreet = _game.Street;
            _game.PlayerCheck();
            HandleAfterAction(prevStreet);
        }

        private void OnCall()
        {
            if (_game.State != PokerGameState.PlayerTurn) return;
            if (_game.CallAmount <= 0) { OnCheck(); return; }
            var prevStreet = _game.Street;
            _game.PlayerCall();
            HandleAfterAction(prevStreet);
        }

        private void OnRaise()
        {
            if (_game.State != PokerGameState.PlayerTurn) return;
            decimal amount = (decimal)_nudRaise.Value;
            if (amount <= 0) { ShowStatus("Podaj kwotę podbicia.", Color.FromArgb(210, 150, 40)); return; }
            if (amount > _game.Human.Stack)
            {
                ShowStatus("Za mało środków!", Color.FromArgb(210, 80, 80));
                return;
            }
            var prevStreet = _game.Street;
            _game.PlayerRaise(_game.Human.CurrentBet + amount);
            HandleAfterAction(prevStreet);
        }

        private void HandleAfterAction(PokerStreet prevStreet)
        {
            UpdateUI();

            if (_game.Street != prevStreet && _game.Street != PokerStreet.Showdown)
            {
                var newlyRevealed = _game.Community.Where(c => !c.IsFaceDown).ToList();
                var toFlip = _game.Street switch
                {
                    PokerStreet.Flop => _game.Community.Take(3).ToList(),
                    PokerStreet.Turn => _game.Community.Skip(3).Take(1).ToList(),
                    PokerStreet.River => _game.Community.Skip(4).Take(1).ToList(),
                    _ => new List<Card>()
                };
                if (toFlip.Any()) _canvas.AnimateReveal(toFlip);
            }
            else
            {
                _canvas.Refresh();
            }

            if (_game.State == PokerGameState.Showdown) FinalizeRound();
            else if (_game.State == PokerGameState.AiTurn) _ = RunAiTurnAsync();
        }

        private async Task WaitForAnimation()
        {
            while (_canvas.IsAnimating)
                await Task.Delay(16);
        }

        private async Task RunAiTurnAfterDealAsync()
        {
            await WaitForAnimation();
            await RunAiTurnAsync();
        }

        private async Task RunAiTurnAsync()
        {
            if (_animating) return;
            _animating = true;
            DisableActions();

            int thinkMs = new Random().Next(800, 1800);
            await Task.Delay(thinkMs);

            if (IsDisposed) return;

            try
            {
                var prevStreet = _game.Street;
                var (action, amount) = _game.ExecuteAiTurn();
                UpdateUI();

                if (_game.Street != prevStreet && _game.Street != PokerStreet.Showdown)
                {
                    var toFlip = _game.Street switch
                    {
                        PokerStreet.Flop => _game.Community.Take(3).ToList(),
                        PokerStreet.Turn => _game.Community.Skip(3).Take(1).ToList(),
                        PokerStreet.River => _game.Community.Skip(4).Take(1).ToList(),
                        _ => new List<Card>()
                    };
                    if (toFlip.Any()) { _canvas.AnimateReveal(toFlip); await WaitForAnimation(); }
                }
                else
                {
                    _canvas.Refresh();
                }

                if (_game.State == PokerGameState.Showdown)
                {
                    await Task.Delay(600);
                    FinalizeRound();
                }
                else if (_game.State == PokerGameState.RoundOver)
                {
                    FinalizeRound();
                }
                else if (_game.State == PokerGameState.AiTurn)
                {
                    _animating = false;
                    _ = RunAiTurnAsync();
                    return;
                }
            }
            catch (Exception ex)
            {
                ShowStatus($"Błąd AI: {ex.Message}", Color.FromArgb(210, 80, 80));
            }

            _animating = false;
            UpdateUI();
        }

        private void FinalizeRound()
        {
            _game.ConfirmRoundOver();
            AddHistoryRow();
            UpdateUI();

            if (_game.HumanPokerHandResult != null)
                _lblHumanResult.Text = _game.HumanPokerHandResult.Description;
            if (_game.AiPokerHandResult != null)
                _lblAiResult.Text = _game.AiPokerHandResult.Description;

            _canvas.Refresh();
        }

        private async void AddHistoryRow()
        {
            int round = ++_roundCount;
            string holeStr = string.Join(" ", _game.Human.HoleCards);
            string commStr = string.Join(" ", _game.Community.Where(c => !c.IsFaceDown));
            string handStr;
            if (_game.HumanPokerHandResult != null)
            {
                handStr = _game.HumanPokerHandResult.Description;
            }
            else if (_game.Human.HoleCards.Count >= 2 && _game.Community.Count(c => !c.IsFaceDown) >= 3)
            {
                var revealedCommunity = _game.Community.Where(c => !c.IsFaceDown).ToList();
                var all = _game.Human.HoleCards.Concat(revealedCommunity).ToList();
                handStr = PokerHandEvaluator.Evaluate(all).Description;
            }
            else if (_game.Human.HoleCards.Count == 2 && _game.Community.Count == 0)
            {
                handStr = PokerHandEvaluator.GetHandHint(_game.Human.HoleCards, new List<Card>());
            }
            else
            {
                handStr = "-";
            }
            decimal pot = _game.LastPot;

            string resultText = _game.Result switch
            {
                PokerRoundResult.PlayerWin => "✅ Wygrana",
                PokerRoundResult.AiWin => "❌ Przegrana",
                PokerRoundResult.Split => "🟡 Remis",
                _ => "-"
            };

            decimal humanBet = _game.HumanTotalBet;
            int rowIdx = _dgHistory.Rows.Add(round, holeStr, commStr, handStr,
                $"{humanBet:N0} zł", $"{pot:N0} zł", resultText, $"{_game.Human.Stack:N0} zł");

            Color rowColor = _game.Result switch
            {
                PokerRoundResult.PlayerWin => Color.FromArgb(70, 200, 90),
                PokerRoundResult.AiWin => Color.FromArgb(210, 70, 70),
                _ => Color.FromArgb(210, 175, 60)
            };
            _dgHistory.Rows[rowIdx].Cells["Result"].Style.ForeColor = rowColor;
            if (_dgHistory.Rows.Count > 0)
                _dgHistory.FirstDisplayedScrollingRowIndex = _dgHistory.Rows.Count - 1;

            var sessionResult = _game.Result switch
            {
                PokerRoundResult.PlayerWin => SessionResult.Win,
                PokerRoundResult.Split => SessionResult.Push,
                _ => SessionResult.Loss
            };

            decimal betAmount = _game.HumanTotalBet;

            decimal payout = _game.Result switch
            {
                PokerRoundResult.PlayerWin => _game.LastPot,
                PokerRoundResult.Split => Math.Floor(_game.LastPot / 2),
                _ => 0m
            };

            await _historyService.RecordSessionAsync(
                _playerId, GameType.Poker, betAmount, payout, sessionResult,
                $"Texas Hold'em 1v1 — {handStr} vs Krupier");
        }

        private void UpdateUI()
        {
            RefreshBalance();
            bool isPlayerTurn = _game.State == PokerGameState.PlayerTurn;
            bool isRoundOver = _game.State == PokerGameState.RoundOver
                            || _game.State == PokerGameState.Showdown;

            _btnNewRound.Enabled = isRoundOver || _game.State == PokerGameState.WaitingForBet;
            _btnNewRound.Text = _game.IsGameOver ? "🔄  NOWA GRA"
                              : isRoundOver ? "🃏  NOWA RĘKA" : "🃏  NOWA RĘKA";

            _btnFold.Enabled = isPlayerTurn && !_animating;
            _btnCheck.Enabled = isPlayerTurn && _game.PlayerCanCheck && !_animating;
            _btnCall.Enabled = isPlayerTurn && _game.CallAmount > 0 && !_animating;
            _btnRaise.Enabled = isPlayerTurn && _game.Human.Stack > 0 && !_animating;
            _nudRaise.Enabled = isPlayerTurn && !_animating;

            _btnCall.Text = _game.CallAmount > 0
                ? $"CALL  {_game.CallAmount:N0} zł"
                : "CALL";

            _lblStreet.Text = _game.Street switch
            {
                PokerStreet.Preflop => "— PREFLOP —",
                PokerStreet.Flop => "— FLOP —",
                PokerStreet.Turn => "— TURN —",
                PokerStreet.River => "— RIVER —",
                PokerStreet.Showdown => "— SHOWDOWN —",
                _ => ""
            };

            _lblAiStack.Text = $"Krupier: {_game.Ai.Stack:N0} zł";

            if (_game.Human.HoleCards.Count == 2)
                _lblHint.Text = _game.HandHint;

            Color statusColor = _game.Result switch
            {
                PokerRoundResult.PlayerWin => Color.FromArgb(80, 210, 100),
                PokerRoundResult.AiWin => Color.FromArgb(210, 80, 80),
                PokerRoundResult.Split => Color.FromArgb(210, 175, 60),
                _ => Color.FromArgb(190, 160, 80)
            };
            ShowStatus(_game.StatusMessage, statusColor);
            _lblPanelPot.Text = _game.Pot > 0
    ? $"Pula: {_game.Pot:N0} zł"
    : "";
            _lblPanelHumanStack.Text = $"Twój stos: {_game.Human.Stack:N0} zł";
            _lblPanelAiStack.Text = $"Stos krupiera: {_game.Ai.Stack:N0} zł";
        }

        private void UpdateNudRaise()
        {
            decimal minR = _game.MinRaise;
            decimal maxR = _game.Human.Stack;
            if (minR > maxR) minR = maxR;
            _nudRaise.Minimum = 0;
            _nudRaise.Maximum = maxR;
            _nudRaise.Value = Math.Min(minR, maxR);
        }

        private void RefreshBalance()
        {
            decimal bal = _game.Human.Stack;
            _lblBalance.Text = $"Saldo: {bal:N2} zł";
            _lblBalance.ForeColor = bal < _humanStartStack
                ? Color.FromArgb(210, 80, 80)
                : Color.FromArgb(80, 210, 100);
            _onBalanceChanged(bal);
        }

        private void ShowStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }

        private void DisableActions()
        {
            _btnFold.Enabled = _btnCheck.Enabled = _btnCall.Enabled = _btnRaise.Enabled = false;
        }

        private static Label MakeLabel(string text, int x, int y) => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = Color.FromArgb(140, 120, 70),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };

        private static Button MakeSmallButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(20, 40, 22),
                ForeColor = Color.FromArgb(145, 130, 85),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(45, 60, 30);
            return btn;
        }

        private static Button MakeActionButton(string text, Color bg, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = Color.FromArgb(240, 225, 190),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 50, 20);
            btn.MouseEnter += (s, e) => btn.BackColor = LightenColor(bg, 15);
            btn.MouseLeave += (s, e) => btn.BackColor = bg;
            return btn;
        }

        private static Button MakeRedButton(string text, int x, int y, int w, int h)
        {
            var bg = Color.FromArgb(90, 20, 20);
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = Color.FromArgb(255, 220, 190),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(140, 60, 40);
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(115, 30, 30);
            btn.MouseLeave += (s, e) => btn.BackColor = bg;
            return btn;
        }

        private static Button MakeGoldButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(88, 66, 14),
                ForeColor = Color.FromArgb(255, 235, 180),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(145, 115, 38);
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(112, 85, 20);
            btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(88, 66, 14);
            return btn;
        }

        private static Color LightenColor(Color c, int v) =>
            Color.FromArgb(Math.Min(255, c.R + v), Math.Min(255, c.G + v), Math.Min(255, c.B + v));
    }

    public class PokerCanvas : Control
    {
        private PokerGame? _game;

        private class AnimCard
        {
            public Card Card = null!;
            public PointF From;
            public PointF To;
            public float Progress;
            public float FlipPhase;
            public bool IsFlipping;
            public bool Done => Progress >= 1f && !IsFlipping;
        }

        private readonly List<AnimCard> _animCards = new();
        private readonly System.Windows.Forms.Timer _timer;
        private const float SPEED = 0.08f;
        private const float FLIP_SPEED = 0.09f;

        public bool IsAnimating => _animCards.Exists(a => !a.Done);

        private PointF DeckOrigin => new PointF(ClientSize.Width - CardW / 2f, 15);

        public PokerCanvas()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(13, 55, 38);

            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += (s, e) => Tick();
        }

        private void Tick()
        {
            bool any = false;
            foreach (var ac in _animCards)
            {
                if (ac.Progress < 1f) { ac.Progress = Math.Min(1f, ac.Progress + SPEED); any = true; }
                if (ac.IsFlipping)
                {
                    ac.FlipPhase = Math.Min(1f, ac.FlipPhase + FLIP_SPEED);
                    if (ac.FlipPhase >= 0.5f && ac.Card.IsFaceDown)
                        ac.Card.IsFaceDown = false;
                    if (ac.FlipPhase >= 1f) ac.IsFlipping = false;
                    any = true;
                }
            }
            Invalidate();
            if (!any) _timer.Stop();
        }

        private static float Ease(float t) => 1f - (float)Math.Pow(1 - Math.Min(1f, t), 3);

        public void SetGame(PokerGame game)
        {
            _game = game;
            _animCards.Clear();
            Refresh();
        }

        public void AnimateDeal()
        {
            if (_game == null) return;
            _animCards.Clear();

            int cw = CardW, ch = CardH, gap = Gap;
            int midX = ClientSize.Width / 2;
            int midY = ClientSize.Height / 2;

            PointF[] aiPos = HandPositions(_game.Ai.HoleCards.Count, midX, 28, cw, gap);
            PointF[] humanPos = HandPositions(_game.Human.HoleCards.Count,
                midX, ClientSize.Height - ch - 28, cw, gap);

            int totalComm = 5 * cw + 4 * gap;
            int commStartX = midX - totalComm / 2;
            int commY = midY - ch / 2;

            var sequence = new List<(Card card, PointF to, int delay)>();

            if (_game.Human.HoleCards.Count >= 2 && _game.Ai.HoleCards.Count >= 2)
            {
                sequence.Add((_game.Human.HoleCards[0], humanPos[0], 0));
                sequence.Add((_game.Ai.HoleCards[0], aiPos[0], 3));
                sequence.Add((_game.Human.HoleCards[1], humanPos[1], 6));
                sequence.Add((_game.Ai.HoleCards[1], aiPos[1], 9));
            }

            for (int i = 0; i < Math.Min(5, _game.Community.Count); i++)
                sequence.Add((_game.Community[i],
                    new PointF(commStartX + i * (cw + gap), commY), 12 + i * 3));

            foreach (var (card, to, delay) in sequence)
                _animCards.Add(new AnimCard
                {
                    Card = card,
                    From = DeckOrigin,
                    To = to,
                    Progress = -delay * SPEED
                });

            _timer.Start();
        }

        public void AnimateReveal(List<Card> toReveal)
        {
            foreach (var card in toReveal)
            {
                var existing = _animCards.Find(a => a.Card == card);
                if (existing != null)
                {
                    existing.IsFlipping = true;
                    existing.FlipPhase = 0f;
                }
                else
                {
                    int cw = CardW, ch = CardH, gap = Gap;
                    int midX = ClientSize.Width / 2;
                    int midY = ClientSize.Height / 2;
                    int idx = _game!.Community.IndexOf(card);
                    int totalComm = 5 * cw + 4 * gap;
                    int commStartX = midX - totalComm / 2;
                    _animCards.Add(new AnimCard
                    {
                        Card = card,
                        From = new PointF(commStartX + idx * (cw + gap), midY - ch / 2),
                        To = new PointF(commStartX + idx * (cw + gap), midY - ch / 2),
                        Progress = 1f,
                        IsFlipping = true,
                        FlipPhase = 0f
                    });
                }
            }
            _timer.Start();
        }

        private static PointF[] HandPositions(int count, int midX, int y, int cw, int gap)
        {
            int totalW = count * cw + (count - 1) * gap;
            int startX = midX - totalW / 2;
            return Enumerable.Range(0, count)
                .Select(i => new PointF(startX + i * (cw + gap), y))
                .ToArray();
        }

        private int CardW => Math.Max(60, Math.Min(110, ClientSize.Width / 10));
        private int CardH => (int)(CardW * 1.475f);
        private int Gap => Math.Max(6, CardW / 6);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            DrawBackground(g);
            if (_game == null) return;

            int cw = CardW, ch = CardH, gap = Gap;
            int midX = ClientSize.Width / 2;
            int midY = ClientSize.Height / 2;

            var animated = new HashSet<Card>(_animCards.Select(a => a.Card));

            DrawHandStatic(g, _game.Ai.HoleCards, midX, 28, cw, ch, gap, animated);
            DrawCommunityStatic(g, _game.Community, midX, midY - ch / 2, cw, ch, gap, animated);
            DrawHandStatic(g, _game.Human.HoleCards, midX, ClientSize.Height - ch - 28, cw, ch, gap, animated);

            foreach (var ac in _animCards)
            {
                if (ac.Progress <= 0f) continue;
                float t = Ease(ac.Progress);
                float cx = ac.From.X + (ac.To.X - ac.From.X) * t;
                float cy = ac.From.Y + (ac.To.Y - ac.From.Y) * t;

                if (ac.IsFlipping || ac.FlipPhase > 0f)
                {
                    float scaleX = Math.Abs((float)Math.Cos(ac.FlipPhase * Math.PI));
                    DrawCardScaled(g, ac.Card, cx, cy, cw, ch, scaleX);
                }
                else
                {
                    float angle = (1f - Math.Min(1f, ac.Progress)) * 10f;
                    DrawCardRotated(g, ac.Card, cx, cy, cw, ch, angle);
                }
            }

            DrawDealerChip(g);
            DrawPot(g, midX, midY);
        }

        private static void DrawHandStatic(Graphics g, List<Card> hand, int midX, int y,
            int cw, int ch, int gap, HashSet<Card> skip)
        {
            if (hand.Count == 0) return;
            int totalW = hand.Count * cw + (hand.Count - 1) * gap;
            int startX = midX - totalW / 2;
            for (int i = 0; i < hand.Count; i++)
            {
                if (skip.Contains(hand[i])) continue;
                DrawCard(g, hand[i], startX + i * (cw + gap), y, cw, ch);
            }
        }

        private static void DrawCommunityStatic(Graphics g, List<Card> cards, int centerX, int y,
            int cw, int ch, int gap, HashSet<Card> skip)
        {
            if (cards.Count == 0) return;
            int totalW = 5 * cw + 4 * gap;
            int startX = centerX - totalW / 2;
            var bgRect = new Rectangle(startX - 8, y - 6, totalW + 16, ch + 12);
            using var bgBrush = new SolidBrush(Color.FromArgb(30, 0, 0, 0));
            using var bgPath = RoundedPath(bgRect, 10);
            g.FillPath(bgBrush, bgPath);

            for (int i = 0; i < cards.Count; i++)
            {
                if (skip.Contains(cards[i])) continue;
                DrawCard(g, cards[i], startX + i * (cw + gap), y, cw, ch);
            }
        }

        private static void DrawCardRotated(Graphics g, Card card, float x, float y, int w, int h, float angle)
        {
            var gs = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.RotateTransform(angle);
            DrawCard(g, card, -w / 2, -h / 2, w, h);
            g.Restore(gs);
        }

        private static void DrawCardScaled(Graphics g, Card card, float x, float y, int w, int h, float scaleX)
        {
            if (scaleX < 0.02f) return;
            var gs = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.ScaleTransform(scaleX, 1f);
            DrawCard(g, card, -w / 2, -h / 2, w, h);
            g.Restore(gs);
        }

        private void DrawPot(Graphics g, int midX, int midY)
        {
            if (_game == null || _game.Pot <= 0) return;

            string text = $"PULA: {_game.Pot:N2} zł";
            float fontSize = Math.Max(10f, ClientSize.Width * 0.012f);
            using var font = new Font("Georgia", fontSize, FontStyle.Bold);
            var sz = g.MeasureString(text, font);

            int py = midY - (int)(sz.Height / 2) - 10;
            int px = midX - (int)(sz.Width / 2);

            var bgRect = new RectangleF(px - 14, py - 6, sz.Width + 28, sz.Height + 12);
            using var bgPath = RoundedPathF(bgRect, 8);
            using var bgBrush = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            g.FillPath(bgBrush, bgPath);
            using var borderPen = new Pen(Color.FromArgb(160, 130, 40), 1.5f);
            g.DrawPath(borderPen, bgPath);

            using var brush = new SolidBrush(Color.FromArgb(220, 185, 70));
            g.DrawString(text, font, brush, px, py);
        }

        private static GraphicsPath RoundedPathF(RectangleF r, int rad)
        {
            int d = rad * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void DrawBackground(Graphics g)
        {
            var r = ClientRectangle;

            using var bg = new LinearGradientBrush(r,
                Color.FromArgb(16, 70, 45), Color.FromArgb(8, 40, 25), 90f);
            g.FillRectangle(bg, r);

            var ovalRect = new Rectangle(20, 20, r.Width - 40, r.Height - 40);
            using var feltBrush = new SolidBrush(Color.FromArgb(18, 80, 52));
            g.FillEllipse(feltBrush, ovalRect);
            using var ovalBorder = new Pen(Color.FromArgb(100, 78, 22), 3f);
            g.DrawEllipse(ovalBorder, ovalRect);

            var innerOval = new Rectangle(30, 30, r.Width - 60, r.Height - 60);
            using var innerBorder = new Pen(Color.FromArgb(60, 48, 14), 1f);
            g.DrawEllipse(innerBorder, innerOval);
        }



        private void DrawDealerChip(Graphics g)
        {
            if (_game == null) return;
            int cx = ClientSize.Width / 2;
            int aiCardsCount = Math.Max(1, _game.Ai.HoleCards.Count);
            int totalW = aiCardsCount * CardW + (aiCardsCount - 1) * Gap;
            int aiCardsRight = cx + totalW / 2;
            int chipX = aiCardsRight + 8;
            int chipY = 28 + CardH / 2 - 11;
            var rect = new Rectangle(chipX, chipY, 22, 22);
            using var chipBrush = new SolidBrush(Color.FromArgb(210, 175, 60));
            g.FillEllipse(chipBrush, rect);
            using var chipBorder = new Pen(Color.FromArgb(140, 110, 30), 1.5f);
            g.DrawEllipse(chipBorder, rect);
            using var font = new Font("Segoe UI", 8f, FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.FromArgb(50, 35, 5));
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("D", font, textBrush, rect, sf);
        }

        private static void DrawCard(Graphics g, Card card, int x, int y, int w, int h)
        {
            using var shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0));
            FillRoundRect(g, shadow, new Rectangle(x + 3, y + 4, w, h), 7);

            var rect = new Rectangle(x, y, w, h);

            if (card.IsFaceDown)
            {
                using var back = new LinearGradientBrush(rect,
                    Color.FromArgb(90, 15, 15), Color.FromArgb(60, 8, 8), 135f);
                FillRoundRect(g, back, rect, 7);
                using var border = new Pen(Color.FromArgb(180, 60, 60), 1.5f);
                DrawRoundRect(g, border, rect, 7);
                using var pattern = new Pen(Color.FromArgb(100, 20, 20), 1f);
                for (int px = x + 6; px < x + w - 4; px += 8) g.DrawLine(pattern, px, y + 4, px, y + h - 4);
                for (int py = y + 6; py < y + h - 4; py += 8) g.DrawLine(pattern, x + 4, py, x + w - 4, py);
                using var heartFont = new Font("Segoe UI Symbol", w * 0.28f);
                using var heartBrush = new SolidBrush(Color.FromArgb(130, 40, 40));
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("♥", heartFont, heartBrush, new RectangleF(x, y, w, h), sf);
                return;
            }

            using var cardBg = new SolidBrush(Color.FromArgb(253, 248, 238));
            FillRoundRect(g, cardBg, rect, 7);
            using var cardBorder = new Pen(Color.FromArgb(185, 165, 125), 1f);
            DrawRoundRect(g, cardBorder, rect, 7);

            var inkColor = card.IsRed ? Color.FromArgb(175, 18, 18) : Color.FromArgb(12, 12, 12);
            using var ink = new SolidBrush(inkColor);

            float rankSize = Math.Max(8f, w * 0.155f);
            float suitSmSize = Math.Max(7f, w * 0.135f);
            float bigSize = Math.Max(18f, w * 0.34f);

            using var rankFont = new Font("Segoe UI", rankSize, FontStyle.Bold);
            using var suitSmFont = new Font("Segoe UI Symbol", suitSmSize);
            using var bigFont = new Font("Segoe UI Symbol", bigSize);

            g.DrawString(card.RankSymbol, rankFont, ink, x + 3, y + 2);
            g.DrawString(card.SuitSymbol, suitSmFont, ink, x + 4, y + 3 + rankSize);

            var bigSz = g.MeasureString(card.SuitSymbol, bigFont);
            g.DrawString(card.SuitSymbol, bigFont, ink,
                x + (w - bigSz.Width) / 2f + 1, y + (h - bigSz.Height) / 2f + 1);

            var gs = g.Save();
            g.TranslateTransform(x + w - 3, y + h - 1);
            g.RotateTransform(180);
            g.DrawString(card.RankSymbol, rankFont, ink, 0, 0);
            g.DrawString(card.SuitSymbol, suitSmFont, ink, 1, rankSize);
            g.Restore(gs);
        }

        private static void FillRoundRect(Graphics g, Brush b, Rectangle r, int rad)
        { using var p = RoundedPath(r, rad); g.FillPath(b, p); }
        private static void DrawRoundRect(Graphics g, Pen p, Rectangle r, int rad)
        { using var path = RoundedPath(r, rad); g.DrawPath(p, path); }

        private static GraphicsPath RoundedPath(Rectangle r, int rad)
        {
            int d = rad * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}