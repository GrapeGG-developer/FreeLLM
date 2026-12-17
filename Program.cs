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
            MessageBox.Show(
                "FreeLLM уже запущен — иконка в системном трее.",
                "FreeLLM",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        try
        {
            MetroHost.Run(startHidden);
        }
        catch (Exception ex)
        {
            var log = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "FreeLLM-crash.log");
            System.IO.File.WriteAllText(log, $"{ex}\n\n{ex.StackTrace}");
            MessageBox.Show(
                $"FreeLLM crashed:\n\n{ex.Message}\n\nFull log: {log}",
                "FreeLLM Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
