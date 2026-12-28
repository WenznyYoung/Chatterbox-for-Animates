using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace Chatterbox;

public partial class MainWindow
{
    const string Mint = "Accent", Gold = "Warning", Muted = "Muted", Ink = "Ink", TextColor = "Text";

    static readonly (string Key, string Dark, string Light)[] Palette =
    {
        ("Canvas",  "#111B25", "#F6F8F8"),
        ("Panel",   "#182632", "#FFFFFF"),
        ("Control", "#263A49", "#E6EDEE"),
        ("Field",   "#0D161F", "#FFFFFF"),
        ("Line",    "#2D404D", "#D7E1E1"),
        ("Outline", "#65808F", "#748989"),
        ("Off",     "#627C8A", "#718284"),
        ("Knob",    "#122932", "#FFFFFF"),
        ("Tint",    "#1E413F", "#D3F0E8"),
        ("Primary", "#FFC288", "#FFB475"),
        (Ink,       "#142432", "#142432"),
        (TextColor, "#F2F7FA", "#172E39"),
        (Muted,     "#ADC1CD", "#50656F"),
        (Mint,      "#92E2CB", "#086957"),
        (Gold,      "#FFBF86", "#994205")
    };

    void ApplyTheme()
    {
        foreach (var (key,dark,light) in Palette)
            Resources[key] = ColorOf(account.LightMode ? light : dark);
        (account.LightMode ? Day : Night).IsChecked = true;
        ThemeTitleBar();
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    void ThemeTitleBar()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindowsVersionAtLeast(10,0,19041)) return;
        int dark = account.LightMode ? 0 : 1;
        DwmSetWindowAttribute(hwnd,20,ref dark,sizeof(int));
    }

    void ModeClick(object sender, RoutedEventArgs e)
    {
        bool light = sender == Day;
        if (account.LightMode == light) return;
        account.LightMode = light;
        try { Save(); }
        catch (Exception ex) { account.LightMode = !light; Failure(ex); }
        ApplyTheme();
    }

    static void Describe(FrameworkElement element, string title)
    {
        element.ToolTip = title;
        AutomationProperties.SetName(element,title);
    }

    static void Tint(Button button)
    {
        button.SetResourceReference(BackgroundProperty,"Tint");
        button.SetResourceReference(ForegroundProperty,Mint);
    }

    static FrameworkElement Glyph(string data, string color)
    {
        var path = new System.Windows.Shapes.Path {
            Data=Geometry.Parse(data), StrokeThickness=1.7, StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round,
            Width=22, Height=22, VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(0,0,10,0)
        };
        path.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,color);
        return path;
    }

    static FrameworkElement WithInitialBadge(string name, FrameworkElement text, bool owner = false)
    {
        string color = owner ? "#A8E6D5" : name switch {
            "Asami" => "#F8BEC2", "Benny" => "#FFCB92", "Mika" => "#C9C3FA",
            "Yuki" => "#A8DAFA", "Ani" => "#F4DF97", "Jareth" => "#B8E1BF",
            "Nixie" => "#DFBDF6", _ => "#FFB7A4"
        };
        var mark = owner ? Glyph("M15 7 A4 4 0 1 1 7 7 A4 4 0 1 1 15 7 M4 19 C4 11 18 11 18 19",Ink)
            : Label(name[..1],15,Ink,true);
        mark.Margin = new Thickness(0);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        var badge = new Border { Width=34, Height=34, CornerRadius=new CornerRadius(17),
            Background=ColorOf(color), Child=mark, Margin=new Thickness(0,0,10,0) };
        var line = new DockPanel { VerticalAlignment=VerticalAlignment.Center };
        line.Children.Add(badge);
        line.Children.Add(text);
        return line;
    }

    void Divider(int space)
    {
        var rule = new Border { Height=1 };
        rule.SetResourceReference(BackgroundProperty,"Line");
        Add(rule,space);
    }
}
