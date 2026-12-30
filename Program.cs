using AgenteTucano.Models;

namespace AgenteTucano;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var settings = AppSettings.Load();
        Application.Run(new MainForm(settings));
    }
}
