using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class HistoryForm : Form
    {
        private bool _dragging;
        private Point _dragStart;
        private readonly IHistoryService _historyService;
        private readonly int _playerId;
        private DataGridView _dgv = null!;
        private Label _lblStats = null!;
        private ComboBox _cmbFilter = null!;
        private const int PageSize = 50;

        public HistoryForm(IHistoryService historyService, int playerId)
        {
            _historyService = historyService;
            _playerId = playerId;
            InitializeComponent();
            _ = LoadDataAsync();
        }

        private void InitializeComponent()
        {
            Text = "Virtual Casino — Historia Rozgrywek";
            Size = new Size(880, 560);
            MinimumSize = new Size(880, 560);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(8, 30, 20);
            Font = new Font("Segoe UI", 9.5f);
            var pnlFooter = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.FromArgb(5, 18, 12) };
            var footerLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(40, 35, 12) };
            var lblNote = new Label
            {
                Text = "♦  Pokazuje ostatnie 50 rozgrywek  ♦",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(70, 90, 65),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlFooter.Controls.AddRange(new Control[] { footerLine, lblNote });

            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.FromArgb(5, 20, 13) };
            var lblTitle = new Label
            {
                Text = "HISTORIA ROZGRYWEK",
                Font = new Font("Georgia", 16f, FontStyle.Bold),
                ForeColor = Color.FromArgb(201, 168, 76),
                AutoSize = true,
                Location = new Point(20, 12)
            };
            var btnClose = new Button
            {
                Text = "Zamknij",
                Size = new Size(90, 28),
                BackColor = Color.FromArgb(22, 42, 28),
                ForeColor = Color.FromArgb(155, 140, 95),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClose.FlatAppearance.BorderColor = Color.FromArgb(48, 65, 35);
            btnClose.Click += (s, e) => Close();
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, btnClose });
            pnlHeader.Resize += (s, e) => btnClose.Location = new Point(pnlHeader.Width - 100, 12);

            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(6, 22, 16) };
            var filterBot = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(35, 50, 25) };
            var lblFilter = new Label
            {
                Text = "Filtruj:",
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(140, 125, 80),
                Location = new Point(15, 13),
                AutoSize = true
            };
            _cmbFilter = new ComboBox
            {
                Location = new Point(65, 10),
                Size = new Size(130, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(18, 50, 32),
                ForeColor = Color.FromArgb(210, 195, 150),
                Font = new Font("Segoe UI", 9.5f),
                FlatStyle = FlatStyle.Flat
            };
            _cmbFilter.Items.AddRange(new object[] { "Wszystkie", "Blackjack", "Poker", "Ruletka" });
            _cmbFilter.SelectedIndex = 0;
            _cmbFilter.SelectedIndexChanged += async (s, e) => await LoadDataAsync();
            pnlFilter.Controls.AddRange(new Control[] { filterBot, lblFilter, _cmbFilter });

            _lblStats = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(5, 18, 12),
                ForeColor = Color.FromArgb(160, 145, 100),
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Ladowanie..."
            };

            _dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.FromArgb(7, 25, 15),
                ForeColor = Color.FromArgb(200, 185, 150),
                GridColor = Color.FromArgb(25, 40, 20),
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Font = new Font("Segoe UI", 9f),
                ColumnHeadersHeight = 28,
                RowTemplate = { Height = 24 },
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            _dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(8, 26, 15);
            _dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(160, 138, 70);
            _dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            _dgv.DefaultCellStyle.BackColor = Color.FromArgb(7, 22, 13);
            _dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(20, 52, 30);
            _dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(220, 205, 155);
            _dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(10, 30, 18);

            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "No", HeaderText = "#", FillWeight = 4 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Date", HeaderText = "Data i czas", FillWeight = 14 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Game", HeaderText = "Gra", FillWeight = 10 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Bet", HeaderText = "Zaklad", FillWeight = 10 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Payout", HeaderText = "Wyplata", FillWeight = 10 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Net", HeaderText = "Zysk/Strata", FillWeight = 10 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", HeaderText = "Wynik", FillWeight = 12 });

            Controls.Add(_dgv);
            Controls.Add(pnlFooter);
            Controls.Add(_lblStats);
            Controls.Add(pnlFilter);
            void StartDrag(object? s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = Cursor.Position; } }
            void DoDrag(object? s, MouseEventArgs e) { if (_dragging) { var p = Cursor.Position; Location = new Point(Location.X + p.X - _dragStart.X, Location.Y + p.Y - _dragStart.Y); _dragStart = p; } }
            void StopDrag(object? s, MouseEventArgs e) { _dragging = false; }

            foreach (Control c in new Control[] { pnlHeader }.Concat(pnlHeader.Controls.Cast<Control>()))
            {
                c.MouseDown += StartDrag;
                c.MouseMove += DoDrag;
                c.MouseUp += StopDrag;
            }
            Controls.Add(pnlHeader);

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private async Task LoadDataAsync()
        {
            _dgv.Rows.Clear();

            var sessions = (await _historyService.GetSessionsAsync(_playerId, 1, PageSize)).ToList();
            var stats = await _historyService.GetStatsAsync(_playerId);

            if (_cmbFilter.SelectedIndex > 0)
            {
                var gameType = (GameType)(_cmbFilter.SelectedIndex - 1);
                sessions = sessions.Where(s => s.GameType == gameType).ToList();
            }

            _lblStats.Text = stats.TotalGames == 0
                ? "Brak rozgrywek w historii."
                : $"Lacznie: {stats.TotalGames} gier  |  " +
                  $"Wygrane: {stats.Wins}  |  Przegrane: {stats.Losses}  |  Remisy: {stats.Pushes}  |  " +
                  $"Win rate: {stats.WinRate:N1}%  |  " +
                  $"Najwieksza wygrana: {stats.BiggestWin:N2} zl  |  " +
                  $"Bilans: {(stats.NetProfit >= 0 ? "+" : "")}{stats.NetProfit:N2} zl";

            int i = 1;
            foreach (var s in sessions)
            {
                string gameName = s.GameType switch
                {
                    GameType.Blackjack => "Blackjack",
                    GameType.Poker => "Poker",
                    GameType.Roulette => "Ruletka",
                    _ => s.GameType.ToString()
                };

                string resultText = s.Result switch
                {
                    SessionResult.Win => "Wygrana",
                    SessionResult.Loss => "Przegrana",
                    SessionResult.Push => "Remis",
                    _ => "-"
                };

                string netText = s.NetResult >= 0
                    ? $"+{s.NetResult:N2} zl"
                    : $"{s.NetResult:N2} zl";

                int rowIdx = _dgv.Rows.Add(
                    i++,
                    s.PlayedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    gameName,
                    $"{s.BetAmount:N2} zl",
                    s.WinAmount > 0 ? $"{s.WinAmount:N2} zl" : "-",
                    netText,
                    resultText
                );

                var row = _dgv.Rows[rowIdx];
                Color netColor = s.NetResult > 0
                    ? Color.FromArgb(70, 200, 90)
                    : s.NetResult < 0
                        ? Color.FromArgb(210, 70, 70)
                        : Color.FromArgb(210, 175, 60);

                row.Cells["Net"].Style.ForeColor = netColor;
                row.Cells["Net"].Style.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                row.Cells["Result"].Style.ForeColor = netColor;
            }

            if (sessions.Count == 0 && _cmbFilter.SelectedIndex == 0)
                _lblStats.Text = "Nie zagra_es jeszcze zadnej partii. Wróc tu po pierwszej grze!";
        }
    }
}