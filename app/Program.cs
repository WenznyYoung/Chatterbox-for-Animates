using System.Diagnostics;
using System.Windows;

namespace Chatterbox;

static class Program
{
    internal static void Open(Uri target) => Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });

    [STAThread]
    static int Main(string[] args)
    {
        var application = new Application();
        if (args.Contains("--self-test")) return Smoke.Run();
        using var singleton = new Mutex(true, @"Local\Chatterbox-for-Animates-v1", out var first);
        using var wake = new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\Chatterbox-for-Animates-show-v1");
        if (!first) { wake.Set(); return 0; }
        try
        {
            var window = new MainWindow(Vault.Open(),upgradeLogins:args.Contains("--upgrade-logins"));
            var wait = ThreadPool.RegisterWaitForSingleObject(wake, (_,_) => window.Dispatcher.InvokeAsync(window.RestoreWindow),null,-1,false);
            int result = application.Run(window);
            wait.Unregister(null);
            return result;
        }
        catch (Exception e)
        {
            MessageBox.Show("Chatterbox · " + e.GetType().Name + "\n" + Vault.Home, "Chatterbox");
            return 1;
        }
    }
}
