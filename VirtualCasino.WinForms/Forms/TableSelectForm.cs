using System.Drawing.Drawing2D;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class TableSelectForm : Form
    {
        private readonly decimal _playerBalance;
        public TableConfig? SelectedTable { get; private set; }

        public TableSelectForm(decimal playerBalance)
        {
            _playerBalance = playerBalance;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Virtual Casino — Wybierz Stół";
            Size = new Size(920, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = Color.FromArgb(8, 30, 20);
            Font = new Font("Segoe UI", 9.5f);

            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.FromArgb(5, 20, 13)
            };

            var lblTitle = new Label
            {
                Text = "♠  WYBIERZ STÓŁ  ♠",
                Font = new Font("Georgia", 20f, FontStyle.Bold),
                ForeColor = Color.FromArgb(201, 168, 76),
                AutoSize = true,
                Location = new Point(20, 12)
            };

            var lblSub = new Label
            {
                Text = $"Twoje saldo: {_playerBalance:N2} zł",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Color.FromArgb(80, 180, 90),
                AutoSize = true,
                Location = new Point(22, 44)
            };

            var btnBack = MakeSmallButton("← Wróć", 0, 22, 90, 28);
            btnBack.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBack.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Load += (s, e) => btnBack.Left = pnlHeader.Width - btnBack.Width - 12;
            pnlHeader.Resize += (s, e) => btnBack.Left = pnlHeader.Width - btnBack.Width - 12;

            var sep = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(60, 50, 20) };
            pnlHeader.Controls.AddRange(new Control[] { lblTitle, lblSub, btnBack, sep });
            Controls.Add(pnlHeader);

            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };

            Point _dragStart = Point.Empty; bool _dragging = false;
            void StartDrag(object? s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = Cursor.Position; } }
            void DoDrag(object? s, MouseEventArgs e) { if (_dragging) { var p = Cursor.Position; Location = new Point(Location.X + p.X - _dragStart.X, Location.Y + p.Y - _dragStart.Y); _dragStart = p; } }
            void StopDrag(object? s, MouseEventArgs e) { _dragging = false; }
            foreach (Control c in new Control[] { pnlHeader, lblTitle, lblSub })
            { c.MouseDown += StartDrag; c.MouseMove += DoDrag; c.MouseUp += StopDrag; }

            var pnlGrid = new Panel
            {
                Location = new Point(0, 72),
                Size = new Size(920, 480),
                BackColor = Color.Transparent
            };

            var tables = TableConfig.BlackjackTables;
            int cols = 2;
            int cardW = 410, cardH = 200, gapX = 30, gapY = 20;
            int startX = (920 - cols * cardW - (cols - 1) * gapX) / 2;
            int startY = 20;

            for (int i = 0; i < tables.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;
                int x = startX + col * (cardW + gapX);
                int y = startY + row * (cardH + gapY);
                var card = BuildTableCard(tables[i], x, y, cardW, cardH);
                pnlGrid.Controls.Add(card);
            }

            Controls.Add(pnlGrid);

            var pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(5, 18, 12)
            };
            var footerLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(40, 35, 12) };
            var lblNote = new Label
            {
                Text = "♦  Blackjack wypłaca 3:2 na wszystkich stołach  •  Krupier staje na 17  ♦",
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(80, 100, 70),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlFooter.Controls.AddRange(new Control[] { footerLine, lblNote });
            Controls.Add(pnlFooter);

            var iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "casino.ico");
            if (File.Exists(iconPath))
                Icon = new Icon(iconPath);
        }

        private Panel BuildTableCard(TableConfig table, int x, int y, int w, int h)
        {
            bool canAfford = _playerBalance >= table.MinBet;
            var bgColor = ColorTranslator.FromHtml(table.ColorHex);

            var card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = canAfford ? bgColor : Color.FromArgb(20, 20, 20),
                Cursor = canAfford ? Cursors.Hand : Cursors.Default
            };

            card.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                var borderColor = canAfford ? Color.FromArgb(90, 72, 20) : Color.FromArgb(45, 45, 45);
                using var pen = new Pen(borderColor, 1.5f);
                g.DrawRectangle(pen, rect);
                if (canAfford)
                {
                    using var accentPen = new Pen(Color.FromArgb(160, 130, 40), 2f);
                    g.DrawLine(accentPen, 0, 0, card.Width, 0);
                }
            };

            int pad = 16;
            int innerW = w - pad * 2;

            var lblIcon = new Label
            {
                Text = table.Icon,
                Font = new Font("Segoe UI Symbol", 26f),
                ForeColor = canAfford ? Color.FromArgb(201, 168, 76) : Color.FromArgb(60, 60, 60),
                Location = new Point(pad, 12),
                Size = new Size(46, 46)
            };

            var lblName = new Label
            {
                Text = table.Name,
                Font = new Font("Georgia", 13f, FontStyle.Bold),
                ForeColor = canAfford ? Color.FromArgb(220, 205, 165) : Color.FromArgb(70, 70, 70),
                Location = new Point(pad + 52, 12),
                Size = new Size(innerW - 52, 24),
                AutoEllipsis = false
            };

            var lblSub = new Label
            {
                Text = table.Subtitle,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                ForeColor = canAfford ? Color.FromArgb(130, 115, 75) : Color.FromArgb(55, 55, 55),
                Location = new Point(pad + 52, 36),
                Size = new Size(innerW - 52, 18)
            };

            var lblDesc = new Label
            {
                Text = table.Description,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = canAfford ? Color.FromArgb(155, 143, 110) : Color.FromArgb(55, 55, 55),
                Location = new Point(pad, 64),
                Size = new Size(innerW, 36),
                BackColor = Color.Transparent
            };

            var lblMinLabel = new Label
            {
                Text = "MIN",
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = canAfford ? Color.FromArgb(100, 150, 100) : Color.FromArgb(50, 50, 50),
                Location = new Point(pad, 106),
                AutoSize = true
            };
            var lblMin = new Label
            {
                Text = $"{table.MinBet:N0} zł",
                Font = new Font("Georgia", 14f, FontStyle.Bold),
                ForeColor = canAfford ? Color.FromArgb(80, 200, 100) : Color.FromArgb(55, 55, 55),
                Location = new Point(pad, 118),
                AutoSize = true
            };

            var lblSep = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 12f),
                ForeColor = canAfford ? Color.FromArgb(100, 90, 60) : Color.FromArgb(45, 45, 45),
                Location = new Point(pad + 90, 120),
                AutoSize = true
            };

            var lblMaxLabel = new Label
            {
                Text = "MAX",
                Font = new Font("Segoe UI", 7f, FontStyle.Bold),
                ForeColor = canAfford ? Color.FromArgb(160, 100, 80) : Color.FromArgb(50, 50, 50),
                Location = new Point(pad + 118, 106),
                AutoSize = true
            };
            var lblMax = new Label
            {
                Text = $"{table.MaxBet:N0} zł",
                Font = new Font("Georgia", 14f, FontStyle.Bold),
                ForeColor = canAfford ? Color.FromArgb(210, 130, 80) : Color.FromArgb(55, 55, 55),
                Location = new Point(pad + 118, 118),
                AutoSize = true
            };

            var lblDecks = new Label
            {
                Text = $"{table.NumberOfDecks} talie",
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = canAfford ? Color.FromArgb(80, 100, 80) : Color.FromArgb(45, 45, 45),
                Location = new Point(pad, 148),
                AutoSize = true
            };

            card.Controls.AddRange(new Control[] { lblIcon, lblName, lblSub, lblDesc,
                lblMinLabel, lblMin, lblSep, lblMaxLabel, lblMax, lblDecks });

            if (canAfford)
            {
                var btnPlay = MakeGoldButton("Graj przy tym stole  →", pad, 162, innerW, 32);
                btnPlay.Click += (s, e) =>
                {
                    SelectedTable = table;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                card.Controls.Add(btnPlay);

                void Hover(bool over) => card.BackColor = over ? LightenColor(bgColor, 15) : bgColor;
                card.MouseEnter += (s, e) => Hover(true);
                card.MouseLeave += (s, e) => Hover(false);
                foreach (Control child in card.Controls)
                {
                    child.MouseEnter += (s, e) => Hover(true);
                    child.MouseLeave += (s, e) => Hover(false);
                }
            }
            else
            {
                var lblLocked = new Label
                {
                    Text = $"🔒  Wymagane min. {table.MinBet:N0} zł",
                    Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                    ForeColor = Color.FromArgb(120, 60, 60),
                    Location = new Point(pad, 162),
                    AutoSize = true
                };
                card.Controls.Add(lblLocked);
            }

            return card;
        }

        private static Color LightenColor(Color c, int amount) =>
            Color.FromArgb(
                Math.Min(255, c.R + amount),
                Math.Min(255, c.G + amount),
                Math.Min(255, c.B + amount));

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
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(145, 115, 38);
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(112, 85, 20);
            btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(88, 66, 14);
            return btn;
        }
    }
}