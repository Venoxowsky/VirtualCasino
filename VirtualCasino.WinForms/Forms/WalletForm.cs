using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class WalletForm : Form
    {
        private readonly IPlayerService _playerService;
        private readonly int _playerId;
        private decimal _balance;
        private readonly Action<decimal> _onBalanceChanged;

        private const decimal MinDeposit = 10m;
        private const decimal MaxDeposit = 10000m;
        private const decimal MinWithdrawal = 10m;

        private static readonly Color BgDark = Color.FromArgb(10, 35, 25);
        private static readonly Color BgDarker = Color.FromArgb(7, 25, 18);
        private static readonly Color BgPanel = Color.FromArgb(12, 40, 28);
        private static readonly Color BgInput = Color.FromArgb(20, 55, 38);
        private static readonly Color Gold = Color.FromArgb(201, 168, 76);
        private static readonly Color TextLight = Color.FromArgb(230, 220, 195);
        private static readonly Color TextMuted = Color.FromArgb(170, 155, 120);
        private static readonly Color TextDim = Color.FromArgb(130, 120, 100);
        private static readonly Color BorderColor = Color.FromArgb(30, 70, 48);

        private Label _lblBalance = null!;

        private Panel _pnlTabBar = null!;
        private Panel _pnlContent = null!;
        private Button _btnTabDeposit = null!;
        private Button _btnTabWithdraw = null!;
        private Button _btnTabHistory = null!;
        private Panel _pnlDeposit = null!;
        private Panel _pnlWithdraw = null!;
        private Panel _pnlHistory = null!;

        private Panel _pnlMethods = null!;
        private NumericUpDown _nudDeposit = null!;
        private Button _btnDeposit = null!;
        private Label _lblDepStatus = null!;
        private string _selectedMethod = "Karta kredytowa";

        private NumericUpDown _nudWithdrawal = null!;
        private Button _btnWithdraw = null!;
        private Label _lblWithStatus = null!;
        private TextBox _txtIban = null!;

        private DataGridView _dgHistory = null!;

        private int _activeTab = 0;

        public WalletForm(IPlayerService playerService, int playerId,
            decimal balance, Action<decimal> onBalanceChanged)
        {
            _playerService = playerService;
            _playerId = playerId;
            _balance = balance;
            _onBalanceChanged = onBalanceChanged;
            InitializeComponent();
            _ = LoadHistoryAsync();
        }

        private void InitializeComponent()
        {
            Text = "Portfel — Wpłaty i Wypłaty";
            Size = new Size(580, 620);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = BgDark;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            BuildHeader();
            BuildCustomTabs();
            BuildDepositPanel();
            BuildWithdrawalPanel();
            BuildHistoryPanel();

            ShowTab(0);

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var pen = new Pen(BorderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private void BuildHeader()
        {
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = BgDarker
            };
            var lblTitle = new Label
            {
                Text = "💳  PORTFEL GRACZA",
                Font = new Font("Georgia", 15f, FontStyle.Bold),
                ForeColor = Gold,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 48
            };
            var lblBalLbl = new Label
            {
                Text = "Aktualne saldo:",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(130, 140, 120),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 20
            };
            _lblBalance = new Label
            {
                Text = FormatBalance(_balance),
                Font = new Font("Georgia", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 210, 110),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Bottom,
                Height = 36
            };

            var btnClose = new Button
            {
                Text = "✕",
                Size = new Size(32, 32),
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(160, 130, 80),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btnClose.FlatAppearance.MouseDownBackColor = Color.Transparent;
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.FromArgb(220, 80, 80);
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.FromArgb(160, 130, 80);
            btnClose.Click += (s, e) => Close();
            Load += (s, e) => btnClose.Location = new Point(pnlHeader.Width - 38, 8);
            pnlHeader.Resize += (s, e) => btnClose.Location = new Point(pnlHeader.Width - 38, 8);

            Point _dragStart = Point.Empty; bool _dragging = false;
            void StartDrag(object? s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = Cursor.Position; } }
            void DoDrag(object? s, MouseEventArgs e) { if (_dragging) { var p = Cursor.Position; Location = new Point(Location.X + p.X - _dragStart.X, Location.Y + p.Y - _dragStart.Y); _dragStart = p; } }
            void StopDrag(object? s, MouseEventArgs e) { _dragging = false; }
            foreach (Control c in new Control[] { pnlHeader, lblTitle, lblBalLbl, _lblBalance })
            { c.MouseDown += StartDrag; c.MouseMove += DoDrag; c.MouseUp += StopDrag; }

            pnlHeader.Controls.Add(btnClose);
            pnlHeader.Controls.Add(_lblBalance);
            pnlHeader.Controls.Add(lblBalLbl);
            pnlHeader.Controls.Add(lblTitle);
            Controls.Add(pnlHeader);
        }

        private void BuildCustomTabs()
        {
            _pnlTabBar = new Panel
            {
                Location = new Point(15, 90),
                Size = new Size(550, 38),
                BackColor = BgDarker
            };

            int tabW = 183;
            _btnTabDeposit = MakeTabButton("💰 Wpłata", 0);
            _btnTabWithdraw = MakeTabButton("🏧 Wypłata", tabW);
            _btnTabHistory = MakeTabButton("📋 Historia", tabW * 2);

            _btnTabDeposit.Click += (s, e) => ShowTab(0);
            _btnTabWithdraw.Click += (s, e) => ShowTab(1);
            _btnTabHistory.Click += (s, e) => ShowTab(2);

            _pnlTabBar.Controls.Add(_btnTabDeposit);
            _pnlTabBar.Controls.Add(_btnTabWithdraw);
            _pnlTabBar.Controls.Add(_btnTabHistory);

            _pnlContent = new Panel
            {
                Location = new Point(15, 128),
                Size = new Size(550, 478),
                BackColor = BgPanel
            };

            Controls.Add(_pnlContent);
            Controls.Add(_pnlTabBar);
        }

        private Button MakeTabButton(string text, int x)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 0),
                Size = new Size(183, 38),
                FlatStyle = FlatStyle.Flat,
                BackColor = BgDarker,
                ForeColor = TextDim,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(15, 45, 32);
            btn.FlatAppearance.MouseDownBackColor = BgPanel;
            return btn;
        }

        private void ShowTab(int index)
        {
            _activeTab = index;

            _pnlDeposit?.SetVisibleCore2(index == 0);
            _pnlWithdraw?.SetVisibleCore2(index == 1);
            _pnlHistory?.SetVisibleCore2(index == 2);

            var buttons = new[] { _btnTabDeposit, _btnTabWithdraw, _btnTabHistory };
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                if (i == index)
                {
                    buttons[i].BackColor = BgPanel;
                    buttons[i].ForeColor = Gold;
                    buttons[i].Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                }
                else
                {
                    buttons[i].BackColor = BgDarker;
                    buttons[i].ForeColor = TextDim;
                    buttons[i].Font = new Font("Segoe UI", 10f);
                }
            }
        }

        private void BuildDepositPanel()
        {
            _pnlDeposit = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgPanel,
                AutoScroll = true
            };

            var lblMethod = MakeLbl("Metoda płatności:", 20, 20);

            _pnlMethods = new Panel
            {
                Location = new Point(20, 42),
                Size = new Size(504, 90),
                BackColor = Color.Transparent
            };
            BuildMethodCards();

            var lblAmount = MakeLbl($"Kwota wpłaty (min. {MinDeposit:N0} zł, maks. {MaxDeposit:N0} zł):", 20, 145);
            _nudDeposit = MakeNumeric(20, 165, MinDeposit, MaxDeposit);

            var quickPanel = new Panel
            {
                Location = new Point(20, 200),
                Size = new Size(504, 36),
                BackColor = Color.Transparent
            };
            int qx = 0;
            foreach (var amount in new[] { 50m, 100m, 200m, 500m, 1000m })
            {
                var btn = MakeQuickBtn($"+{amount:N0}", qx);
                var cap = amount;
                btn.Click += (s, e) => _nudDeposit.Value = cap;
                quickPanel.Controls.Add(btn);
                qx += 102;
            }

            _btnDeposit = MakeActionBtn("💳  WPŁAĆ ŚRODKI", 20, 248, Color.FromArgb(20, 80, 40));
            _btnDeposit.Click += async (s, e) => await HandleDepositAsync();

            _lblDepStatus = MakeStatusLbl(20, 300);

            var lblSec = new Label
            {
                Text = "🔒 Wszystkie transakcje są szyfrowane i bezpieczne.\n" +
                       "Środki są dostępne natychmiast po zaksięgowaniu wpłaty.",
                Location = new Point(20, 350),
                Size = new Size(504, 42),
                ForeColor = Color.FromArgb(80, 110, 80),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = BgPanel
            };

            _pnlDeposit.Controls.AddRange(new Control[] {
                lblMethod, _pnlMethods, lblAmount, _nudDeposit,
                quickPanel, _btnDeposit, _lblDepStatus, lblSec
            });

            _pnlContent.Controls.Add(_pnlDeposit);
        }

        private void BuildMethodCards()
        {
            var methods = new[]
            {
                ("Karta kredytowa",  "💳", "Visa / Mastercard"),
                ("Przelew bankowy",  "🏦", "Ekspresowy"),
                ("BLIK",             "📱", "Błyskawiczny"),
                ("Portfel cyfrowy",  "💼", "PayPal / Skrill"),
            };

            int x = 0;
            foreach (var (name, icon, sub) in methods)
            {
                bool selected = name == _selectedMethod;
                var card = new Panel
                {
                    Location = new Point(x, 0),
                    Size = new Size(120, 82),
                    BackColor = selected
                        ? Color.FromArgb(25, 70, 40)
                        : Color.FromArgb(15, 45, 28),
                    Cursor = Cursors.Hand,
                    Tag = name
                };

                var lblIcon = new Label
                {
                    Text = icon,
                    Location = new Point(0, 6),
                    Size = new Size(120, 28),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 16f),
                    BackColor = Color.Transparent,
                    ForeColor = Color.White
                };
                var lblName = new Label
                {
                    Text = name,
                    Location = new Point(0, 34),
                    Size = new Size(120, 22),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    BackColor = Color.Transparent,
                    ForeColor = selected ? Gold : Color.FromArgb(160, 150, 130)
                };
                var lblSub2 = new Label
                {
                    Text = sub,
                    Location = new Point(0, 56),
                    Size = new Size(120, 18),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 7f),
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(100, 120, 100)
                };

                var border = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 2,
                    BackColor = selected ? Gold : Color.FromArgb(30, 60, 38)
                };

                card.Controls.AddRange(new Control[] { lblIcon, lblName, lblSub2, border });

                card.Click += (s, e) => SelectMethod(name);
                foreach (Control c in card.Controls)
                    c.Click += (s, e) => SelectMethod(name);

                _pnlMethods.Controls.Add(card);
                x += 124;
            }
        }

        private void SelectMethod(string method)
        {
            _selectedMethod = method;
            _pnlMethods.Controls.Clear();
            BuildMethodCards();
        }

        private void BuildWithdrawalPanel()
        {
            _pnlWithdraw = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgPanel,
                AutoScroll = true
            };

            var lblInfo = new Label
            {
                Text = "Wypłata środków na konto bankowe",
                Location = new Point(20, 18),
                AutoSize = true,
                ForeColor = Color.FromArgb(180, 165, 130),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = BgPanel
            };

            var lblIban = MakeLbl("Numer IBAN (konto docelowe):", 20, 50);
            _txtIban = new TextBox
            {
                Location = new Point(20, 70),
                Size = new Size(504, 30),
                BackColor = BgInput,
                ForeColor = TextLight,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11f),
                PlaceholderText = "PL61 1090 1014 0000 0712 1981 2874"
            };

            var lblAmount = MakeLbl($"Kwota wypłaty (min. {MinWithdrawal:N0} zł):", 20, 115);
            _nudWithdrawal = MakeNumeric(20, 135, MinWithdrawal, 1000000m);

            var btnAll = new Button
            {
                Text = "Wypłać całe saldo",
                Location = new Point(360, 135),
                Size = new Size(164, 30),
                BackColor = Color.FromArgb(30, 30, 55),
                ForeColor = Color.FromArgb(150, 150, 200),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            btnAll.FlatAppearance.BorderColor = Color.FromArgb(60, 60, 100);
            btnAll.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 40, 70);
            btnAll.FlatAppearance.MouseDownBackColor = Color.FromArgb(50, 50, 85);
            btnAll.Click += (s, e) => _nudWithdrawal.Value = Math.Max(MinWithdrawal, Math.Min(_balance, 1000000m));

            _btnWithdraw = MakeActionBtn("🏧  WYPŁAĆ ŚRODKI", 20, 178, Color.FromArgb(50, 30, 15));
            _btnWithdraw.Click += async (s, e) => await HandleWithdrawalAsync();

            _lblWithStatus = MakeStatusLbl(20, 228);

            var lblNote = new Label
            {
                Text = "⏱ Czas realizacji wypłaty: 1–3 dni robocze.\n" +
                       "⚠ Minimalna wypłata to 10 zł. Sprawdź dane przed potwierdzeniem.",
                Location = new Point(20, 285),
                Size = new Size(504, 42),
                ForeColor = Color.FromArgb(100, 100, 60),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = BgPanel
            };

            _pnlWithdraw.Controls.AddRange(new Control[] {
                lblInfo, lblIban, _txtIban, lblAmount,
                _nudWithdrawal, btnAll, _btnWithdraw, _lblWithStatus, lblNote
            });

            _pnlContent.Controls.Add(_pnlWithdraw);
        }

        private void BuildHistoryPanel()
        {
            _pnlHistory = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgPanel
            };

            _dgHistory = new DataGridView
            {
                Location = new Point(10, 10),
                Size = new Size(524, 448),
                BackgroundColor = BgPanel,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 9f),
                GridColor = Color.FromArgb(25, 50, 35),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _dgHistory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(8, 30, 20);
            _dgHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(180, 160, 100);
            _dgHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _dgHistory.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(8, 30, 20);
            _dgHistory.DefaultCellStyle.BackColor = Color.FromArgb(14, 45, 30);
            _dgHistory.DefaultCellStyle.ForeColor = Color.FromArgb(210, 200, 175);
            _dgHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 70, 45);
            _dgHistory.DefaultCellStyle.SelectionForeColor = Color.White;
            _dgHistory.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(18, 52, 34);
            _dgHistory.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _dgHistory.ColumnHeadersHeight = 32;
            _dgHistory.EnableHeadersVisualStyles = false;

            _dgHistory.Columns.AddRange(new DataGridViewColumn[]
            {
                new DataGridViewTextBoxColumn { Name = "Date",   HeaderText = "Data",   FillWeight = 28 },
                new DataGridViewTextBoxColumn { Name = "Type",   HeaderText = "Typ",    FillWeight = 22 },
                new DataGridViewTextBoxColumn { Name = "Amount", HeaderText = "Kwota",  FillWeight = 22 },
                new DataGridViewTextBoxColumn { Name = "Bal",    HeaderText = "Saldo",  FillWeight = 28 },
            });

            _pnlHistory.Controls.Add(_dgHistory);
            _pnlContent.Controls.Add(_pnlHistory);
        }

        private async Task LoadHistoryAsync()
        {
            var player = await _playerService.GetByIdAsync(_playerId);
            if (player == null) return;

            var transactions = await _playerService.GetTransactionsAsync(_playerId, 50);

            _dgHistory.Rows.Clear();
            foreach (var tx in transactions.OrderByDescending(t => t.CreatedAt))
            {
                var typeLabel = tx.Type switch
                {
                    TransactionType.Deposit => "💰 Wpłata",
                    TransactionType.Withdrawal => "🏧 Wypłata",
                    TransactionType.Bet => "🎲 Zakład",
                    TransactionType.Win => "🏆 Wygrana",
                    TransactionType.Refund => "↩ Zwrot",
                    _ => tx.Type.ToString()
                };

                int row = _dgHistory.Rows.Add(
                    tx.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    typeLabel,
                    tx.Type == TransactionType.Withdrawal || tx.Type == TransactionType.Bet
                        ? $"-{tx.Amount:N2} zł"
                        : $"+{tx.Amount:N2} zł",
                    $"{tx.BalanceAfter:N2} zł"
                );

                var color = tx.Type switch
                {
                    TransactionType.Deposit or TransactionType.Win or TransactionType.Refund
                        => Color.FromArgb(18, 55, 30),
                    TransactionType.Withdrawal or TransactionType.Bet
                        => Color.FromArgb(50, 22, 22),
                    _ => Color.FromArgb(14, 45, 30)
                };
                _dgHistory.Rows[row].DefaultCellStyle.BackColor = color;

                var fgColor = tx.Type switch
                {
                    TransactionType.Deposit or TransactionType.Win or TransactionType.Refund
                        => Color.FromArgb(100, 200, 120),
                    TransactionType.Withdrawal or TransactionType.Bet
                        => Color.FromArgb(200, 100, 100),
                    _ => Color.FromArgb(210, 200, 175)
                };
                _dgHistory.Rows[row].Cells[2].Style.ForeColor = fgColor;
            }
        }

        private async Task HandleDepositAsync()
        {
            _lblDepStatus.Text = "";
            var amount = _nudDeposit.Value;

            if (amount < MinDeposit)
            { ShowStatus(_lblDepStatus, $"Minimalna wpłata to {MinDeposit:N0} zł.", false); return; }
            if (amount > MaxDeposit)
            { ShowStatus(_lblDepStatus, $"Maksymalna jednorazowa wpłata to {MaxDeposit:N0} zł.", false); return; }

            _btnDeposit.Enabled = false;
            _btnDeposit.Text = "⏳ Przetwarzanie...";

            await Task.Delay(1500);

            var ok = await _playerService.UpdateBalanceAsync(
                _playerId, amount, TransactionType.Deposit,
                $"Wpłata — {_selectedMethod}");

            if (ok)
            {
                _balance += amount;
                UpdateBalance();
                await LoadHistoryAsync();
                ShowStatus(_lblDepStatus, $"✓ Wpłacono {amount:N2} zł ({_selectedMethod}). Saldo zaktualizowane!", true);
            }
            else
            {
                ShowStatus(_lblDepStatus, "Błąd podczas przetwarzania wpłaty. Spróbuj ponownie.", false);
            }

            _btnDeposit.Enabled = true;
            _btnDeposit.Text = "💳  WPŁAĆ ŚRODKI";
        }

        private async Task HandleWithdrawalAsync()
        {
            _lblWithStatus.Text = "";
            var amount = _nudWithdrawal.Value;
            var iban = _txtIban.Text.Trim().Replace(" ", "");

            if (amount < MinWithdrawal)
            { ShowStatus(_lblWithStatus, $"Minimalna wypłata to {MinWithdrawal:N0} zł.", false); return; }
            if (amount > _balance)
            { ShowStatus(_lblWithStatus, "Niewystarczające saldo.", false); return; }
            if (string.IsNullOrEmpty(iban) || iban.Length < 15)
            { ShowStatus(_lblWithStatus, "Podaj prawidłowy numer IBAN.", false); return; }

            var confirm = MessageBox.Show(
                $"Czy na pewno chcesz wypłacić {amount:N2} zł na konto:\n{_txtIban.Text.Trim()}?",
                "Potwierdzenie wypłaty",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            _btnWithdraw.Enabled = false;
            _btnWithdraw.Text = "⏳ Przetwarzanie...";

            await Task.Delay(2000);

            var ok = await _playerService.UpdateBalanceAsync(
                _playerId, -amount, TransactionType.Withdrawal,
                $"Wypłata na IBAN: {_txtIban.Text.Trim()}");

            if (ok)
            {
                _balance -= amount;
                UpdateBalance();
                await LoadHistoryAsync();
                ShowStatus(_lblWithStatus,
                    $"✓ Zlecenie wypłaty {amount:N2} zł przyjęte. Realizacja 1–3 dni robocze.", true);
            }
            else
            {
                ShowStatus(_lblWithStatus, "Błąd wypłaty. Sprawdź saldo i spróbuj ponownie.", false);
            }

            _btnWithdraw.Enabled = true;
            _btnWithdraw.Text = "🏧  WYPŁAĆ ŚRODKI";
        }

        private void UpdateBalance()
        {
            _lblBalance.Text = FormatBalance(_balance);
            _onBalanceChanged(_balance);
        }

        private static string FormatBalance(decimal b) => $"{b:N2} zł";

        private static void ShowStatus(Label lbl, string msg, bool success)
        {
            lbl.Text = msg;
            lbl.ForeColor = success ? Color.FromArgb(80, 200, 110) : Color.FromArgb(210, 80, 80);
        }

        private static Label MakeLbl(string text, int x, int y) => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 9f),
            BackColor = BgPanel
        };

        private static NumericUpDown MakeNumeric(int x, int y, decimal min, decimal max) => new NumericUpDown
        {
            Location = new Point(x, y),
            Size = new Size(330, 30),
            Minimum = min,
            Maximum = max,
            Value = min,
            DecimalPlaces = 2,
            Increment = 10m,
            BackColor = BgInput,
            ForeColor = TextLight,
            Font = new Font("Segoe UI", 12f),
            BorderStyle = BorderStyle.FixedSingle
        };

        private static Button MakeActionBtn(string text, int x, int y, Color bg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(504, 42),
                BackColor = bg,
                ForeColor = Color.FromArgb(230, 215, 180),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Gold;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, bg.R + 20), Math.Min(255, bg.G + 20), Math.Min(255, bg.B + 20));
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(
                Math.Min(255, bg.R + 10), Math.Min(255, bg.G + 10), Math.Min(255, bg.B + 10));
            return btn;
        }

        private static Button MakeQuickBtn(string text, int x)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 0),
                Size = new Size(96, 32),
                BackColor = Color.FromArgb(20, 50, 30),
                ForeColor = Color.FromArgb(180, 210, 160),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(40, 80, 50);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 70, 40);
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(25, 60, 35);
            return btn;
        }

        private static Label MakeStatusLbl(int x, int y) => new Label
        {
            Text = "",
            Location = new Point(x, y),
            Size = new Size(504, 44),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9.5f),
            AutoSize = false,
            BackColor = BgPanel
        };
    }
}