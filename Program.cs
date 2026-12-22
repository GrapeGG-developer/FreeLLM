using System.Windows.Forms;
using FreeLLM.WayUI;

namespace FreeLLM;

internal static class Program
{
    private const string MutexName = "FreeLLM_Dashboard_Singleton";

    [STAThread]
    static void Main(string[] args)
    {
        bool startHidden = false;
        foreach (var a in args)
            if (a == "--hidden") { startHidden = true; break; }

        using var mutex = new System.Threading.Mutex(true, MutexName, out bool isFirst);
        if (!isFirst)
        {
            if (!startHidden)
            {
                MessageBox.Show(
                    "FreeLLM уже запущен — иконка в системном трее.",
                    "FreeLLM",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            return;
        }

        Application.EnableVisualStyles();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => LogCrash("UI thread", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            LogCrash("AppDomain", e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            LogCrash("Task", e.Exception);
            e.SetObserved();
        };

        try
        {
            MetroHost.Run(startHidden);
        }
        catch (Exception ex)
        {
            LogCrash("Startup", ex);
            if (!startHidden)
            {
                var log = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FreeLLM-crash.log");
                MessageBox.Show(
                    $"Ошибка FreeLLM:\n\n{ex.Message}\n\nПодробности: {log}",
                    "FreeLLM — ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }

    private static void LogCrash(string source, Exception? ex)
    {
        try
        {
            var log = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FreeLLM-crash.log");
            var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}]\r\n{ex}\r\n\r\n";
            System.IO.File.AppendAllText(log, text);
        }
        catch { }
    }
}
