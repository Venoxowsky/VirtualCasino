using VirtualCasino.Core.Services;
using VirtualCasino.Data;
using VirtualCasino.WinForms.Forms;
using VirtualCasino.Data.Services;

namespace VirtualCasino.WinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetHighDpiMode(HighDpiMode.SystemAware);

            var db = DbContextFactory.Create();
            var playerService  = new PlayerService(db);
            var historyService = new HistoryService(db);

            bool running = true;
            while (running)
            {
                using var loginForm = new LoginForm(playerService);
                var loginResult = loginForm.ShowDialog();

                if (loginResult == DialogResult.OK && loginForm.LoggedInPlayer != null)
                {
                    var player = loginForm.LoggedInPlayer;
                    using var mainForm = new MainForm(player, historyService, playerService);
                    var mainResult = mainForm.ShowDialog();

                    if (mainResult == DialogResult.Retry)
                        continue;
                    else
                        running = false;
                }
                else
                {
                    running = false;
                }
            }

            db.Dispose();
        }
    }
}