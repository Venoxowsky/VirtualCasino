using System.Security.Cryptography;
using System.Drawing.Drawing2D;
using VirtualCasino.Core.Games;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class RouletteForm : Form
    {
        private RouletteGame _game = null!;
        private readonly IHistoryService _historyService;
        private readonly int _playerId;
        private readonly Action<decimal> _onBalanceChanged;

        private RouletteWheelCanvas _wheel = null!;
        private BettingTableCanvas _table = null!;
        private Label _lblBalance = null!;
        private Label _lblStatus = null!;
        private Label _lblLastResults = null!;
        private Button _btnSpin = null!;
        private Button _btnClear = null!;
        private NumericUpDown _nudChip = null!;
        private DataGridView _dgHistory = null!;
        private int _roundCount = 0;
        private readonly List<int> _lastResults = new();

        private System.Threading.Timer? _countdownTimer;
        private int _countdownSeconds = 60;
        private int _bettingSeconds = 60;
        private int _closedSeconds = 5;
        private bool _bettingOpen = true;
        private bool _autoRunning = false;
        private Label _lblCountdown = null!;
        private Panel _pnlCountdown = null!;

        public RouletteForm(decimal balance, IHistoryService historyService,
            int playerId, Action<decimal> onBalanceChanged)
        {
            _historyService = historyService;
            _playerId = playerId;
            _onBalanceChanged = onBalanceChanged;
            InitializeComponent();
            NewGame(balance);
        }

        private void NewGame(decimal balance)
        {
            _game = new RouletteGame(balance);
            _table.SetGame(_game);
            _wheel.SetGame(_game);
            RefreshUI();
        }

        private void InitializeComponent()
        {
            Text = "Virtual Casino — Ruletka Europejska";
            WindowState = FormWindowState.Maximized;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(8, 20, 14);
            Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildWheel();
            BuildBettingTable();
            BuildRightPanel();
            BuildHistory();

            Resize += (s, e) => RepositionControls();
            Load += (s, e) => RepositionControls();
            FormClosing += (s, e) => { _countdownTimer?.Dispose(); };
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private void BuildHeader()
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Color.FromArgb(5, 14, 9)
            };

            var lblTitle = new Label
            {
                Text = "◉  RULETKA EUROPEJSKA  ◉",
                Font = new Font("Georgia", 17f, FontStyle.Bold),
                ForeColor = Color.FromArgb(190, 155, 50),
                AutoSize = true,
                Location = new Point(20, 13)
            };

            _lblBalance = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            var btnBack = new Button
            {
                Text = "← Lobby",
                Size = new Size(90, 28),
                Location = new Point(900, 15),
                BackColor = Color.FromArgb(20, 40, 22),
                ForeColor = Color.FromArgb(145, 130, 85),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnBack.FlatAppearance.BorderColor = Color.FromArgb(45, 60, 30);
            btnBack.Click += (s, e) => { _onBalanceChanged(_game.Balance); Close(); };
            void PositionRlHeader()
            {
                btnBack.Location = new Point(pnl.Width - btnBack.Width - 12, 15);
                _lblBalance.Location = new Point(btnBack.Left - _lblBalance.PreferredWidth - 12, 18);
            }
            pnl.Resize += (s, e) => PositionRlHeader();
            Load += (s, e) => PositionRlHeader();

            var sep = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(80, 65, 18)
            };

            pnl.Controls.AddRange(new Control[] { lblTitle, _lblBalance, btnBack, sep });
            Controls.Add(pnl);
        }

        private void BuildWheel()
        {
            _wheel = new RouletteWheelCanvas
            {
                Location = new Point(10, 68),
                Size = new Size(420, 420)
            };
            Controls.Add(_wheel);

            _lblLastResults = new Label
            {
                Location = new Point(10, 496),
                Size = new Size(420, 24),
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(140, 120, 60),
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Ostatnie wyniki: —"
            };
            Controls.Add(_lblLastResults);

            _lblStatus = new Label
            {
                Location = new Point(10, 522),
                Size = new Size(420, 28),
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(190, 160, 70),
                Font = new Font("Georgia", 10f, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Postaw zakłady i zakręć kołem."
            };
            Controls.Add(_lblStatus);

            _pnlCountdown = new Panel
            {
                BackColor = Color.FromArgb(6, 18, 11),
                Location = new Point(10, 560),
                Size = new Size(420, 50)
            };
            _lblCountdown = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 100),
                BackColor = Color.Transparent,
                Text = ""
            };
            _pnlCountdown.Controls.Add(_lblCountdown);
            Controls.Add(_pnlCountdown);
        }

        private void BuildBettingTable()
        {
            _table = new BettingTableCanvas
            {
                Location = new Point(440, 68),
                Size = new Size(680, 480)
            };
            _table.BetPlaced += OnBetPlaced;
            Controls.Add(_table);
        }

        private void BuildRightPanel()
        {
            var pnl = new Panel
            {
                Size = new Size(200, 300),
                BackColor = Color.FromArgb(6, 18, 11),
                Tag = "rightPanel"
            };

            var lblChip = new Label
            {
                Text = "ŻETON (ZŁ)",
                Location = new Point(10, 12),
                AutoSize = true,
                ForeColor = Color.FromArgb(130, 110, 60),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _nudChip = new NumericUpDown
            {
                Location = new Point(10, 30),
                Size = new Size(178, 32),
                DecimalPlaces = 0,
                Minimum = 1,
                Maximum = 10000,
                Value = 10,
                BackColor = Color.FromArgb(15, 40, 22),
                ForeColor = Color.FromArgb(230, 215, 175),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };
            _nudChip.ValueChanged += (s, e) => _table.ChipValue = (decimal)_nudChip.Value;

            var chipAmounts = new[] { 1, 5, 10, 50, 100, 500 };
            int btnW = 54, btnH = 24, btnGap = 4;
            for (int i = 0; i < chipAmounts.Length; i++)
            {
                int v = chipAmounts[i];
                int col = i % 3;
                int row = i / 3;
                int bx = 10 + col * (btnW + btnGap);
                int by = 72 + row * (btnH + btnGap);
                var chipBtn = MakeChipButton(v.ToString(), bx, by, btnW, btnH);
                int captured = v;
                chipBtn.Click += (s, e) => { _nudChip.Value = captured; };
                pnl.Controls.Add(chipBtn);
            }

            var sep1 = new Panel
            {
                Location = new Point(0, 135),
                Size = new Size(200, 1),
                BackColor = Color.FromArgb(40, 32, 10)
            };

            _btnClear = MakeButton("🗑  WYCZYŚĆ", Color.FromArgb(55, 15, 15), 10, 145, 178, 36);
            _btnClear.Click += (s, e) => OnClear();

            _btnSpin = MakeButton("◉  ZAKRĘĆ TERAZ", Color.FromArgb(110, 78, 8), 10, 189, 178, 36);
            _btnSpin.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _btnSpin.FlatAppearance.BorderColor = Color.FromArgb(160, 120, 30);
            _btnSpin.Click += async (s, e) => await SpinNow();

            var btnAuto = MakeButton("⏱  AUTO-RUNDY", Color.FromArgb(18, 55, 30), 10, 233, 178, 34);
            btnAuto.Tag = "btnAuto";
            btnAuto.Click += (s, e) => ToggleAutoRounds(btnAuto);

            pnl.Controls.AddRange(new Control[] {
                lblChip, _nudChip, sep1, _btnClear, _btnSpin, btnAuto
            });
            pnl.Tag = "rightPanel";
            Controls.Add(pnl);
        }

        private void RepositionControls()
        {
            int histH = 135;
            int headerH = 58;
            int rightW = 195;
            int margin = 10;
            int usableH = ClientSize.Height - headerH - histH;
            int usableW = ClientSize.Width;

            int wheelSize = Math.Min((int)(usableW * 0.28f), (int)(usableH * 0.92f));
            wheelSize = Math.Max(180, Math.Min(440, wheelSize));
            _wheel.Size = new Size(wheelSize, wheelSize);
            _wheel.Location = new Point(margin, headerH + (usableH - wheelSize) / 2);

            int labelY = headerH + (usableH - wheelSize) / 2 + wheelSize + 4;
            _lblLastResults.Location = new Point(margin, labelY);
            _lblLastResults.Width = wheelSize;
            _lblStatus.Location = new Point(margin, labelY + 22);
            _lblStatus.Width = wheelSize;
            _pnlCountdown.Location = new Point(margin, labelY + 52);
            _pnlCountdown.Width = wheelSize;

            foreach (Control c in Controls)
                if (c.Tag?.ToString() == "rightPanel")
                    c.Location = new Point(usableW - rightW - margin, headerH + margin);

            int tableX = margin + wheelSize + margin;
            int tableW = usableW - tableX - rightW - margin * 2;
            int tableH = usableH - margin * 2;
            _table.Location = new Point(tableX, headerH + margin);
            _table.Size = new Size(Math.Max(300, tableW), Math.Max(200, tableH));
        }

        private void BuildHistory()
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 135,
                BackColor = Color.FromArgb(5, 14, 9)
            };
            var topLine = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(70, 55, 14)
            };
            var lblTitle = new Label
            {
                Text = "HISTORIA ZAKRĘCEŃ",
                Font = new Font("Georgia", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(110, 85, 35),
                Location = new Point(10, 3),
                AutoSize = true
            };

            var pnlTitle = new Panel { Dock = DockStyle.Top, Height = 22, BackColor = Color.FromArgb(5, 14, 9) };
            pnlTitle.Controls.Add(lblTitle);

            _dgHistory = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(5, 14, 9),
                ForeColor = Color.FromArgb(200, 185, 150),
                GridColor = Color.FromArgb(22, 35, 18),
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 8.5f),
                ColumnHeadersHeight = 22,
                RowTemplate = { Height = 22 }
            };
            _dgHistory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(7, 20, 12);
            _dgHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(130, 105, 45);
            _dgHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
            _dgHistory.DefaultCellStyle.BackColor = Color.FromArgb(6, 16, 10);
            _dgHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(18, 42, 22);
            _dgHistory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(9, 24, 14);

            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "#", Width = 36 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Wynik", Width = 80 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zakłady", Width = 250, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Stawka", Width = 80 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Wygrana", Width = 90 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Zysk", Width = 90 });
            _dgHistory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Saldo", Width = 100 });

            pnl.Controls.Add(_dgHistory);
            pnl.Controls.Add(pnlTitle);
            pnl.Controls.Add(topLine);
            Controls.Add(pnl);
        }

        private void OnBetPlaced(BetType type, int? number, int[]? numbers)
        {
            decimal chip = (decimal)_nudChip.Value;
            if (chip > _game.Balance)
            {
                ShowStatus("Niewystarczające środki!", Color.FromArgb(210, 80, 80));
                return;
            }
            try
            {
                _game.PlaceBet(type, chip, number, numbers);
                _table.Invalidate();
                RefreshUI();
                var bet = new RouletteBet { Type = type, Number = number, Numbers = numbers };
                ShowStatus($"Dodano: {bet.Label} — {chip:N0} zł", Color.FromArgb(160, 200, 120));
            }
            catch (Exception ex)
            {
                ShowStatus(ex.Message, Color.FromArgb(210, 80, 80));
            }
        }

        private void OnClear()
        {
            _game.ClearBets();
            _table.Invalidate();
            RefreshUI();
            ShowStatus("Zakłady wyczyszczone.", Color.FromArgb(140, 120, 60));
        }

        private void ToggleAutoRounds(Button btn)
        {
            if (_autoRunning)
            {
                _countdownTimer?.Dispose();
                _countdownTimer = null;
                _autoRunning = false;
                _bettingOpen = true;
                _table.Enabled = true;
                btn.Text = "⏱  AUTO-RUNDY";
                btn.BackColor = Color.FromArgb(18, 55, 30);
                _lblCountdown.Text = "";
                ShowStatus("Auto-rundy wyłączone.", Color.FromArgb(140, 120, 60));
            }
            else
            {
                _autoRunning = true;
                _bettingOpen = true;
                _countdownSeconds = _bettingSeconds;
                btn.Text = "⏹  STOP AUTO";
                btn.BackColor = Color.FromArgb(80, 18, 18);
                StartCountdown();
                ShowStatus("Auto-rundy włączone! Masz 60s na zakłady.", Color.FromArgb(80, 210, 100));
            }
        }

        private void StartCountdown()
        {
            _countdownSeconds = _bettingSeconds;
            _bettingOpen = true;
            _table.Enabled = true;
            _countdownTimer?.Dispose();
            _countdownTimer = new System.Threading.Timer(_ =>
            {
                if (!_autoRunning) return;
                _countdownSeconds--;

                if (_countdownSeconds == _closedSeconds)
                {
                    BeginInvoke((Action)(() =>
                    {
                        _bettingOpen = false;
                        _table.Enabled = false;
                        ShowStatus("🚫 ZAKŁADY ZAMKNIĘTE — koło zaraz się zakręci!", Color.FromArgb(210, 120, 40));
                    }));
                }

                if (_countdownSeconds <= 0)
                {
                    _countdownTimer?.Dispose();
                    _countdownTimer = null;
                    BeginInvoke((Action)(async () => await RunAutoSpin()));
                    return;
                }

                BeginInvoke((Action)UpdateCountdownLabel);
            }, null, 1000, 1000);
        }

        private void UpdateCountdownLabel()
        {
            if (!_autoRunning) return;
            int s = _countdownSeconds;
            Color col = s > 15 ? Color.FromArgb(80, 210, 100)
                      : s > 5 ? Color.FromArgb(210, 175, 40)
                      : Color.FromArgb(210, 60, 60);
            _lblCountdown.ForeColor = col;

            if (!_bettingOpen)
                _lblCountdown.Text = "🚫 ZAKŁADY ZAMKNIĘTE";
            else
                _lblCountdown.Text = $"⏱  Zakłady otwarte: {s}s";

            _pnlCountdown.BackColor = s > 15 ? Color.FromArgb(6, 22, 12)
                                    : s > 5 ? Color.FromArgb(22, 18, 6)
                                    : Color.FromArgb(22, 8, 8);
        }

        private async Task RunAutoSpin()
        {
            _lblCountdown.Text = "🎰 Koło się kręci...";
            _lblCountdown.ForeColor = Color.FromArgb(190, 155, 50);

            _btnSpin.Enabled = false;
            _btnClear.Enabled = false;

            await DoSpin();

            _btnSpin.Enabled = true;
            _btnClear.Enabled = true;

            if (_autoRunning)
            {
                await Task.Delay(4000);
                if (_autoRunning) StartCountdown();
            }
        }

        private async Task SpinNow()
        {
            if (_autoRunning)
            {
                _countdownTimer?.Dispose();
                _countdownTimer = null;
                _bettingOpen = false;
                _table.Enabled = false;
                await RunAutoSpin();
            }
            else
            {
                await OnSpin();
            }
        }

        private async Task OnSpin()
        {
            if (_game.Bets.Count == 0)
            {
                ShowStatus("Postaw co najmniej jeden zakład!", Color.FromArgb(210, 150, 40));
                return;
            }
            _btnSpin.Enabled = false;
            _btnClear.Enabled = false;
            _table.Enabled = false;
            await DoSpin();
            _btnSpin.Enabled = true;
            _btnClear.Enabled = true;
            _table.Enabled = true;
        }

        private async Task DoSpin()
        {
            int spinResult = await _wheel.AnimateSpinAsync();

            _lastResults.Insert(0, spinResult);
            if (_lastResults.Count > 15) _lastResults.RemoveAt(_lastResults.Count - 1);
            UpdateLastResults();

            if (_game.Bets.Count > 0)
            {
                SpinResult result;
                try { result = _game.SpinWithResult(spinResult); }
                catch (Exception ex)
                {
                    ShowStatus(ex.Message, Color.FromArgb(210, 80, 80));
                    return;
                }

                AddHistoryRow(result);
                RefreshUI();
                _onBalanceChanged(_game.Balance);

                if (result.NetResult > 0)
                    ShowStatus($"🎉 Wygrałeś {result.TotalWin:N2} zł! (zysk: +{result.NetResult:N2} zł)",
                        Color.FromArgb(80, 210, 100));
                else if (result.NetResult == 0)
                    ShowStatus($"Remis — odzyskujesz stawkę.", Color.FromArgb(210, 175, 60));
                else
                    ShowStatus($"Przegrana. Strata: {result.NetResult:N2} zł", Color.FromArgb(210, 80, 80));

                await _historyService.RecordSessionAsync(
                    _playerId, GameType.Roulette,
                    result.TotalStake, result.TotalWin,
                    result.NetResult > 0 ? SessionResult.Win
                        : result.NetResult == 0 ? SessionResult.Push
                        : SessionResult.Loss,
                    $"Ruletka EU — wynik: {spinResult} ({(spinResult == 0 ? "Zielony" : RouletteGame.RedNumbers.Contains(spinResult) ? "Czerwony" : "Czarny")})"
                );
            }
            else
            {
                string color = spinResult == 0 ? "Zielony"
                    : RouletteGame.RedNumbers.Contains(spinResult) ? "Czerwony" : "Czarny";
                ShowStatus($"Wynik: {spinResult} ({color}) — brak zakładów w tej rundzie.",
                    Color.FromArgb(140, 120, 60));
            }

            _table.Invalidate();
        }

        private void AddHistoryRow(SpinResult result)
        {
            int idx = ++_roundCount;
            string betsStr = string.Join(", ",
                result.WinningBets.Select(b => $"✅{b.Label}")
                .Concat(result.LosingBets.Select(b => $"❌{b.Label}")));

            string netStr = result.NetResult >= 0
                ? $"+{result.NetResult:N2} zł"
                : $"{result.NetResult:N2} zł";

            int rowIdx = _dgHistory.Rows.Add(
                idx,
                $"{result.Number} ({result.ColorName})",
                betsStr,
                $"{result.TotalStake:N2} zł",
                result.TotalWin > 0 ? $"{result.TotalWin:N2} zł" : "-",
                netStr,
                $"{_game.Balance:N2} zł"
            );

            var row = _dgHistory.Rows[rowIdx];
            Color col = result.NetResult > 0 ? Color.FromArgb(70, 200, 90)
                : result.NetResult < 0 ? Color.FromArgb(210, 70, 70)
                : Color.FromArgb(210, 175, 60);
            row.Cells[1].Style.ForeColor = result.IsRed ? Color.FromArgb(210, 70, 70)
                : result.Number == 0 ? Color.FromArgb(50, 180, 80)
                : Color.FromArgb(200, 185, 150);
            row.Cells[5].Style.ForeColor = col;
            row.Cells[5].Style.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);

            if (_dgHistory.Rows.Count > 0)
                _dgHistory.FirstDisplayedScrollingRowIndex = _dgHistory.Rows.Count - 1;
        }

        private void RefreshUI()
        {
            decimal bal = _game.Balance;
            _lblBalance.Text = $"💰 Saldo: {bal:N2} zł";
            _lblBalance.ForeColor = Color.FromArgb(80, 210, 100);
            _btnSpin.Text = _game.Bets.Count > 0
                ? $"◉  ZAKRĘĆ!  ({_game.TotalStaked:N0} zł)"
                : "◉  ZAKRĘĆ!";
        }

        private void UpdateLastResults()
        {
            var parts = _lastResults.Select(n =>
            {
                string color = n == 0 ? "Z" : RouletteGame.RedNumbers.Contains(n) ? "R" : "C";
                return $"{n}({color})";
            });
            _lblLastResults.Text = "Ostatnie: " + string.Join("  ", parts);
        }

        private void ShowStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;
        }

        private static Button MakeChipButton(string text, int x, int y, int w = 28, int h = 28)
        {
            float fs = text.Length > 2 ? 7f : 8.5f;
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(50, 38, 8),
                ForeColor = Color.FromArgb(220, 200, 140),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", fs, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Padding = Padding.Empty
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(100, 80, 18);
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(70, 55, 12);
            btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(50, 38, 8);
            return btn;
        }

        private static Button MakeButton(string text, Color bg, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = Color.FromArgb(240, 225, 185),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(90, 70, 16);
            btn.MouseEnter += (s, e) => btn.BackColor = LightenColor(bg, 18);
            btn.MouseLeave += (s, e) => btn.BackColor = bg;
            return btn;
        }

        private static Color LightenColor(Color c, int v) =>
            Color.FromArgb(Math.Min(255, c.R + v), Math.Min(255, c.G + v), Math.Min(255, c.B + v));
    }

    public class RouletteWheelCanvas : Control
    {
        private RouletteGame? _game;
        private float _wheelAngle = 0f;
        private float _ballAngle = 0f;
        private float _wheelSpeed = 0f;
        private float _ballSpeed = 0f;
        private float _totalRotation = 0f;
        private bool _spinning = false;

        private int? _displayNumber = null;
        private TaskCompletionSource<bool>? _spinTcs;
        private System.Threading.Timer? _threadTimer;
        private DateTime _lastTick = DateTime.UtcNow;

        public RouletteWheelCanvas()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(8, 20, 14);
        }

        private static double SecureDouble() =>
            BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)) / (double)uint.MaxValue;

        public void SetGame(RouletteGame game) { _game = game; Invalidate(); }

        public async Task<int> AnimateSpinAsync()
        {
            _displayNumber = null;
            _wheelAngle = (float)(SecureDouble() * 360);
            _ballAngle = (float)(SecureDouble() * 360);
            _wheelSpeed = 3.5f;
            _ballSpeed = 26f + (float)(SecureDouble() * 8);
            _totalRotation = 0f;
            _spinning = true;
            _lastTick = DateTime.UtcNow;
            _spinTcs = new TaskCompletionSource<bool>();

            _threadTimer = new System.Threading.Timer(_ => Tick(), null, 0, 12);
            await _spinTcs.Task;
            return _displayNumber ?? 0;
        }

        private void Tick()
        {
            if (!_spinning) return;

            var now = DateTime.UtcNow;
            float dt = (float)(now - _lastTick).TotalMilliseconds / 16f;
            _lastTick = now;
            dt = Math.Max(0.5f, Math.Min(dt, 3f));

            _wheelAngle = (_wheelAngle + _wheelSpeed * dt) % 360f;
            _wheelSpeed = Math.Max(0f, _wheelSpeed - 0.014f * dt);

            _ballSpeed *= (float)Math.Pow(0.9905f, dt);
            _ballAngle = (_ballAngle - _ballSpeed * dt + 36000f) % 360f;
            _totalRotation += _ballSpeed * dt;

            bool done = _ballSpeed < 0.12f && _wheelSpeed < 0.05f && _totalRotation >= 1440f;

            if (done)
            {
                _spinning = false;
                _wheelSpeed = 0f;
                _ballSpeed = 0f;
                _threadTimer?.Dispose();
                _threadTimer = null;

                int result = ReadResultFromBallPosition();
                _displayNumber = result;

                if (!IsDisposed)
                    BeginInvoke((Action)FinishSpin);
                return;
            }

            if (!IsDisposed)
                BeginInvoke((Action)Invalidate);
        }

        private int ReadResultFromBallPosition()
        {
            var nums = RouletteGame.WheelOrder;
            float seg = 360f / nums.Length;
            float best = float.MaxValue;
            int result = 0;

            for (int i = 0; i < nums.Length; i++)
            {
                float sectorMid = (_wheelAngle + i * seg) % 360f;
                float diff = Math.Abs(_ballAngle - sectorMid);
                if (diff > 180f) diff = 360f - diff;
                if (diff < best) { best = diff; result = nums[i]; }
            }
            return result;
        }

        private void FinishSpin()
        {
            Invalidate();
            Task.Delay(400).ContinueWith(_ =>
            {
                if (!IsDisposed)
                    BeginInvoke((Action)(() => _spinTcs?.SetResult(true)));
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            int size = Math.Min(ClientSize.Width, ClientSize.Height);
            int cx = ClientSize.Width / 2;
            int cy = ClientSize.Height / 2;
            int r = size / 2 - 8;

            DrawWheel(g, cx, cy, r);
            DrawBall(g, cx, cy, r);
            DrawCenter(g, cx, cy, r);
        }

        private void DrawWheel(Graphics g, int cx, int cy, int r)
        {
            var nums = RouletteGame.WheelOrder;
            float segAngle = 360f / nums.Length;

            using var outerBrush = new SolidBrush(Color.FromArgb(60, 45, 8));
            g.FillEllipse(outerBrush, cx - r, cy - r, r * 2, r * 2);
            using var outerBorder = new Pen(Color.FromArgb(140, 110, 28), 3f);
            g.DrawEllipse(outerBorder, cx - r, cy - r, r * 2, r * 2);

            int innerR = (int)(r * 0.72f);
            for (int i = 0; i < nums.Length; i++)
            {
                float startAngle = _wheelAngle + i * segAngle - segAngle / 2f;
                int num = nums[i];

                Color segColor = num == 0
                    ? Color.FromArgb(20, 130, 55)
                    : RouletteGame.RedNumbers.Contains(num)
                        ? Color.FromArgb(160, 25, 25)
                        : Color.FromArgb(18, 18, 18);

                if (_displayNumber.HasValue && num == _displayNumber.Value && !_spinning)
                    segColor = LightenColor(segColor, 60);

                using var brush = new SolidBrush(segColor);
                g.FillPie(brush, cx - r, cy - r, r * 2, r * 2, startAngle, segAngle);
                using var divPen = new Pen(Color.FromArgb(120, 95, 18), 1.2f);
                g.DrawPie(divPen, cx - r, cy - r, r * 2, r * 2, startAngle, segAngle);

                float centerAngleDeg = _wheelAngle + i * segAngle;
                float centerAngleRad = centerAngleDeg * (float)Math.PI / 180f;
                float textR = (r + innerR) / 2f;
                float tx = cx + (float)Math.Cos(centerAngleRad) * textR;
                float ty = cy + (float)Math.Sin(centerAngleRad) * textR;

                float fontSize = Math.Max(6f, r * 0.068f);
                using var font = new Font("Segoe UI", fontSize, FontStyle.Bold);
                using var textBrush = new SolidBrush(Color.FromArgb(240, 225, 185));
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                float rotDeg = centerAngleDeg + 90f;
                float tw = fontSize * 2.2f;
                float th = fontSize * 1.6f;

                var gs = g.Save();
                g.TranslateTransform(tx, ty);
                g.RotateTransform(rotDeg);
                g.DrawString(num.ToString(), font, textBrush,
                    new RectangleF(-tw / 2f, -th / 2f, tw, th), sf);
                g.Restore(gs);
            }

            using var innerBgBrush = new SolidBrush(Color.FromArgb(30, 22, 5));
            g.FillEllipse(innerBgBrush, cx - innerR, cy - innerR, innerR * 2, innerR * 2);
            using var innerBorder = new Pen(Color.FromArgb(100, 80, 18), 2.5f);
            g.DrawEllipse(innerBorder, cx - innerR, cy - innerR, innerR * 2, innerR * 2);
        }

        private void DrawBall(Graphics g, int cx, int cy, int r)
        {
            float ballR = r * 0.86f;
            float ballRad = _ballAngle * (float)Math.PI / 180f;
            float bx = cx + (float)Math.Cos(ballRad) * ballR;
            float by = cy + (float)Math.Sin(ballRad) * ballR;

            int bs = Math.Max(7, r / 14);

            using var shadow = new SolidBrush(Color.FromArgb(80, 0, 0, 0));
            g.FillEllipse(shadow, bx - bs / 2f + 2, by - bs / 2f + 2, bs, bs);

            using var ballPath = new GraphicsPath();
            ballPath.AddEllipse(bx - bs / 2f, by - bs / 2f, bs, bs);
            using var ballBrush = new PathGradientBrush(ballPath)
            {
                CenterPoint = new PointF(bx - bs * 0.25f, by - bs * 0.25f),
                CenterColor = Color.White,
                SurroundColors = new[] { Color.FromArgb(180, 180, 180) }
            };
            g.FillEllipse(ballBrush, bx - bs / 2f, by - bs / 2f, bs, bs);
        }

        private void DrawCenter(Graphics g, int cx, int cy, int r)
        {
            int cr = r / 6;
            using var centerBrush = new SolidBrush(Color.FromArgb(28, 20, 5));
            g.FillEllipse(centerBrush, cx - cr, cy - cr, cr * 2, cr * 2);
            using var centerBorder = new Pen(Color.FromArgb(130, 105, 25), 2.5f);
            g.DrawEllipse(centerBorder, cx - cr, cy - cr, cr * 2, cr * 2);

            if (_displayNumber.HasValue && !_spinning)
            {
                float fontSize = Math.Max(11f, r * 0.115f);
                using var font = new Font("Georgia", fontSize, FontStyle.Bold);
                Color textColor = _displayNumber == 0
                    ? Color.FromArgb(50, 200, 90)
                    : RouletteGame.RedNumbers.Contains(_displayNumber.Value)
                        ? Color.FromArgb(220, 70, 70)
                        : Color.FromArgb(220, 210, 185);
                using var tb = new SolidBrush(textColor);
                var sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(_displayNumber.Value.ToString(), font, tb,
                    new RectangleF(cx - cr, cy - cr, cr * 2, cr * 2), sf);
            }
        }

        private static Color LightenColor(Color c, int v) =>
            Color.FromArgb(Math.Min(255, c.R + v), Math.Min(255, c.G + v), Math.Min(255, c.B + v));
    }

    public class BettingTableCanvas : Control
    {
        private RouletteGame? _game;
        public decimal ChipValue { get; set; } = 10m;
        public event Action<BetType, int?, int[]?>? BetPlaced;

        private readonly List<(RectangleF rect, BetType type, int? number, int[]? numbers)> _cells = new();

        public BettingTableCanvas()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(10, 55, 32);
            Cursor = Cursors.Hand;
            MouseClick += OnMouseClick;
        }

        private static double SecureDouble() =>
            BitConverter.ToUInt32(RandomNumberGenerator.GetBytes(4)) / (double)uint.MaxValue;

        public void SetGame(RouletteGame game) { _game = game; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            _cells.Clear();

            float w = ClientSize.Width - 20f;
            float h = ClientSize.Height - 20f;
            float ox = 10f, oy = 10f;

            float zeroW = w * 0.055f;
            float colSideReserve = w * 0.07f;
            float numW = (w - zeroW - colSideReserve - w * 0.01f) / 12f;
            float numH = h * 0.44f / 3f;

            var zeroRect = new RectangleF(ox, oy, zeroW, numH * 3);
            DrawCell(g, zeroRect, "0", Color.FromArgb(20, 130, 55), Color.White,
                BetType.StraightUp, 0, true);

            for (int col = 0; col < 12; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    int num = col * 3 + (3 - row);
                    float nx = ox + zeroW + col * numW;
                    float ny = oy + row * numH;
                    var rect = new RectangleF(nx, ny, numW, numH);

                    Color bg = RouletteGame.RedNumbers.Contains(num)
                        ? Color.FromArgb(140, 20, 20)
                        : Color.FromArgb(15, 15, 15);

                    bool hasBet = _game?.Bets.Any(b => b.Type == BetType.StraightUp && b.Number == num) ?? false;
                    if (hasBet) bg = LightenColor(bg, 55);

                    DrawCell(g, rect, num.ToString(), bg, Color.FromArgb(240, 225, 185),
                        BetType.StraightUp, num, true);
                }
            }

            float numStartX = ox + zeroW;
            float totalNumW = numW * 12;
            float colSideW = w * 0.07f;
            float colSideX = numStartX + totalNumW + 2;

            var col3SideRect = new RectangleF(colSideX, oy, colSideW, numH);
            var col2SideRect = new RectangleF(colSideX, oy + numH, colSideW, numH);
            var col1SideRect = new RectangleF(colSideX, oy + numH * 2f, colSideW, numH);
            DrawCell(g, col3SideRect, "2:1", Color.FromArgb(30, 55, 30), Color.FromArgb(180, 210, 160), BetType.Column3, null, true);
            DrawCell(g, col2SideRect, "2:1", Color.FromArgb(30, 55, 30), Color.FromArgb(180, 210, 160), BetType.Column2, null, true);
            DrawCell(g, col1SideRect, "2:1", Color.FromArgb(30, 55, 30), Color.FromArgb(180, 210, 160), BetType.Column1, null, true);

            float dozY = oy + numH * 3 + 2;
            float dozH = h * 0.10f;
            float dozW = totalNumW / 3f;
            DrawCell(g, new RectangleF(numStartX, dozY, dozW, dozH), "1–12\n2:1", Color.FromArgb(25, 45, 25), Color.FromArgb(180, 210, 160), BetType.Dozen1, null, true);
            DrawCell(g, new RectangleF(numStartX + dozW, dozY, dozW, dozH), "13–24\n2:1", Color.FromArgb(25, 45, 25), Color.FromArgb(180, 210, 160), BetType.Dozen2, null, true);
            DrawCell(g, new RectangleF(numStartX + dozW * 2, dozY, dozW, dozH), "25–36\n2:1", Color.FromArgb(25, 45, 25), Color.FromArgb(180, 210, 160), BetType.Dozen3, null, true);

            float extY = dozY + dozH + 2;
            float extH = h * 0.11f;
            float extW = totalNumW / 6f;

            DrawCell(g, new RectangleF(numStartX, extY, extW, extH), "1–18", Color.FromArgb(20, 40, 22), Color.FromArgb(180, 220, 170), BetType.Low, null, true);
            DrawCell(g, new RectangleF(numStartX + extW, extY, extW, extH), "Parzyste", Color.FromArgb(20, 40, 22), Color.FromArgb(180, 220, 170), BetType.Even, null, true);
            DrawCell(g, new RectangleF(numStartX + extW * 2, extY, extW, extH), "Czerwony", Color.FromArgb(120, 18, 18), Color.White, BetType.Red, null, true);
            DrawCell(g, new RectangleF(numStartX + extW * 3, extY, extW, extH), "Czarny", Color.FromArgb(12, 12, 12), Color.White, BetType.Black, null, true);
            DrawCell(g, new RectangleF(numStartX + extW * 4, extY, extW, extH), "Nieparzyste", Color.FromArgb(20, 40, 22), Color.FromArgb(180, 220, 170), BetType.Odd, null, true);
            DrawCell(g, new RectangleF(numStartX + extW * 5, extY, extW, extH), "19–36", Color.FromArgb(20, 40, 22), Color.FromArgb(180, 220, 170), BetType.High, null, true);

            if (_game != null)
                foreach (var bet in _game.Bets)
                    DrawChipOnTable(g, bet);
        }

        private void DrawCell(Graphics g, RectangleF rect, string text,
            Color bg, Color fg, BetType type, int? number, bool register)
        {
            bool hasBet = _game?.Bets.Any(b => b.Type == type && b.Number == number) ?? false;
            if (hasBet && type != BetType.StraightUp)
                bg = LightenColor(bg, 40);

            using var bgBrush = new SolidBrush(bg);
            g.FillRectangle(bgBrush, rect);
            using var border = new Pen(Color.FromArgb(80, 65, 15), 1f);
            g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);

            using var textBrush = new SolidBrush(fg);
            float fs = Math.Max(7f, Math.Min(rect.Height * 0.3f, rect.Width * 0.18f));
            Font font = new Font("Segoe UI", fs, FontStyle.Bold);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            while (fs > 7f)
            {
                font.Dispose();
                font = new Font("Segoe UI", fs, FontStyle.Bold);
                var measured = g.MeasureString(text, font);
                if (measured.Width <= rect.Width - 4) break;
                fs -= 0.5f;
            }
            g.DrawString(text, font, textBrush, rect, sf);
            font.Dispose();

            if (register)
                _cells.Add((rect, type, number, null));
        }

        private void DrawChipOnTable(Graphics g, RouletteBet bet)
        {
            float cx, cy;

            if (bet.Numbers != null && bet.Numbers.Length > 0)
            {
                var rects = bet.Numbers
                    .Select(n => _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == n))
                    .Where(c => c != default)
                    .Select(c => c.rect)
                    .ToList();
                if (rects.Count == 0) return;

                if (bet.Type == BetType.SixLine)
                {
                    float topY = rects.Min(r => r.Top);
                    float leftX = rects.Min(r => r.Right);
                    float rightX = rects.Max(r => r.Left);
                    cx = (leftX + rightX) / 2f;
                    cy = topY;
                }
                else if (bet.Type == BetType.Street)
                {
                    cx = rects.Average(r => r.X + r.Width / 2f);
                    cy = rects.Min(r => r.Top);
                }
                else if (bet.Type == BetType.Basket)
                {
                    var zeroR = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 0).rect;
                    var oneR = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 1).rect;
                    cx = (zeroR.Right + oneR.Left) / 2f;
                    cy = (zeroR.Bottom + oneR.Bottom) / 2f;
                }
                else if (bet.Type == BetType.Split && (bet.Numbers?.Contains(0) ?? false))
                {
                    var zeroR = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 0).rect;
                    int other = bet.Numbers!.First(n => n != 0);
                    var otherR = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == other).rect;
                    cx = (zeroR.Right + otherR.Left) / 2f;
                    cy = otherR.Top + otherR.Height / 2f;
                }
                else
                {
                    cx = rects.Average(r => r.X + r.Width / 2f);
                    cy = rects.Average(r => r.Y + r.Height / 2f);
                }
            }
            else
            {
                var cell = _cells.FirstOrDefault(c => c.type == bet.Type && c.number == bet.Number);
                if (cell == default) return;
                cx = cell.rect.X + cell.rect.Width / 2f;
                cy = cell.rect.Y + cell.rect.Height / 2f;
            }
            var refCell = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number >= 1);
            float cr = refCell != default
                ? Math.Min(refCell.rect.Width, refCell.rect.Height) * 0.28f
                : 12f;
            cr = Math.Max(8f, Math.Min(cr, 18f));

            var (chipFill, chipEdge, chipText) = bet.Amount >= 500 ? (
                    Color.FromArgb(120, 40, 160),
                    Color.FromArgb(180, 100, 220),
                    Color.FromArgb(240, 220, 255))
                : bet.Amount >= 100 ? (
                    Color.FromArgb(20, 20, 20),
                    Color.FromArgb(90, 90, 90),
                    Color.FromArgb(220, 220, 220))
                : bet.Amount >= 50 ? (
                    Color.FromArgb(18, 120, 40),
                    Color.FromArgb(60, 200, 90),
                    Color.FromArgb(220, 255, 220))
                : bet.Amount >= 10 ? (
                    Color.FromArgb(20, 60, 160),
                    Color.FromArgb(80, 140, 240),
                    Color.FromArgb(220, 235, 255))
                : bet.Amount >= 5 ? (
                    Color.FromArgb(160, 20, 20),
                    Color.FromArgb(230, 80, 80),
                    Color.FromArgb(255, 220, 220))
                : (
                    Color.FromArgb(220, 220, 210),
                    Color.FromArgb(160, 160, 150),
                    Color.FromArgb(30, 30, 30));

            using var chipBrush = new SolidBrush(chipFill);
            g.FillEllipse(chipBrush, cx - cr, cy - cr, cr * 2, cr * 2);

            using var chipBorder = new Pen(chipEdge, 1.5f);
            g.DrawEllipse(chipBorder, cx - cr, cy - cr, cr * 2, cr * 2);
            using var chipRing = new Pen(Color.FromArgb(80, chipEdge.R, chipEdge.G, chipEdge.B), 1f);
            g.DrawEllipse(chipRing, cx - cr + 2.5f, cy - cr + 2.5f, (cr - 2.5f) * 2, (cr - 2.5f) * 2);

            string label = bet.Amount >= 1000 ? $"{bet.Amount / 1000:N0}k" : $"{bet.Amount:N0}";
            float fs = Math.Max(6f, cr * 0.7f);
            using var font = new Font("Segoe UI", fs, FontStyle.Bold);
            using var textBrush = new SolidBrush(chipText);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(label, font, textBrush, new RectangleF(cx - cr, cy - cr, cr * 2, cr * 2), sf);
        }

        private const float EdgeZone = 7f;

        private void OnMouseClick(object? sender, MouseEventArgs e)
        {
            var pt = new PointF(e.X, e.Y);

            var combo = DetectComboBet(pt);
            if (combo.HasValue)
            {
                BetPlaced?.Invoke(combo.Value.type, null, combo.Value.numbers);
                return;
            }

            foreach (var (rect, type, number, _) in _cells)
            {
                if (rect.Contains(pt))
                {
                    BetPlaced?.Invoke(type, number, null);
                    return;
                }
            }
        }

        private (RectangleF rect, int num)? GetNumberCell(int num)
        {
            var cell = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == num);
            if (cell == default) return null;
            return (cell.rect, num);
        }

        private (BetType type, int[] numbers)? DetectComboBet(PointF pt)
        {
            float ez = EdgeZone;

            var zeroCell = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 0);
            if (zeroCell != default)
            {
                var zr = zeroCell.rect;
                var c1 = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 1);
                var c2 = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 2);
                var c3 = _cells.FirstOrDefault(c => c.type == BetType.StraightUp && c.number == 3);
                bool nearRight = pt.X >= zr.Right - ez && pt.X <= zr.Right + ez;
                if (c1 != default)
                {
                    float bx = (zr.Right + c1.rect.Left) / 2f;
                    float by = (zr.Bottom + c1.rect.Bottom) / 2f;
                    if (Math.Abs(pt.X - bx) <= ez * 1.5f && Math.Abs(pt.Y - by) <= ez * 1.5f)
                        return (BetType.Basket, new[] { 0, 1, 2, 3 });
                }
                if (nearRight && c1 != default && pt.Y >= c1.rect.Top && pt.Y <= c1.rect.Bottom)
                    return (BetType.Split, new[] { 0, 1 });
                if (nearRight && c2 != default && pt.Y >= c2.rect.Top && pt.Y <= c2.rect.Bottom)
                    return (BetType.Split, new[] { 0, 2 });
                if (nearRight && c3 != default && pt.Y >= c3.rect.Top && pt.Y <= c3.rect.Bottom)
                    return (BetType.Split, new[] { 0, 3 });
            }

            var numCells = _cells
                .Where(c => c.type == BetType.StraightUp && c.number >= 1)
                .Select(c => (c.rect, c.number!.Value))
                .ToList();

            if (numCells.Count == 0) return null;

            foreach (var (rectA, numA) in numCells)
            {
                bool nearRight = pt.X >= rectA.Right - ez && pt.X <= rectA.Right + ez;
                bool nearBottom = pt.Y >= rectA.Bottom - ez && pt.Y <= rectA.Bottom + ez;
                bool inRowRange = pt.Y >= rectA.Top && pt.Y <= rectA.Bottom;
                bool inColRange = pt.X >= rectA.Left && pt.X <= rectA.Right;

                if (nearRight && inRowRange)
                {
                    int numB = numA + 3;
                    if (numB <= 36)
                        return (BetType.Split, new[] { numA, numB });
                }

                if (nearBottom && inColRange)
                {
                    int row = (numA - 1) % 3;
                    if (row > 0)
                    {
                        int numB = numA - 1;
                        return (BetType.Split, new[] { numA, numB });
                    }
                }

                if (nearRight && nearBottom)
                {
                    int row = (numA - 1) % 3;
                    if (row > 0 && numA + 3 <= 36)
                    {
                        int[] corners = { numA, numA + 3, numA - 1, numA + 2 };
                        return (BetType.Corner, corners.OrderBy(n => n).ToArray());
                    }
                }

                bool nearTop = pt.Y >= rectA.Top - ez && pt.Y <= rectA.Top + ez;
                if (nearRight && nearTop && numA + 3 <= 36)
                {
                    int col = (numA - 1) / 3;
                    int base1 = col * 3 + 1;
                    int base2 = base1 + 3;
                    if (base2 + 2 <= 36)
                        return (BetType.SixLine,
                            new[] { base1, base1 + 1, base1 + 2, base2, base2 + 1, base2 + 2 });
                }
            }

            foreach (var (rectA, numA) in numCells)
            {
                int row = (numA - 1) % 3;
                if (row != 2) continue;

                bool nearTop = pt.Y >= rectA.Top - ez && pt.Y <= rectA.Top + ez;
                bool inColX = pt.X >= rectA.Left && pt.X <= rectA.Right;
                if (nearTop && inColX)
                {
                    return (BetType.Street, new[] { numA - 2, numA - 1, numA });
                }
            }

            return null;
        }

        private static Color LightenColor(Color c, int v) =>
            Color.FromArgb(Math.Min(255, c.R + v), Math.Min(255, c.G + v), Math.Min(255, c.B + v));
    }
}