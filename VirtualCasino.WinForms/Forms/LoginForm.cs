using System.Text.RegularExpressions;
using VirtualCasino.Core.Interfaces;
using VirtualCasino.Core.Models;

namespace VirtualCasino.WinForms.Forms
{
    public class LoginForm : Form
    {
        private readonly IPlayerService _playerService;
        public Player? LoggedInPlayer { get; private set; }

        private Panel _pnlLogo = null!;
        private Panel _pnlTabBar = null!;
        private Panel _pnlContent = null!;
        private Panel _pnlLogin = null!;
        private Panel _pnlRegister = null!;
        private Button _btnTabLogin = null!;
        private Button _btnTabRegister = null!;

        private TextBox _txtLoginUser = null!;
        private TextBox _txtLoginPass = null!;
        private Button _btnLogin = null!;
        private Label _lblLoginError = null!;

        private TextBox _txtRegUser = null!;
        private TextBox _txtRegFirstName = null!;
        private TextBox _txtRegLastName = null!;
        private TextBox _txtRegEmail = null!;
        private DateTimePicker _dtpBirthDate = null!;
        private TextBox _txtRegPass = null!;
        private TextBox _txtRegPassConfirm = null!;
        private Button _btnRegister = null!;
        private Label _lblRegError = null!;
        private Label _lblRegSuccess = null!;

        private static readonly Color BgDark = Color.FromArgb(10, 35, 25);
        private static readonly Color BgDarker = Color.FromArgb(7, 25, 18);
        private static readonly Color BgPanel = Color.FromArgb(12, 40, 28);
        private static readonly Color BgInput = Color.FromArgb(20, 55, 38);
        private static readonly Color Gold = Color.FromArgb(201, 168, 76);
        private static readonly Color GoldDim = Color.FromArgb(140, 100, 30);
        private static readonly Color GoldBright = Color.FromArgb(170, 125, 40);
        private static readonly Color TextLight = Color.FromArgb(230, 220, 195);
        private static readonly Color TextMuted = Color.FromArgb(180, 165, 130);
        private static readonly Color TextDim = Color.FromArgb(130, 120, 100);
        private static readonly Color ErrorRed = Color.FromArgb(200, 60, 60);
        private static readonly Color SuccessGreen = Color.FromArgb(60, 180, 100);
        private static readonly Color BorderColor = Color.FromArgb(30, 70, 48);

        public LoginForm(IPlayerService playerService)
        {
            _playerService = playerService;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            Text = "Virtual Casino — Logowanie";
            Size = new Size(460, 640);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            BackColor = BgDark;
            Font = new Font("Segoe UI", 9.5f);
            DoubleBuffered = true;

            BuildLogo();
            BuildCustomTabs();
            BuildLoginPanel();
            BuildRegisterPanel();

            Controls.Add(_pnlContent);
            Controls.Add(_pnlTabBar);
            Controls.Add(_pnlLogo);

            ShowTab(true);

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

        private void BuildLogo()
        {
            _pnlLogo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = BgDarker
            };

            var lblTitle = new Label
            {
                Text = "♠  VIRTUAL CASINO  ♠",
                Font = new Font("Georgia", 20f, FontStyle.Bold),
                ForeColor = Gold,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };

            var lblSub = new Label
            {
                Text = "Zaloguj się lub utwórz konto",
                Font = new Font("Segoe UI", 9f, FontStyle.Italic),
                ForeColor = Color.FromArgb(140, 130, 110),
                AutoSize = false,
                TextAlign = ContentAlignment.BottomCenter,
                Dock = DockStyle.Bottom,
                Height = 26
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
            btnClose.Click += (s, e) => Application.Exit();
            Load += (s, e) => btnClose.Location = new Point(_pnlLogo.Width - 38, 6);
            _pnlLogo.Resize += (s, e) => btnClose.Location = new Point(_pnlLogo.Width - 38, 6);

            Point _dragStart = Point.Empty; bool _dragging = false;
            void StartDrag(object? s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = Cursor.Position; } }
            void DoDrag(object? s, MouseEventArgs e) { if (_dragging) { var p = Cursor.Position; Location = new Point(Location.X + p.X - _dragStart.X, Location.Y + p.Y - _dragStart.Y); _dragStart = p; } }
            void StopDrag(object? s, MouseEventArgs e) { _dragging = false; }
            foreach (Control c in new Control[] { _pnlLogo, lblTitle, lblSub })
            { c.MouseDown += StartDrag; c.MouseMove += DoDrag; c.MouseUp += StopDrag; }

            _pnlLogo.Controls.Add(btnClose);
            _pnlLogo.Controls.Add(lblTitle);
            _pnlLogo.Controls.Add(lblSub);
        }

        private void BuildCustomTabs()
        {
            _pnlTabBar = new Panel
            {
                Location = new Point(25, 100),
                Size = new Size(410, 38),
                BackColor = BgDarker
            };

            _btnTabLogin = MakeTabButton("Logowanie", 0);
            _btnTabRegister = MakeTabButton("Rejestracja", 205);

            _btnTabLogin.Click += (s, e) => ShowTab(true);
            _btnTabRegister.Click += (s, e) => ShowTab(false);

            _pnlTabBar.Controls.Add(_btnTabLogin);
            _pnlTabBar.Controls.Add(_btnTabRegister);

            _pnlContent = new Panel
            {
                Location = new Point(25, 138),
                Size = new Size(410, 485),
                BackColor = BgPanel
            };
        }

        private Button MakeTabButton(string text, int x)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 0),
                Size = new Size(205, 38),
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

        private void ShowTab(bool loginActive)
        {
            _pnlLogin?.SetVisibleCore2(loginActive);
            _pnlRegister?.SetVisibleCore2(!loginActive);

            if (loginActive)
            {
                _btnTabLogin.BackColor = BgPanel;
                _btnTabLogin.ForeColor = Gold;
                _btnTabLogin.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                _btnTabRegister.BackColor = BgDarker;
                _btnTabRegister.ForeColor = TextDim;
                _btnTabRegister.Font = new Font("Segoe UI", 10f);
            }
            else
            {
                _btnTabRegister.BackColor = BgPanel;
                _btnTabRegister.ForeColor = Gold;
                _btnTabRegister.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                _btnTabLogin.BackColor = BgDarker;
                _btnTabLogin.ForeColor = TextDim;
                _btnTabLogin.Font = new Font("Segoe UI", 10f);
            }
        }

        private void BuildLoginPanel()
        {
            _pnlLogin = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgPanel,
                AutoScroll = true,
                Padding = new Padding(20, 15, 20, 15)
            };

            var lblUser = MakeLabel("Nazwa użytkownika", 20, 25);
            _txtLoginUser = MakeTextBox(20, 48, 360, false);

            var lblPass = MakeLabel("Hasło", 20, 90);
            _txtLoginPass = MakeTextBox(20, 113, 360, true);
            var btnEyeLogin = MakeEyeButton(_txtLoginPass, 358, 113);

            _btnLogin = MakeActionButton("ZALOGUJ SIĘ", 20, 165, 360);
            _btnLogin.Click += async (s, e) => await HandleLoginAsync();

            _lblLoginError = MakeErrorLabel(20, 215, 360);

            var lblHint = new Label
            {
                Text = "Nowy gracz? Przejdź do zakładki Rejestracja.\n🎁 Nowi gracze otrzymują 1 000 zł bonusu powitalnego!",
                ForeColor = Color.FromArgb(100, 140, 100),
                AutoSize = false,
                Size = new Size(360, 50),
                Location = new Point(20, 260),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic)
            };

            _pnlLogin.Controls.AddRange(new Control[] {
                lblUser, _txtLoginUser, lblPass, _txtLoginPass, btnEyeLogin,
                _btnLogin, _lblLoginError, lblHint
            });

            _txtLoginPass.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) _btnLogin.PerformClick(); };

            _pnlContent.Controls.Add(_pnlLogin);
        }

        private void BuildRegisterPanel()
        {
            _pnlRegister = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgPanel,
                AutoScroll = true,
                Padding = new Padding(20, 15, 20, 15)
            };

            int y = 18, gap = 52, smallGap = 44;

            var lblFirst = MakeLabel("Imię", 20, y);
            _txtRegFirstName = MakeTextBox(20, y + 20, 170, false);
            var lblLast = MakeLabel("Nazwisko", 205, y);
            _txtRegLastName = MakeTextBox(205, y + 20, 175, false);
            y += smallGap + 20;

            var lblUser = MakeLabel("Nazwa użytkownika (nick)", 20, y);
            _txtRegUser = MakeTextBox(20, y + 20, 360, false);
            y += gap;

            var lblEmail = MakeLabel("Adres e-mail", 20, y);
            _txtRegEmail = MakeTextBox(20, y + 20, 360, false);
            y += gap;

            var lblBirth = MakeLabel("Data urodzenia", 20, y);
            _dtpBirthDate = new DateTimePicker
            {
                Location = new Point(20, y + 20),
                Size = new Size(360, 28),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddYears(-25),
                MaxDate = DateTime.Today,
                MinDate = DateTime.Today.AddYears(-120),
                CalendarMonthBackground = BgInput,
                CalendarForeColor = TextLight,
                CalendarTitleBackColor = BgDarker,
                CalendarTitleForeColor = Gold,
                CalendarTrailingForeColor = TextDim,
                BackColor = BgInput,
                ForeColor = TextLight,
                Font = new Font("Segoe UI", 11f)
            };
            y += gap;

            var lblPass = MakeLabel("Hasło", 20, y);
            _txtRegPass = MakeTextBox(20, y + 20, 360, true);
            var btnEyePass = MakeEyeButton(_txtRegPass, 358, y + 20);

            var lblPassHint = new Label
            {
                Text = "Min. 8 znaków, 1 wielka litera, 1 cyfra, 1 znak specjalny",
                Location = new Point(20, y + 52),
                Size = new Size(360, 18),
                ForeColor = Color.FromArgb(110, 130, 110),
                Font = new Font("Segoe UI", 7.5f, FontStyle.Italic)
            };
            y += 22;
            y += gap;

            var lblConfirm = MakeLabel("Potwierdź hasło", 20, y);
            _txtRegPassConfirm = MakeTextBox(20, y + 20, 360, true);
            var btnEyeConfirm = MakeEyeButton(_txtRegPassConfirm, 358, y + 20);
            y += gap;

            _btnRegister = MakeActionButton("UTWÓRZ KONTO", 20, y, 360);
            _btnRegister.Click += async (s, e) => await HandleRegisterAsync();
            y += 48;

            _lblRegError = MakeErrorLabel(20, y, 360);
            _lblRegSuccess = new Label
            {
                Text = "",
                ForeColor = SuccessGreen,
                AutoSize = false,
                Size = new Size(360, 40),
                Location = new Point(20, y),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9f)
            };

            _pnlRegister.Controls.AddRange(new Control[] {
                lblFirst, _txtRegFirstName, lblLast, _txtRegLastName,
                lblUser, _txtRegUser, lblEmail, _txtRegEmail,
                lblBirth, _dtpBirthDate, lblPass, _txtRegPass, btnEyePass, lblPassHint,
                lblConfirm, _txtRegPassConfirm, btnEyeConfirm, _btnRegister,
                _lblRegError, _lblRegSuccess
            });

            _pnlContent.Controls.Add(_pnlRegister);
        }

        private async Task HandleLoginAsync()
        {
            _lblLoginError.Text = "";
            var username = _txtLoginUser.Text.Trim();
            var password = _txtLoginPass.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            { _lblLoginError.Text = "Wypełnij wszystkie pola."; return; }

            _btnLogin.Enabled = false;
            _btnLogin.Text = "Logowanie...";

            var player = await _playerService.LoginAsync(username, password);
            if (player != null)
            {
                LoggedInPlayer = player;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                _lblLoginError.Text = "Nieprawidłowa nazwa użytkownika lub hasło.";
                _txtLoginPass.Clear();
                _btnLogin.Enabled = true;
                _btnLogin.Text = "ZALOGUJ SIĘ";
            }
        }

        private async Task HandleRegisterAsync()
        {
            _lblRegError.Text = "";
            _lblRegSuccess.Text = "";

            var username = _txtRegUser.Text.Trim();
            var firstName = _txtRegFirstName.Text.Trim();
            var lastName = _txtRegLastName.Text.Trim();
            var email = _txtRegEmail.Text.Trim();
            var dob = _dtpBirthDate.Value.Date;
            var password = _txtRegPass.Text;
            var confirm = _txtRegPassConfirm.Text;

            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
            { _lblRegError.Text = "Podaj imię i nazwisko."; return; }
            if (firstName.Length < 2 || lastName.Length < 2)
            { _lblRegError.Text = "Imię i nazwisko muszą mieć co najmniej 2 znaki."; return; }
            if (string.IsNullOrEmpty(username) || username.Length < 3 || username.Length > 20)
            { _lblRegError.Text = "Nick musi mieć 3–20 znaków."; return; }
            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            { _lblRegError.Text = "Nick może zawierać tylko litery, cyfry i _"; return; }
            if (string.IsNullOrEmpty(email) || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            { _lblRegError.Text = "Podaj prawidłowy adres e-mail."; return; }
            if (password.Length < 8)
            { _lblRegError.Text = "Hasło musi mieć minimum 8 znaków."; return; }
            if (!Regex.IsMatch(password, @"[A-Z]"))
            { _lblRegError.Text = "Hasło musi zawierać co najmniej 1 wielką literę."; return; }
            if (!Regex.IsMatch(password, @"[0-9]"))
            { _lblRegError.Text = "Hasło musi zawierać co najmniej 1 cyfrę."; return; }
            if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\|,.<>\/?]"))
            { _lblRegError.Text = "Hasło musi zawierać co najmniej 1 znak specjalny."; return; }
            if (password != confirm)
            { _lblRegError.Text = "Hasła nie są zgodne."; return; }
            var age = (int)((DateTime.Today - dob).TotalDays / 365.25);
            if (age < 18)
            { _lblRegError.Text = "Musisz mieć ukończone 18 lat."; return; }

            _btnRegister.Enabled = false;
            _btnRegister.Text = "Tworzenie konta...";

            var (player, error) = await _playerService.RegisterAsync(
                username, password, firstName, lastName, email, dob);

            if (player != null)
            {
                _lblRegSuccess.Text = $"✓ Konto '{username}' zostało utworzone! Zaloguj się.";
                _txtRegUser.Clear(); _txtRegFirstName.Clear(); _txtRegLastName.Clear();
                _txtRegEmail.Clear(); _txtRegPass.Clear(); _txtRegPassConfirm.Clear();
                ShowTab(true);
                _txtLoginUser.Text = username;
                _txtLoginPass.Focus();
            }
            else
            {
                _lblRegError.Text = error ?? "Rejestracja nie powiodła się.";
            }

            _btnRegister.Enabled = true;
            _btnRegister.Text = "UTWÓRZ KONTO";
        }

        private static Label MakeLabel(string text, int x, int y) => new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            ForeColor = TextMuted,
            Font = new Font("Segoe UI", 9f),
            BackColor = BgPanel
        };

        private static TextBox MakeTextBox(int x, int y, int w, bool isPassword) => new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(w, 30),
            UseSystemPasswordChar = isPassword,
            BackColor = BgInput,
            ForeColor = TextLight,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 11f)
        };

        private static Button MakeActionButton(string text, int x, int y, int w)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 40),
                BackColor = GoldDim,
                ForeColor = Color.FromArgb(255, 240, 200),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Gold;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = GoldBright;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(120, 85, 20);
            return btn;
        }

        private static Label MakeEyeButton(TextBox target, int x, int y)
        {
            var lbl = new Label
            {
                Text = "👁",
                Location = new Point(x, y + 4),
                Size = new Size(22, 22),
                ForeColor = Color.FromArgb(140, 160, 130),
                BackColor = BgInput,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10f),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            bool showing = false;
            lbl.MouseEnter += (s, e) => lbl.ForeColor = Gold;
            lbl.MouseLeave += (s, e) => { lbl.ForeColor = Color.FromArgb(140, 160, 130); if (showing) { showing = false; target.UseSystemPasswordChar = true; } };
            lbl.MouseDown += (s, e) => { showing = true; target.UseSystemPasswordChar = false; };
            lbl.MouseUp += (s, e) => { showing = false; target.UseSystemPasswordChar = true; };
            lbl.HandleCreated += (s, e) => lbl.BringToFront();
            return lbl;
        }

        private static Label MakeErrorLabel(int x, int y, int w) => new Label
        {
            Text = "",
            ForeColor = ErrorRed,
            AutoSize = false,
            Size = new Size(w, 40),
            Location = new Point(x, y),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9f),
            BackColor = BgPanel
        };
    }

    internal static class ControlExtensions
    {
        public static void SetVisibleCore2(this Control control, bool visible)
        {
            control.Visible = visible;
            if (visible) control.BringToFront();
        }
    }
}