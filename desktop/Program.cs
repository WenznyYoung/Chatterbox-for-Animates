using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Themes.Fluent;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using System.Diagnostics;

namespace Chatterbox;

static class Program
{
    internal static void Open(Uri target)
    {
        if (target.Scheme != "https" || target.Host is not ("t.me" or "api.animates.ai"))
            throw new InvalidOperationException("Unexpected link");
        Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });
    }

    internal static Stream Logo() => typeof(Program).Assembly.GetManifestResourceStream("Chatterbox.png")!;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--self-test"]) return Smoke.Run();
        if (args is ["--keychain-test"] && OperatingSystem.IsMacOS())
        {
            MacKeychain.RoundTrip();
            Console.WriteLine("PASS login Keychain round trip and cleanup");
            return 0;
        }
        if (args is ["--ui-test", var folder])
        {
            DesktopApp.Preview = Directory.CreateDirectory(folder).FullName;
        }
        else if (!OperatingSystem.IsMacOS()) return 2;

        using var single = new Mutex(true, "ChatterboxMacPreview-v1", out var first);
        if (!first && DesktopApp.Preview == null) return 3;
        return AppBuilder.Configure<DesktopApp>().UsePlatformDetect()
            .StartWithClassicDesktopLifetime(args);
    }
}

sealed class DesktopApp : Application
{
    public static string? Preview;
    public override void Initialize()
    {
        var theme = new FluentTheme();
        theme.Palettes[ThemeVariant.Light] = new ColorPaletteResources { Accent=Color.Parse("#087C6D") };
        theme.Palettes[ThemeVariant.Dark] = new ColorPaletteResources { Accent=Color.Parse("#90DFCA") };
        Styles.Add(theme);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime life)
            throw new InvalidOperationException();
        byte[]? key = null;
        try
        {
            string home = Preview == null
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library","Application Support","Chatterbox for Animates","preview")
                : Path.Combine(Path.GetTempPath(),"Chatterbox-UI-" + Guid.NewGuid().ToString("N"));
            key = Preview == null
                ? MacKeychain.Open("io.github.wenznyyoung.chatterbox.preview", !Directory.Exists(home) || !Directory.EnumerateFiles(home,"*.bin").Any())
                : RandomNumberGenerator.GetBytes(32);
            var window = new ChatWindow(new Vault(home,key));
            life.MainWindow = window;
            using var stream = Program.Logo();
            var open = new NativeMenuItem("Show Chatterbox");
            var quit = new NativeMenuItem("Quit Chatterbox");
            var tray = new TrayIcon { Icon = new WindowIcon(stream), Menu = new NativeMenu { open, quit },
                ToolTipText="Chatterbox for Animates", IsVisible=true };
            void Show() { window.Show(); window.WindowState = WindowState.Normal; window.Activate(); }
            open.Click += (_,_) => Show();
            tray.Clicked += (_,_) => Show();
            quit.Click += (_,_) => life.Shutdown();
            window.Closing += (_,e) =>
            {
                if (e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic)
                { e.Cancel = true; window.Hide(); }
            };
            life.Exit += (_,_) =>
            {
                tray.Dispose();
                window.Stop();
                CryptographicOperations.ZeroMemory(key);
            };
            if (Preview != null)
                window.Opened += (_,_) => Dispatcher.UIThread.Post(() =>
                {
                    int status = 0;
                    try { window.RenderChecks(Preview); }
                    catch (Exception ex) { Console.Error.WriteLine(ex); status = 1; }
                    life.Shutdown(status);
                }, DispatcherPriority.Background);
        }
        catch (Exception e)
        {
            if (key != null) CryptographicOperations.ZeroMemory(key);
            if (Preview != null) throw;
            life.MainWindow = new Window
            {
                Title = "Chatterbox for Animates", Width=510, Height=160,
                Content = new TextBlock { Margin=new Thickness(24), TextWrapping=Avalonia.Media.TextWrapping.Wrap,
                    Text="Could not open the protected profile. Check access to your login keychain and restart Chatterbox. Your saved files have been kept. (" + e.GetType().Name + ")" }
            };
        }
        base.OnFrameworkInitializationCompleted();
    }
}
