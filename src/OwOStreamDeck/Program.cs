using System.Windows.Forms;

namespace OwOStreamDeck;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Enable High DPI awareness and visual styles for modern Windows display
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Global safety exception handler
        Application.ThreadException += (sender, e) =>
        {
            System.Diagnostics.Debug.WriteLine($"Unhandled ThreadException: {e.Exception.Message}");
            MessageBox.Show(
                $"Đã xảy ra lỗi: {e.Exception.Message}",
                "OwO Stream Deck - Cảnh báo",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        };

        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unhandled Domain Exception: {ex.Message}");
            }
        };

        Application.Run(new MainForm());
    }
}
