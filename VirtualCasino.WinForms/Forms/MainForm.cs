using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class MainForm : Form
    {
        private Player _player;
        private readonly IHistoryService _historyService;
        private readonly IPlayerService _playerService;

        private Panel _pnlHeader = null!;
        private Label _lblWelcome = null!;
        private Label _lblBalance = null!;
        private Label _lblLastLogin = null!;
        private Panel _pnlGames = null!;
        private Panel _pnlFooter = null!;
        private Button _btnHistory = null!;
        private Button _btnLogout = null!;
        private Label _lblStatus = null!;
        private bool _logoutInProgress = false;

        public MainForm(Player player, IHistoryService historyService, IPlayerService playerService)
        {
            _player = player;
            _historyService = historyService;
            _playerService = playerService;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = $"Virtual Casino — Lobby";
            Size = new Size(820, 620);
            MinimumSize = new Size(820, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            BackColor = Color.FromArgb(10, 35, 25);
            Font = new Font("Segoe UI", 9.5f);

            BuildHeader();
            BuildGameCards();
            BuildFooter();
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; HandleLogout(); } };

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private void BuildHeader()
        {
            _pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = Color.FromArgb(6, 22, 16),
                Padding = new Padding(20, 10, 20, 10)
            };

            var separator = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 2,
                BackColor = Color.FromArgb(100, 80, 30)
            };

            var lblCasino = new Label
            {
                Text = "♠  VIRTUAL CASINO  ♥",
                Font = new Font("Georgia", 22f, FontStyle.Bold),
                ForeColor = Color.FromArgb(201, 168, 76),
                AutoSize = true,
                Anchor = AnchorStyles.Top
            };
            _pnlHeader.Resize += (s, e) => lblCasino.Location = new Point((_pnlHeader.Width - lblCasino.PreferredWidth) / 2, 26);
            Load += (s, e) => lblCasino.Location = new Point((_pnlHeader.Width - lblCasino.PreferredWidth) / 2, 26);

            _lblWelcome = new Label
            {
                Text = $"Witaj, {_player.Username}!",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 190, 160),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _lblBalance = new Label
            {
                Text = FormatBalance(_player.Balance),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 200, 100),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _lblLastLogin = new Label
            {
                Text = $"Ostatnie logowanie: {_player.LastLoginAt.ToLocalTime():dd.MM.yyyy HH:mm}",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 120, 100),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _btnLogout = new Button
            {
                Text = "⏻ Wyloguj",
                Size = new Size(100, 28),
                BackColor = Color.FromArgb(50, 18, 18),
                ForeColor = Color.FromArgb(180, 100, 100),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnLogout.FlatAppearance.BorderColor = Color.FromArgb(100, 50, 50);
            _btnLogout.FlatAppearance.MouseOverBackColor = Color.FromArgb(70, 25, 25);
            _btnLogout.Click += (s, e) => HandleLogout();

            void PositionHeaderRight()
            {
                int rightEdge = _pnlHeader.ClientSize.Width - 20;
                int btnW = _btnLogout.Width;
                _btnLogout.Location = new Point(rightEdge - btnW, 30);
                int infoRight = _btnLogout.Left - 12;
                _lblWelcome.Location = new Point(infoRight - _lblWelcome.PreferredWidth, 12);
                _lblBalance.Location = new Point(infoRight - _lblBalance.PreferredWidth, 36);
                _lblLastLogin.Location = new Point(infoRight - _lblLastLogin.PreferredWidth, 62);
            }
            _pnlHeader.Resize += (s, e) => PositionHeaderRight();
            Load += (s, e) => PositionHeaderRight();

            _pnlHeader.Controls.AddRange(new Control[] {
                lblCasino, _lblWelcome, _lblBalance, _lblLastLogin, _btnLogout, separator
            });

            Controls.Add(_pnlHeader);
        }

        private void BuildGameCards()
        {
            _pnlGames = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(30)
            };

            var lblSection = new Label
            {
                Text = "WYBIERZ GRĘ",
                Font = new Font("Georgia", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(130, 115, 80),
                Location = new Point(30, 10),
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 5)
            };
            _pnlGames.Controls.Add(lblSection);

            var line = new Panel
            {
                Location = new Point(30, 34),
                Size = new Size(740, 1),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.FromArgb(60, 50, 25)
            };
            _pnlGames.Controls.Add(line);

            var games = new[]
            {
                new GameCardData("♠", "BLACKJACK", "21",
                    "Pobij krupiera nie przekraczając 21.\nKlasyczna rozgrywka z możliwością\nDouble Down i Split.",
                    Color.FromArgb(25, 65, 45), "Otwórz Blackjack", new[] {
                        "🃏 Cel: dobić do 21 lub pobić krupiera",
                        "🔢 As = 1 lub 11, figury = 10",
                        "⚡ Blackjack wypłaca 3:2",
                        "✌ Split przy parze identycznych kart",
                        "✦ Double Down — podwój zakład po 2 kartach",
                        "🛑 Krupier dobiera do 17, staje na 17+",
                    }),

                new GameCardData("♥", "POKER", "Texas Hold'em",
                    "2 karty w ręku, 5 wspólnych na stole.\nBlefuj, licytuj, zdobywaj pule.",
                    Color.FromArgb(50, 18, 18), "Otwórz Poker", new[] {
                        "🃏 2 karty w ręku + 5 wspólnych na stole",
                        "💰 Small blind = 10 zł, Big blind = 20 zł",
                        "🔄 Rundy: Pre-flop → Flop → Turn → River",
                        "🤖 Gra 1 na 1 z krupierem",
                        "🏆 Najlepszy układ 5 kart wygrywa pulę",
                        "1. Wysoka karta  2. Para  3. Dwie pary",
                        "4. Trójka  5. Strit  6. Kolor",
                        "7. Full  8. Kareta  9. Poker królewski",
                    }),

                new GameCardData("◉", "RULETKA", "European",
                    "Europejska ruletka 2D stworzona w C#.\nAnimowane koło z pełną fizyką.\nZakłady na liczby, kolory, szanse.",
                    Color.FromArgb(15, 25, 55), "Otwórz Ruletkę", new[] {
                        "🎯 Obstawiaj liczby 0–36 lub grupy",
                        "🔴 Kolor (Czerwony/Czarny) — wypłata 1:1",
                        "🔢 Tuzin (1–12, 13–24, 25–36) — wypłata 2:1",
                        "🎱 Pojedyncza liczba — wypłata 35:1",
                        "✌ Split (2 liczby) — wypłata 17:1",
                        "⚙ Tylko jedno zero — lepsza szansa niż US",
                    })
            };

            var flow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(40, 50, 40, 20),
                CellBorderStyle = TableLayoutPanelCellBorderStyle.None
            };
            flow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            flow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));

            for (int i = 0; i < games.Length; i++)
            {
                var card = BuildGameCard(games[i], 0, 0);
                card.Dock = DockStyle.Fill;
                card.Margin = new Padding(12, 8, 12, 8);
                card.Resize += (s, e) =>
                {
                    foreach (Control child in card.Controls)
                    {
                        if (child is Button btn)
                        {
                            btn.Width = card.Width - 32;
                            btn.Top = card.Height - 52;
                        }
                        if (child is Label lbl && lbl.AutoSize == false)
                            lbl.Width = card.Width - 32;
                    }
                };
                flow.Controls.Add(card, i, 0);
            }
            _pnlGames.Controls.Add(flow);

            Controls.Add(_pnlGames);
        }

        private Panel BuildGameCard(GameCardData data, int x, int y)
        {
            var card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(228, 310),
                BackColor = data.BackColor,
                Cursor = Cursors.Hand,
                Padding = new Padding(16)
            };

            card.Paint += (s, e) =>
            {
                var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                using var pen = new Pen(Color.FromArgb(80, 65, 25), 1);
                e.Graphics.DrawRectangle(pen, rect);
                using var goldPen = new Pen(Color.FromArgb(201, 168, 76), 4);
                e.Graphics.DrawLine(goldPen, 0, 2, card.Width, 2);
            };

            var lblIcon = new Label
            {
                Text = data.Icon,
                Font = new Font("Segoe UI Symbol", 32f),
                ForeColor = Color.FromArgb(201, 168, 76),
                AutoSize = false,
                Size = new Size(196, 60),
                Location = new Point(16, 16),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblName = new Label
            {
                Text = data.Name,
                Font = new Font("Georgia", 14f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 205, 165),
                AutoSize = false,
                Size = new Size(196, 28),
                Location = new Point(16, 82),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblVariant = new Label
            {
                Text = data.Variant,
                Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                ForeColor = Color.FromArgb(130, 120, 90),
                AutoSize = false,
                Size = new Size(196, 20),
                Location = new Point(16, 110),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblDesc = new Label
            {
                Text = data.Description,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(160, 150, 120),
                AutoSize = false,
                Size = new Size(196, 52),
                Location = new Point(16, 138),
                TextAlign = ContentAlignment.TopLeft
            };

            var sep = new Panel
            {
                Location = new Point(16, 195),
                Size = new Size(196, 1),
                BackColor = Color.FromArgb(60, 50, 20)
            };

            var lblRulesTitle = new Label
            {
                Text = "ZASADY",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(150, 130, 70),
                AutoSize = false,
                Size = new Size(196, 16),
                Location = new Point(16, 202),
                TextAlign = ContentAlignment.MiddleLeft
            };

            int ry = 220;
            var ruleControls = new List<Control> { lblIcon, lblName, lblVariant, lblDesc, sep, lblRulesTitle };
            foreach (var rule in data.Rules)
            {
                var lbl = new Label
                {
                    Text = rule,
                    Font = new Font("Segoe UI", 7.8f),
                    ForeColor = Color.FromArgb(175, 165, 135),
                    AutoSize = false,
                    Size = new Size(196, 15),
                    Location = new Point(16, ry),
                    TextAlign = ContentAlignment.MiddleLeft
                };
                ruleControls.Add(lbl);
                ry += 17;
            }

            var btnPlay = MakeGoldButton(data.ButtonText, 16, ry + 6, 196, 38);
            btnPlay.Click += (s, e) => OnGameClick(data.Name);
            ruleControls.Add(btnPlay);

            card.Height = ry + 6 + 38 + 16;

            card.Controls.AddRange(ruleControls.ToArray());

            void Hover(bool isOver)
            {
                card.BackColor = isOver
                    ? LightenColor(data.BackColor, 15)
                    : data.BackColor;
            }

            card.MouseEnter += (s, e) => Hover(true);
            card.MouseLeave += (s, e) => Hover(false);

            return card;
        }


        private void BuildFooter()
        {
            _pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 50,
                BackColor = Color.FromArgb(6, 22, 16),
                Padding = new Padding(20, 6, 20, 6)
            };

            var topLine = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = Color.FromArgb(50, 40, 15)
            };

            _btnHistory = MakeGoldButton("📋 Historia rozgrywek", 20, 10, 180, 30);
            _btnHistory.Click += (s, e) => OpenHistory();

            var btnWallet = MakeGoldButton("💳 Portfel", 210, 10, 130, 30);
            btnWallet.Click += (s, e) =>
            {
                using var walletForm = new WalletForm(_playerService, _player.Id, _player.Balance,
                    newBalance => { _player.Balance = newBalance; RefreshBalance(newBalance); });
                walletForm.ShowDialog(this);
            };

            _lblStatus = new Label
            {
                Text = "♦  Graj odpowiedzialnie  ♦",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(70, 90, 70),
                AutoSize = true,
                Location = new Point(360, 16)
            };

            _pnlFooter.Controls.AddRange(new Control[] { topLine, _btnHistory, btnWallet, _lblStatus });
            Controls.Add(_pnlFooter);
        }

        private void OnGameClick(string gameName)
        {
            switch (gameName)
            {
                case "BLACKJACK":
                    using (var tableSelect = new TableSelectForm(_player.Balance))
                    {
                        if (tableSelect.ShowDialog(this) == DialogResult.OK && tableSelect.SelectedTable != null)
                        {
                            var bjForm = new BlackjackForm(_player.Balance, _historyService, _player.Id,
                                tableSelect.SelectedTable, newBalance =>
                                {
                                    _player.Balance = newBalance;
                                    RefreshBalance(newBalance);
                                });
                            bjForm.ShowDialog(this);
                        }
                    }
                    break;
                case "POKER":
                    var pokerForm = new PokerForm(_player.Balance, _historyService, _player.Id,
                        newBalance =>
                        {
                            _player.Balance = newBalance;
                            RefreshBalance(newBalance);
                        });
                    pokerForm.ShowDialog(this);
                    break;
                case "RULETKA":
                    var rouletteForm = new RouletteForm(_player.Balance, _historyService, _player.Id,
                        newBalance =>
                        {
                            _player.Balance = newBalance;
                            RefreshBalance(newBalance);
                        });
                    rouletteForm.ShowDialog(this);
                    break;
            }
        }

        private void OpenHistory()
        {
            var form = new HistoryForm(_historyService, _player.Id);
            form.ShowDialog(this);
        }

        private void HandleLogout()
        {
            if (_logoutInProgress) return;
            _logoutInProgress = true;

            var result = MessageBox.Show("Czy na pewno chcesz się wylogować?",
                "Wylogowanie", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                DialogResult = DialogResult.Retry;
                Close();
            }
            else
            {
                _logoutInProgress = false;
            }
        }

        public void RefreshBalance(decimal newBalance)
        {
            _player.Balance = newBalance;
            var color = newBalance >= 0 ? Color.FromArgb(80, 200, 100) : Color.FromArgb(200, 80, 80);
            _lblBalance.Text = FormatBalance(newBalance);
            _lblBalance.ForeColor = color;
        }

        private static string FormatBalance(decimal balance)
            => $"Saldo: {balance:N2} zł";

        private static Button MakeGoldButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = Color.FromArgb(100, 75, 20),
                ForeColor = Color.FromArgb(255, 235, 180),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(150, 120, 40);
            btn.FlatAppearance.BorderSize = 1;
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(130, 98, 28);
            btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(100, 75, 20);
            return btn;
        }

        private static Color LightenColor(Color color, int amount)
        {
            return Color.FromArgb(
                Math.Min(255, color.R + amount),
                Math.Min(255, color.G + amount),
                Math.Min(255, color.B + amount));
        }

        private record GameCardData(string Icon, string Name, string Variant,
            string Description, Color BackColor, string ButtonText, string[] Rules);
    }
}