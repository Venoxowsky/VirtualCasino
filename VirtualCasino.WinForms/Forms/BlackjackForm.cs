using System.Drawing.Drawing2D;
using VirtualCasino.Core.Games;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class BlackjackForm : Form
    {
        private readonly BlackjackGame _game;
        private readonly TableConfig _table;
        private decimal _playerBalance;
        private readonly Action<decimal> _onBalanceChanged;
        private readonly IHistoryService _historyService;
        private readonly int _playerId;
        private int _roundCount = 0;

        private Label _lblBalanceHeader = null!;
        private Label _lblStatus = null!;
        private Label _lblDealerScore = null!;
        private Label _lblPlayerScore = null!;
        private Label _lblSplitScore = null!;
        private Label _lblSplitIndicator = null!;
        private NumericUpDown _nudBet = null!;
        private Button _btnDeal = null!;
        private Button _btnHit = null!;
        private Button _btnStand = null!;
        private Button _btnDouble = null!;
        private Button _btnSurrender = null!;
        private Button _btnSplit = null!;
        private DataGridView _dgHistory = null!;
        private TableCanvas _canvas = null!;

        public BlackjackForm(decimal playerBalance, IHistoryService historyService, int playerId, TableConfig table, Action<decimal> onBalanceChanged)
        {
            _table = table;
            _game = new BlackjackGame(table);
            _playerBalance = playerBalance;
            _historyService = historyService;
            _playerId = playerId;
            _onBalanceChanged = onBalanceChanged;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = $"Virtual Casino — {_table.Name}";
            Size = new Size(1000, 730);
            MinimumSize = new Size(1000, 730);
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(8, 30, 20);
            Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildCanvas();
            BuildOverlayLabels();
            BuildControls();
            BuildHistory();
            UpdateUI();

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private void BuildHeader()
        {
            var pnl = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = Color.FromArgb(5, 20, 13) };
            var lblTitle = new Label
            {
                Text = $"{_table.Icon}  BLACKJACK  {_table.Icon}",
                Font = new Font("Georgia", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(201, 168, 76),
                AutoSize = true,
                Location = new Point(20, 12)
            };
            _lblBalanceHeader = new Label
            {
                Text = $"💰 Saldo: {_playerBalance:N2} zł",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            var btnBack = MakeSmallButton("← Lobby", 0, 17, 100, 28);
            btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBack.Click += (s, e) => Close();
            void PositionBjHeader()
            {
                btnBack.Left = pnl.Width - btnBack.Width - 12;
                _lblBalanceHeader.Location = new Point(btnBack.Left - _lblBalanceHeader.PreferredWidth - 12, 18);
            }
            Load += (s, e) => PositionBjHeader();
            pnl.Resize += (s, e) => PositionBjHeader();
            var lblTableName = new Label
            {
                Text = $"Stawki: {_table.MinBet:N0}–{_table.MaxBet:N0} zł  •  {_table.NumberOfDecks} talie",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 150, 90),
                AutoSize = true,
                Location = new Point(22, 36)
            };
            var sep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(60, 50, 20) };
            pnl.Controls.AddRange(new Control[] { lblTitle, lblTableName, _lblBalanceHeader, btnBack, sep });
            Controls.Add(pnl);
        }

        private void BuildCanvas()
        {
            _canvas = new TableCanvas(_game)
            {
                Location = new Point(10, 62),
                Size = new Size(630, 430),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right
            };
            Controls.Add(_canvas);
        }

        private void BuildOverlayLabels()
        {
            var lblDealerTitle = new Label
            {
                Text = "KRUPIER",
                Font = new Font("Georgia", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(150, 130, 80),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 68),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            _lblDealerScore = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 200, 140),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(105, 66)
            };
            var lblPlayerTitle = new Label
            {
                Text = "TWOJA RĘKA",
                Font = new Font("Georgia", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(150, 130, 80),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 310),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            _lblPlayerScore = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(148, 308)
            };
            _lblSplitScore = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 160, 80),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(340, 308),
                Visible = false
            };
            _lblSplitIndicator = new Label
            {
                Text = "",
                Font = new Font("Georgia", 9f, FontStyle.Italic),
                ForeColor = Color.FromArgb(201, 168, 76),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 292),
                Visible = false
            };
            _lblStatus = new Label
            {
                Text = "Postaw zakład i kliknij Rozdaj.",
                Font = new Font("Georgia", 10f, FontStyle.Italic),
                ForeColor = Color.FromArgb(201, 168, 76),
                BackColor = Color.Transparent,
                Location = new Point(10, 500),
                Size = new Size(630, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.AddRange(new Control[] {
                lblDealerTitle, _lblDealerScore,
                lblPlayerTitle, _lblPlayerScore,
                _lblSplitScore, _lblSplitIndicator,
                _lblStatus
            });

            Resize += (s, e) => RepositionOverlay();
            Load += (s, e) => RepositionOverlay();
        }

        private void RepositionOverlay()
        {
            if (_canvas == null) return;
            int cx = _canvas.Left, cy = _canvas.Top;
            int cw = _canvas.Width, ch = _canvas.Height;

            int dealerLabelY = cy + (int)(ch * 0.03f) + 2;
            int playerLabelY = cy + (int)(ch * 0.53f);

            _lblDealerScore.Location = new Point(cx + 105, dealerLabelY);
            _lblPlayerScore.Location = new Point(cx + 148, playerLabelY);
            _lblSplitScore.Location = new Point(cx + cw / 2 + 20, playerLabelY);
            _lblSplitIndicator.Location = new Point(cx + 18, playerLabelY - 18);

            _lblStatus.Location = new Point(cx, cy + ch + 4);
            _lblStatus.Width = cw;
        }

        private void BuildControls()
        {
            var pnl = new Panel
            {
                Location = new Point(648, 62),
                Size = new Size(334, 480),
                BackColor = Color.FromArgb(6, 22, 16),
                Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom
            };
            Resize += (s, e) =>
            {
                if (pnl == null || !pnl.IsHandleCreated) return;
                pnl.Left = ClientSize.Width - pnl.Width - 10;
                pnl.Height = Math.Max(300, ClientSize.Height - 62 - 145);
            };

            var lblBet = MakeLabel("ZAKŁAD (ZŁ)", 15, 18);
            _nudBet = new NumericUpDown
            {
                Location = new Point(15, 38),
                Size = new Size(160, 32),
                Increment = _table.MinBet,
                DecimalPlaces = 0,
                BackColor = Color.FromArgb(20, 55, 38),
                ForeColor = Color.FromArgb(230, 220, 195),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };
            _nudBet.Minimum = 0;
            _nudBet.Maximum = Math.Max(_table.MaxBet, _playerBalance + 1);
            _nudBet.Minimum = _table.MinBet;
            _nudBet.Maximum = _table.MaxBet;
            _nudBet.Value = Math.Max(_table.MinBet, Math.Min(_table.MaxBet, _playerBalance));

            _nudBet.ValueChanged += (s, e) =>
            {
                if (_game.State != BlackjackState.WaitingForBet) return;
                var bet = _nudBet.Value;
                if (bet > _playerBalance)
                {
                    _nudBet.ForeColor = Color.FromArgb(220, 80, 80);
                    ShowStatus($"Za mało środków! Masz {_playerBalance:N2} zł.", Color.FromArgb(220, 80, 80));
                }
                else if (bet < _table.MinBet)
                {
                    _nudBet.ForeColor = Color.FromArgb(220, 160, 40);
                    ShowStatus($"Minimalna stawka przy tym stole: {_table.MinBet:N2} zł.", Color.FromArgb(220, 160, 40));
                }
                else
                {
                    _nudBet.ForeColor = Color.FromArgb(230, 220, 195);
                    ShowStatus("Postaw zakład i kliknij Rozdaj.", Color.FromArgb(201, 168, 76));
                }
            };

            var quickBetValues = new decimal[] {
                _table.MinBet,
                _table.MinBet * 2,
                _table.MinBet * 5,
                _table.MaxBet / 2,
                _table.MaxBet
            };
            for (int i = 0; i < quickBetValues.Length; i++)
            {
                var bet = quickBetValues[i];
                var label = bet >= 1000 ? $"{bet / 1000:N0}k" : $"{bet:N0}";
                var qb = new Button
                {
                    Text = label,
                    Location = new Point(15 + i * 60, 78),
                    Size = new Size(52, 24),
                    BackColor = Color.FromArgb(20, 50, 32),
                    ForeColor = Color.FromArgb(170, 155, 110),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 8f),
                    Cursor = Cursors.Hand
                };
                qb.FlatAppearance.BorderColor = Color.FromArgb(50, 70, 40);
                qb.Click += (s, e) =>
                {
                    if (bet >= _nudBet.Minimum && bet <= _nudBet.Maximum)
                        _nudBet.Value = bet;
                };
                pnl.Controls.Add(qb);
            }

            var sep = new Panel { Location = new Point(10, 110), Size = new Size(314, 1), BackColor = Color.FromArgb(40, 55, 30) };

            _btnDeal = MakeGoldButton("🃏  ROZDAJ", 15, 120, 304, 48);
            _btnDeal.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            _btnDeal.Click += async (s, e) => await OnDealClick();

            _btnHit = MakeGoldButton("HIT  +", 15, 178, 146, 42);
            _btnHit.BackColor = Color.FromArgb(15, 70, 35);
            _btnHit.Click += async (s, e) => await OnHitClick();

            _btnStand = MakeGoldButton("STAND  ✋", 169, 178, 150, 42);
            _btnStand.BackColor = Color.FromArgb(75, 15, 15);
            _btnStand.Click += async (s, e) => await OnStandClick();

            _btnDouble = MakeGoldButton("DOUBLE ×2", 15, 230, 96, 36);
            _btnDouble.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnDouble.BackColor = Color.FromArgb(55, 45, 8);
            _btnDouble.Click += async (s, e) => await OnDoubleClick();

            _btnSurrender = MakeGoldButton("SURRENDER ½", 119, 230, 100, 36);
            _btnSurrender.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnSurrender.BackColor = Color.FromArgb(55, 20, 8);
            _btnSurrender.Click += (s, e) => OnSurrenderClick();

            _btnSplit = MakeGoldButton("✂  SPLIT", 227, 230, 92, 36);
            _btnSplit.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _btnSplit.BackColor = Color.FromArgb(20, 40, 70);
            _btnSplit.FlatAppearance.BorderColor = Color.FromArgb(80, 120, 200);
            _btnSplit.MouseEnter += (s, e) => _btnSplit.BackColor = Color.FromArgb(30, 55, 95);
            _btnSplit.MouseLeave += (s, e) => _btnSplit.BackColor = Color.FromArgb(20, 40, 70);
            _btnSplit.Click += (s, e) => OnSplitClick();

            var sep2 = new Panel { Location = new Point(10, 276), Size = new Size(314, 1), BackColor = Color.FromArgb(40, 55, 30) };

            var lblRules = new Label
            {
                Text = "ZASADY\n• Blackjack wypłaca 3:2\n• Krupier staje na 17\n• Split: para → 2 osobne ręce\n• Split Asów: po 1 karcie\n• Double Down na 2 kartach",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(90, 115, 85),
                Location = new Point(15, 285),
                Size = new Size(304, 110)
            };

            pnl.Controls.AddRange(new Control[] {
                lblBet, _nudBet, sep,
                _btnDeal, _btnHit, _btnStand,
                _btnDouble, _btnSurrender, _btnSplit,
                sep2, lblRules
            });
            Controls.Add(pnl);
        }

        private void BuildHistory()
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 142,
                BackColor = Color.FromArgb(5, 18, 12)
            };
            var topLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(50, 40, 15) };
            var lblTitle = new Label
            {
                Text = "HISTORIA ROZGRYWEK",
                Font = new Font("Georgia", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(130, 110, 60),
                Location = new Point(10, 5),
                AutoSize = true
            };
            var pnlTitle = new Panel { Dock = DockStyle.Top, Height = 22, BackColor = Color.FromArgb(5, 18, 12) };
            pnlTitle.Controls.Add(lblTitle);

            _dgHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(5, 18, 12),
                ForeColor = Color.FromArgb(200, 185, 150),
                GridColor = Color.FromArgb(28, 42, 22),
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
            _dgHistory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(8, 26, 15);
            _dgHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(150, 130, 70);
            _dgHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _dgHistory.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            _dgHistory.DefaultCellStyle.BackColor = Color.FromArgb(7, 22, 13);
            _dgHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(18, 48, 28);
            _dgHistory.DefaultCellStyle.SelectionForeColor = Color.FromArgb(220, 200, 150);
            _dgHistory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(10, 30, 18);

            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Round", HeaderText = "#", Width = 36 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "PlayerHand", HeaderText = "Twoja ręka", Width = 200 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "DealerHand", HeaderText = "Krupier", Width = 160 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "PS", HeaderText = "Pkt", Width = 46 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "DS", HeaderText = "Krup.", Width = 52 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Bet", HeaderText = "Zakład", Width = 80 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", HeaderText = "Wynik", Width = 130 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { Name = "Payout", HeaderText = "Wypłata", Width = 90 });

            pnl.Controls.Add(_dgHistory);
            pnl.Controls.Add(pnlTitle);
            pnl.Controls.Add(topLine);
            Controls.Add(pnl);
        }

        private async Task OnDealClick()
        {
            if (_game.State == BlackjackState.RoundOver)
                _game.NewRound();

            if (_game.State != BlackjackState.WaitingForBet) return;

            var bet = (decimal)_nudBet.Value;
            if (bet > _playerBalance)
            {
                ShowStatus($"❌  Za mało środków! Twoje saldo: {_playerBalance:N2} zł.", Color.FromArgb(220, 70, 70));
                _nudBet.ForeColor = Color.FromArgb(220, 80, 80);
                return;
            }
            if (bet < _table.MinBet)
            {
                ShowStatus($"❌  Minimalna stawka przy tym stole: {_table.MinBet:N2} zł.", Color.FromArgb(220, 150, 40));
                _nudBet.ForeColor = Color.FromArgb(220, 160, 40);
                return;
            }
            if (bet > _table.MaxBet)
            {
                ShowStatus($"❌  Maksymalna stawka przy tym stole: {_table.MaxBet:N2} zł.", Color.FromArgb(220, 150, 40));
                _nudBet.ForeColor = Color.FromArgb(220, 160, 40);
                return;
            }
            _nudBet.ForeColor = Color.FromArgb(230, 220, 195);

            _playerBalance -= bet;
            RefreshBalance();
            _game.PlaceBet(bet);

            _canvas.AnimateDeal(_game.DealerHand, _game.PlayerHand);
            await WaitForAnimation();
            UpdateUI();

            if (_game.State == BlackjackState.RoundOver) await FinalizeRound();
        }

        private async Task OnHitClick()
        {
            if (_game.State != BlackjackState.PlayerTurn) return;
            _game.Hit();
            var hitCard = _game.IsSplit
                ? _game.SplitHands[_game.ActiveHandIndex][^1]
                : _game.PlayerHand[^1];
            _canvas.AnimateNewCard(hitCard, false, _game.ActiveHandIndex);
            await WaitForAnimation();
            UpdateUI();
            if (_game.State == BlackjackState.RoundOver) await FinalizeRound();
        }

        private async Task OnStandClick()
        {
            if (_game.State != BlackjackState.PlayerTurn) return;
            if (_game.IsSplit && _game.ActiveHandIndex < _game.SplitHands.Count - 1)
            {
                _game.Stand();
                UpdateUI();
                return;
            }

            DisableButtons();

            var hiddenCard = _game.DealerHand.FirstOrDefault(c => c.IsFaceDown);
            int dealerCountBefore = _game.DealerHand.Count;

            _game.Stand();

            if (hiddenCard != null)
            {
                _canvas.AnimateFlip(hiddenCard);
                await WaitForAnimation();
            }

            for (int i = dealerCountBefore; i < _game.DealerHand.Count; i++)
            {
                _canvas.AnimateNewCard(_game.DealerHand[i], true);
                await WaitForAnimation();
                await Task.Delay(80);
            }

            UpdateUI();
            if (_game.State == BlackjackState.RoundOver) await FinalizeRound();
        }

        private async Task OnDoubleClick()
        {
            if (!_game.CanDouble) return;
            var extra = _game.CurrentBet;
            if (extra > _playerBalance) { ShowStatus("Brak środków na Double Down!", Color.FromArgb(210, 60, 60)); return; }
            _playerBalance -= extra;
            RefreshBalance();
            _game.DoubleDown();
            var doubleCard = _game.PlayerHand[^1];
            _canvas.AnimateNewCard(doubleCard, false);
            await WaitForAnimation();
            UpdateUI();
            if (_game.State == BlackjackState.RoundOver) await FinalizeRound();
        }

        private void OnSurrenderClick()
        {
            if (!_game.CanSurrender) return;
            _game.Surrender();
            _canvas.Refresh();
            FinalizeRoundSync();
        }

        private void OnSplitClick()
        {
            if (!_game.CanSplit) return;

            if (_game.CurrentBet > _playerBalance)
            {
                ShowStatus("Brak środków na Split!", Color.FromArgb(210, 60, 60));
                return;
            }

            _playerBalance -= _game.CurrentBet;
            RefreshBalance();
            _game.Split();

            if (_game.IsSplit)
            {
                _canvas.AnimateSplit(_game.SplitHands[0], _game.SplitHands[1]);
            }

            UpdateUI();

            if (_game.State == BlackjackState.RoundOver)
                _ = WaitForAnimation().ContinueWith(_ => Invoke(async () => await FinalizeRound()));
        }

        private async Task WaitForAnimation()
        {
            while (_canvas.IsAnimating)
                await Task.Delay(16);
        }

        private async Task FinalizeRound()
        {
            await Task.Delay(300);
            ApplyPayout();
            AddHistoryRow();
            UpdateUI();
        }

        private void FinalizeRoundSync()
        {
            ApplyPayout();
            AddHistoryRow();
            UpdateUI();
        }

        private void ApplyPayout()
        {
            if (_game.Payout > 0)
            {
                _playerBalance += _game.Payout;
                RefreshBalance();
            }
        }

        private async void AddHistoryRow()
        {
            int round = ++_roundCount;

            string playerHandStr;
            int ps, ds;
            ds = BlackjackGame.GetHandValue(_game.DealerHand);

            if (_game.IsSplit)
            {
                playerHandStr = $"[1] {string.Join(" ", _game.SplitHands[0])}  |  [2] {string.Join(" ", _game.SplitHands[1])}";
                ps = BlackjackGame.GetHandValue(_game.SplitHands[0]);
            }
            else
            {
                playerHandStr = string.Join(" ", _game.PlayerHand);
                ps = BlackjackGame.GetHandValue(_game.PlayerHand);
            }

            string resultText = _game.IsSplit
                ? $"✂ Split: {string.Join(" / ", _game.SplitResults.ConvertAll(r => r.Outcome switch
                {
                    BlackjackOutcome.PlayerWin => "✅",
                    BlackjackOutcome.DealerWin => "❌",
                    _ => "🟡"
                }))}"
                : _game.Outcome switch
                {
                    BlackjackOutcome.PlayerBlackjack => "✨ BLACKJACK!",
                    BlackjackOutcome.PlayerWin => "✅ Wygrana",
                    BlackjackOutcome.DealerWin => "❌ Przegrana",
                    BlackjackOutcome.Push => "🟡 Remis",
                    _ => "-"
                };

            decimal totalBet = _game.IsSplit ? _game.CurrentBet * 2 : _game.CurrentBet;
            string payoutText = _game.Payout > 0
                ? $"+{_game.Payout:N2} zł"
                : $"-{totalBet:N2} zł";

            int rowIdx = _dgHistory.Rows.Add(round, playerHandStr,
                string.Join(" ", _game.DealerHand), ps, ds,
                $"{totalBet:N2} zł", resultText, payoutText);

            Color rowColor = _game.Outcome switch
            {
                BlackjackOutcome.PlayerWin or BlackjackOutcome.PlayerBlackjack => Color.FromArgb(70, 200, 90),
                BlackjackOutcome.DealerWin => Color.FromArgb(210, 70, 70),
                _ => Color.FromArgb(210, 175, 60)
            };
            _dgHistory.Rows[rowIdx].Cells["Result"].Style.ForeColor = rowColor;
            _dgHistory.Rows[rowIdx].Cells["Payout"].Style.ForeColor = rowColor;

            if (_dgHistory.Rows.Count > 0)
                _dgHistory.FirstDisplayedScrollingRowIndex = _dgHistory.Rows.Count - 1;

            var sessionResult = _game.Outcome switch
            {
                BlackjackOutcome.PlayerWin or BlackjackOutcome.PlayerBlackjack => SessionResult.Win,
                BlackjackOutcome.Push => SessionResult.Push,
                _ => SessionResult.Loss
            };
            await _historyService.RecordSessionAsync(
                _playerId, GameType.Blackjack,
                totalBet, _game.Payout, sessionResult,
                _game.IsSplit ? $"Split — {resultText}" : $"Gracz: {ps} pkt, Krupier: {ds} pkt"
            );
        }

        private void UpdateUI()
        {
            _canvas.Refresh();

            bool isSplit = _game.IsSplit;
            int activeIdx = _game.ActiveHandIndex;

            if (isSplit)
            {
                var h1 = _game.SplitHands[0];
                var h2 = _game.SplitHands[1];
                _lblPlayerScore.Text = $"Ręka 1: {BlackjackGame.GetHandValue(h1)}";
                _lblSplitScore.Text = $"Ręka 2: {BlackjackGame.GetHandValue(h2)}";
                _lblSplitScore.Visible = true;
                _lblSplitIndicator.Text = $"► Aktywna: Ręka {activeIdx + 1}";
                _lblSplitIndicator.Visible = true;

                _lblPlayerScore.ForeColor = activeIdx == 0
                    ? Color.FromArgb(80, 210, 100)
                    : Color.FromArgb(120, 120, 80);
                _lblSplitScore.ForeColor = activeIdx == 1
                    ? Color.FromArgb(80, 210, 100)
                    : Color.FromArgb(120, 120, 80);
            }
            else
            {
                int ps = BlackjackGame.GetHandValue(_game.PlayerHand);
                _lblPlayerScore.Text = _game.PlayerHand.Count > 0 ? ps.ToString() : "";
                _lblPlayerScore.ForeColor = Color.FromArgb(80, 210, 100);
                _lblSplitScore.Visible = false;
                _lblSplitIndicator.Visible = false;
            }

            int ds = BlackjackGame.GetHandValue(_game.DealerHand);
            _lblDealerScore.Text = _game.DealerHand.Count > 0 ? ds.ToString() : "";

            bool waiting = _game.State == BlackjackState.WaitingForBet;
            bool playerTurn = _game.State == BlackjackState.PlayerTurn;
            bool roundOver = _game.State == BlackjackState.RoundOver;

            _btnDeal.Enabled = waiting || roundOver;
            _btnDeal.Text = roundOver ? "🔄  NOWA RUNDA" : "🃏  ROZDAJ";
            _btnHit.Enabled = playerTurn;
            _btnStand.Enabled = playerTurn;
            _btnDouble.Enabled = _game.CanDouble;
            _btnSurrender.Enabled = _game.CanSurrender;
            _btnSplit.Enabled = _game.CanSplit && _game.CurrentBet <= _playerBalance;
            _nudBet.Enabled = waiting || roundOver;

            ShowStatus(_game.StatusMessage, _game.Outcome switch
            {
                BlackjackOutcome.PlayerWin or BlackjackOutcome.PlayerBlackjack => Color.FromArgb(80, 210, 100),
                BlackjackOutcome.DealerWin => Color.FromArgb(210, 80, 80),
                BlackjackOutcome.Push => Color.FromArgb(210, 175, 60),
                _ => Color.FromArgb(201, 168, 76)
            });
        }

        private void DisableButtons()
        {
            _btnHit.Enabled = false;
            _btnStand.Enabled = false;
            _btnDouble.Enabled = false;
            _btnSurrender.Enabled = false;
            _btnSplit.Enabled = false;
        }

        private void ShowStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }

        private void RefreshBalance()
        {
            _lblBalanceHeader.Text = $"💰 Saldo: {_playerBalance:N2} zł";
            _lblBalanceHeader.ForeColor = _playerBalance > 0
                ? Color.FromArgb(80, 210, 100)
                : Color.FromArgb(210, 80, 80);

            if (_nudBet != null && _game.State == BlackjackState.WaitingForBet)
            {
                _nudBet.ForeColor = _nudBet.Value > _playerBalance
                    ? Color.FromArgb(220, 80, 80)
                    : Color.FromArgb(230, 220, 195);
            }

            _onBalanceChanged(_playerBalance);
        }

        private static Label MakeLabel(string text, int x, int y) => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 130, 80),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
        };

        private static Button MakeSmallButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(22, 42, 28),
                ForeColor = Color.FromArgb(155, 140, 95),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(48, 65, 35);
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
    }

    public class TableCanvas : Control
    {
        private readonly BlackjackGame _game;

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
        private const float SPEED = 0.09f;
        private const float FLIP_SPEED = 0.1f;

        private int CardW => Math.Max(65, Math.Min(130, ClientSize.Width / 9));
        private int CardH => (int)(CardW * 1.475f);
        private int CardGap => Math.Max(8, CardW / 4);

        private int DealerY => (int)(ClientSize.Height * 0.05f);
        private int PlayerY => (int)(ClientSize.Height * 0.55f);
        private int MarginX => 20;

        private int SplitRightX => ClientSize.Width / 2 + 10;

        private int AvailableWidthFull => ClientSize.Width - MarginX * 2 - CardW;
        private int AvailableWidthHalf => ClientSize.Width / 2 - MarginX - 20;

        private PointF DeckOrigin => new PointF(ClientSize.Width - CardW - 10, DealerY);

        public bool IsAnimating => _animCards.Exists(a => !a.Done);

        public TableCanvas(BlackjackGame game)
        {
            _game = game;
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(13, 59, 46);

            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += (s, e) => TickAnimation();
        }

        private int GetCardX(int cardIndex, int handCount, int baseX, int availableWidth)
        {
            int gap = CalcGap(handCount, availableWidth, CardW);
            return baseX + cardIndex * (CardW + gap);
        }

        public void AnimateDeal(List<Card> dealerHand, List<Card> playerHand)
        {
            _animCards.Clear();
            int W = CardW, gap = CardGap;

            var sequence = new (Card card, int x, int y, int delaySteps)[]
            {
                (playerHand[0], GetCardX(0, 2, MarginX, AvailableWidthFull), PlayerY, 0),
                (dealerHand[0], GetCardX(0, 2, MarginX, AvailableWidthFull), DealerY, 4),
                (playerHand[1], GetCardX(1, 2, MarginX, AvailableWidthFull), PlayerY, 8),
                (dealerHand[1], GetCardX(1, 2, MarginX, AvailableWidthFull), DealerY, 12),
            };

            foreach (var (card, tx, ty, delay) in sequence)
            {
                _animCards.Add(new AnimCard
                {
                    Card = card,
                    From = DeckOrigin,
                    To = new PointF(tx, ty),
                    Progress = -delay * SPEED
                });
            }
            _timer.Start();
        }

        public void AnimateNewCard(Card card, bool isDealer, int handIndex = 0)
        {
            List<Card> targetHand;
            int availW;
            int baseX;

            if (isDealer)
            {
                targetHand = _game.DealerHand;
                availW = AvailableWidthFull;
                baseX = MarginX;
            }
            else if (_game.IsSplit)
            {
                targetHand = _game.SplitHands[handIndex];
                availW = AvailableWidthHalf;
                baseX = handIndex == 0 ? MarginX : SplitRightX;
            }
            else
            {
                targetHand = _game.PlayerHand;
                availW = AvailableWidthFull;
                baseX = MarginX;
            }

            int count = targetHand.Count;
            int tx = GetCardX(count - 1, count, baseX, availW);
            int ty = isDealer ? DealerY : PlayerY;

            _animCards.Add(new AnimCard
            {
                Card = card,
                From = DeckOrigin,
                To = new PointF(tx, ty),
                Progress = 0
            });
            _timer.Start();
        }

        public void AnimateSplit(List<Card> hand1, List<Card> hand2)
        {
            _animCards.Clear();
            int W = CardW, gap = CardGap;
            int py = PlayerY;

            var oldPos0 = new PointF(MarginX, py);
            var oldPos1 = new PointF(MarginX + W + gap, py);

            _animCards.Add(new AnimCard
            {
                Card = hand1[0],
                From = oldPos0,
                To = new PointF(GetCardX(0, 2, MarginX, AvailableWidthHalf), py),
                Progress = 0.5f
            });
            _animCards.Add(new AnimCard
            {
                Card = hand2[0],
                From = oldPos1,
                To = new PointF(GetCardX(0, 2, SplitRightX, AvailableWidthHalf), py),
                Progress = 0
            });
            _animCards.Add(new AnimCard
            {
                Card = hand1[1],
                From = DeckOrigin,
                To = new PointF(GetCardX(1, 2, MarginX, AvailableWidthHalf), py),
                Progress = -4 * SPEED
            });
            _animCards.Add(new AnimCard
            {
                Card = hand2[1],
                From = DeckOrigin,
                To = new PointF(GetCardX(1, 2, SplitRightX, AvailableWidthHalf), py),
                Progress = -8 * SPEED
            });
            _timer.Start();
        }

        public void AnimateFlip(Card card)
        {
            var existing = _animCards.Find(a => a.Card == card);
            if (existing != null)
            {
                existing.IsFlipping = true;
                existing.FlipPhase = 0f;
            }
            else
            {
                int idx = _game.DealerHand.IndexOf(card);
                int tx = GetCardX(idx, _game.DealerHand.Count, MarginX, AvailableWidthFull);
                _animCards.Add(new AnimCard
                {
                    Card = card,
                    From = new PointF(tx, DealerY),
                    To = new PointF(tx, DealerY),
                    Progress = 1f,
                    IsFlipping = true,
                    FlipPhase = 0f
                });
            }
            _timer.Start();
        }

        private void TickAnimation()
        {
            bool anyActive = false;
            foreach (var ac in _animCards)
            {
                if (ac.Progress < 1f)
                {
                    ac.Progress = Math.Min(1f, ac.Progress + SPEED);
                    anyActive = true;
                }
                if (ac.IsFlipping)
                {
                    ac.FlipPhase = Math.Min(1f, ac.FlipPhase + FLIP_SPEED);
                    if (ac.FlipPhase >= 0.5f && ac.Card.IsFaceDown)
                        ac.Card.IsFaceDown = false;
                    if (ac.FlipPhase >= 1f)
                        ac.IsFlipping = false;
                    anyActive = true;
                }
            }

            _animCards.RemoveAll(a => a.Done);

            Invalidate();
            if (!anyActive) _timer.Stop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int cW = CardW, cH = CardH;

            DrawBackground(g);
            DrawDeckIcon(g);

            var animatedCards = new HashSet<Card>(_animCards.Select(a => a.Card));

            DrawHandStatic(g, _game.DealerHand, MarginX, DealerY, animatedCards, AvailableWidthFull, cW, cH);

            if (_game.IsSplit)
            {
                DrawHandStatic(g, _game.SplitHands[0], MarginX, PlayerY, animatedCards, AvailableWidthHalf, cW, cH);
                DrawHandStatic(g, _game.SplitHands[1], SplitRightX, PlayerY, animatedCards, AvailableWidthHalf, cW, cH);
                DrawSplitDecorations(g);
            }
            else
            {
                DrawHandStatic(g, _game.PlayerHand, MarginX, PlayerY, animatedCards, AvailableWidthFull, cW, cH);
            }

            foreach (var ac in _animCards)
            {
                if (ac.Progress <= 0f) continue;

                float t = EaseOutCubic(Math.Min(1f, ac.Progress));
                float cx = ac.From.X + (ac.To.X - ac.From.X) * t;
                float cy = ac.From.Y + (ac.To.Y - ac.From.Y) * t;

                if (ac.IsFlipping || (ac.FlipPhase > 0f && ac.FlipPhase < 1f))
                {
                    float phase = ac.FlipPhase;
                    float scaleX = Math.Abs((float)Math.Cos(phase * Math.PI));
                    DrawCardScaled(g, ac.Card, (int)cx, (int)cy, cW, cH, scaleX);
                }
                else
                {
                    float flyAngle = (1f - Math.Min(1f, ac.Progress)) * 8f;
                    DrawCardRotated(g, ac.Card, cx, cy, cW, cH, flyAngle);
                }
            }
        }

        private static float EaseOutCubic(float t) => 1f - (float)Math.Pow(1 - t, 3);

        private void DrawDeckIcon(Graphics g)
        {
            var origin = DeckOrigin;
            int dW = CardW, dH = CardH;
            for (int i = 2; i >= 0; i--)
            {
                var r = new Rectangle((int)origin.X - i, (int)origin.Y + i, dW, dH);
                using var bg = new SolidBrush(Color.FromArgb(22, 40, 100));
                FillRoundRect(g, bg, r, 6);
                using var border = new Pen(Color.FromArgb(140, 115, 35), 1f);
                DrawRoundRect(g, border, r, 6);
            }
        }

        private static int CalcGap(int cardCount, int availableWidth, int cardW)
        {
            if (cardCount <= 1) return 14;
            int maxGap = 14;
            int minGap = -20;
            int gap = (availableWidth - cardW) / (cardCount - 1) - cardW;
            return Math.Max(minGap, Math.Min(maxGap, gap));
        }

        private static void DrawHandStatic(Graphics g, List<Card> hand, int originX, int originY,
            HashSet<Card> skip, int availableWidth, int cardW, int cardH)
        {
            int gap = CalcGap(hand.Count, availableWidth, cardW);
            for (int i = 0; i < hand.Count; i++)
            {
                if (skip.Contains(hand[i])) continue;
                DrawCard(g, hand[i], originX + i * (cardW + gap), originY, cardW, cardH);
            }
        }

        private void DrawSplitDecorations(Graphics g)
        {
            using var sepPen = new Pen(Color.FromArgb(80, 65, 20), 1f);
            sepPen.DashStyle = DashStyle.Dash;
            int midX = ClientSize.Width / 2;
            g.DrawLine(sepPen, midX, PlayerY - 10, midX, ClientSize.Height - 10);

            if (_game.State == BlackjackState.PlayerTurn)
            {
                int activeX = _game.ActiveHandIndex == 0 ? MarginX - 5 : SplitRightX - 5;
                int boxW = AvailableWidthHalf + 10;
                using var glowPen = new Pen(Color.FromArgb(80, 201, 168, 76), 2f);
                g.DrawRectangle(glowPen, activeX, PlayerY - 8, boxW, CardH + 20);
            }
        }

        private static void DrawCardRotated(Graphics g, Card card, float x, float y, int w, int h, float angleDeg)
        {
            var gs = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.RotateTransform(angleDeg);
            DrawCard(g, card, -w / 2, -h / 2, w, h);
            g.Restore(gs);
        }

        private static void DrawCardScaled(Graphics g, Card card, int x, int y, int w, int h, float scaleX)
        {
            if (scaleX < 0.02f) return;
            var gs = g.Save();
            g.TranslateTransform(x + w / 2f, y + h / 2f);
            g.ScaleTransform(scaleX, 1f);
            DrawCard(g, card, -w / 2, -h / 2, w, h);
            g.Restore(gs);
        }

        private void DrawBackground(Graphics g)
        {
            var b = ClientRectangle;
            using var bg = new SolidBrush(Color.FromArgb(13, 59, 46));
            g.FillRectangle(bg, b);
            using var border = new Pen(Color.FromArgb(90, 72, 20), 2f);
            g.DrawRectangle(border, 1, 1, b.Width - 2, b.Height - 2);
            using var oval = new Pen(Color.FromArgb(55, 45, 12), 1f);
            g.DrawEllipse(oval, 25, 15, b.Width - 50, b.Height - 30);
            using var mid = new Pen(Color.FromArgb(30, 55, 35), 1f);
            g.DrawLine(mid, 20, b.Height / 2, b.Width - 20, b.Height / 2);
        }

        private static void DrawCard(Graphics g, Card card, int x, int y, int w, int h)
        {
            using var shadow = new SolidBrush(Color.FromArgb(55, 0, 0, 0));
            FillRoundRect(g, shadow, new Rectangle(x + 3, y + 3, w, h), 7);

            var rect = new Rectangle(x, y, w, h);

            if (card.IsFaceDown)
            {
                using var back = new LinearGradientBrush(rect,
                    Color.FromArgb(28, 48, 118), Color.FromArgb(18, 32, 88), 135f);
                FillRoundRect(g, back, rect, 7);
                using var bb = new Pen(Color.FromArgb(201, 168, 76), 1.5f);
                DrawRoundRect(g, bb, rect, 7);
                using var grid = new Pen(Color.FromArgb(38, 70, 150), 1f);
                for (int px = x + 6; px < x + w - 4; px += 9) g.DrawLine(grid, px, y + 4, px, y + h - 4);
                for (int py = y + 6; py < y + h - 4; py += 9) g.DrawLine(grid, x + 4, py, x + w - 4, py);
                return;
            }

            using var cardBg = new SolidBrush(Color.FromArgb(252, 248, 236));
            FillRoundRect(g, cardBg, rect, 7);
            using var cardBorder = new Pen(Color.FromArgb(190, 170, 130), 1f);
            DrawRoundRect(g, cardBorder, rect, 7);

            var inkColor = card.IsRed ? Color.FromArgb(175, 18, 18) : Color.FromArgb(12, 12, 12);
            using var ink = new SolidBrush(inkColor);

            float rankSize = Math.Max(8f, w * 0.16f);
            float suitSmSize = Math.Max(7f, w * 0.14f);
            float bigSuitSize = Math.Max(16f, w * 0.34f);

            using var rankFont = new Font("Segoe UI", rankSize, FontStyle.Bold);
            using var suitSmFont = new Font("Segoe UI Symbol", suitSmSize);
            using var bigFont = new Font("Segoe UI Symbol", bigSuitSize);

            g.DrawString(card.RankSymbol, rankFont, ink, x + 4, y + 3);
            g.DrawString(card.SuitSymbol, suitSmFont, ink, x + 5, y + 3 + rankSize + 2);

            var sz = g.MeasureString(card.SuitSymbol, bigFont);
            g.DrawString(card.SuitSymbol, bigFont, ink,
                x + (w - sz.Width) / 2f + 2,
                y + (h - sz.Height) / 2f + 2);

            var gs = g.Save();
            g.TranslateTransform(x + w - 4, y + h - 2);
            g.RotateTransform(180);
            g.DrawString(card.RankSymbol, rankFont, ink, 0, 0);
            g.DrawString(card.SuitSymbol, suitSmFont, ink, 1, rankSize + 2);
            g.Restore(gs);
        }

        private static void FillRoundRect(Graphics g, Brush brush, Rectangle r, int radius)
        {
            using var path = RoundedPath(r, radius);
            g.FillPath(brush, path);
        }

        private static void DrawRoundRect(Graphics g, Pen pen, Rectangle r, int radius)
        {
            using var path = RoundedPath(r, radius);
            g.DrawPath(pen, path);
        }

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