using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace Chatterbox;

sealed partial class ChatWindow : Window
{
    readonly Vault vault;
    readonly Account account;
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false });
    readonly Host host;
    readonly Gateway gateway;
    readonly Companion companion;
    readonly HashSet<string> selected = new();
    readonly Bitmap logo;
    readonly StackPanel body = new() { Spacing=14, Margin=new Thickness(28,20,28,26) };
    readonly StackPanel actions = new() { Orientation=Orientation.Horizontal, Spacing=8 };
    readonly TextBlock status = new() { FontWeight=FontWeight.SemiBold, TextWrapping=TextWrapping.Wrap };
    readonly ScrollViewer scroll = new();
    CancellationTokenSource? active;
    Group? current;
    int page;
    bool editing, expanded, updating, listening, resetting, unlinking;
    string token="", state="ready";
    string? pairing, creating, confirm;
    bool Light => account.LightMode;
    string T(string en,string zh,string ja) => account.Language switch {1=>zh,2=>ja,_=>en};
    static IBrush Brush(string hex) => SolidColorBrush.Parse(hex);
    IBrush Ink => Brush(Light ? "#143341":"#ECF6FA");
    IBrush Sub => Brush(Light ? "#476170":"#B2C6D0");
    IBrush Accent => Brush(Light ? "#006E61":"#91E1CE");
    IBrush Surface => Brush(Light ? "#FFFFFF":"#172936");
    IBrush Line => Brush(Light ? "#D9E3E6":"#304958");

    public ChatWindow(Vault storage)
    {
        vault = storage;
        account = vault.Load<Account>("account") ?? new Account();
        gateway = new Gateway(account,http,Save);
        companion = new Companion(vault);
        host = new Host(account,gateway,companion,Report) {
            Authorized = Ready,
            FirstBubble = (a,b,c) => ToolTip.SetTip(status, T($"First bubble · checks {a} ms · Animates {b} ms · delivery {c} ms",
                $"首条气泡 · 准备 {a} 毫秒 · Animates {b} 毫秒 · 发送 {c} 毫秒",
                $"最初の吹き出し · 準備 {a} ms · Animates {b} ms · 送信 {c} ms"))
        };
        host.Changed += g => { if (g==current && page==2) Draw(); };
        foreach (var name in account.Bots.Keys.Where(Ready)) selected.Add(name);
        current = account.Groups.FirstOrDefault();
        page = account.Manager == null ? 0 : selected.Count==0 ? 1 : 2;
        Title="Chatterbox for Animates · "+Animates.AppVersion;
        Width=724; Height=730; MinWidth=615; MinHeight=530;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        using var stream = Program.Logo();
        logo = new Bitmap(stream);
        scroll.Content = body;
        Draw();
    }

    public void Stop()
    {
        active?.Cancel();
        host.StopTurns();
        http.Dispose();
        logo.Dispose();
    }
    bool Ready(string name) => vault.Has(name) && account.Bots.TryGetValue(name,out var bot) && bot.Token.Length>0;
    void Save() => vault.Save("account",account);
    void Changed()
    {
        try { Save(); }
        catch (Exception ex) { Report("error|"+Conversation.Safe(ex)); }
    }

    TextBlock Label(string s,double size=14,IBrush? color=null,bool bold=false) => new()
    {
        Text=s, FontSize=size, Foreground=color ?? Ink, TextWrapping=TextWrapping.Wrap,
        FontWeight=bold ? FontWeight.SemiBold : FontWeight.Normal, VerticalAlignment=VerticalAlignment.Center
    };
    Button Btn(string label,Action action,bool primary=false,bool enabled=true)
    {
        var b=new Button {Content=label.Contains('_') ? Label(label,14,Ink,true) : label,FontSize=14,FontWeight=FontWeight.SemiBold,
            Background=primary ? Brush("#FFB777"):Brush(Light?"#E6EEEF":"#29404F"),
            Foreground=primary ? Brush("#182C36"):Ink, BorderThickness=new Thickness(0),
            Padding=new Thickness(14,9),CornerRadius=new CornerRadius(8),IsEnabled=enabled,
            HorizontalContentAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        b.Click += (_,_) => {try { action(); } catch(Exception ex){Report("error|"+Conversation.Safe(ex));}};
        return b;
    }
    static StackPanel Row(params Control[] controls)
    {
        var p = new StackPanel { Orientation=Orientation.Horizontal, Spacing=9, VerticalAlignment=VerticalAlignment.Center };
        foreach(var c in controls) p.Children.Add(c);
        return p;
    }
    static DockPanel Pair(Control left,params Control[] right)
    {
        var panel = new DockPanel();
        var buttons=Row(right);
        buttons.Margin=new Thickness(10,0,0,0);
        DockPanel.SetDock(buttons,Dock.Right);
        panel.Children.Add(buttons);
        panel.Children.Add(left);
        return panel;
    }
    void Add(Control item) => body.Children.Add(item);
    void Heading(string title,string description)
    {
        Add(Label(title,23,Ink,true));
        Add(Label(description,14,Sub));
    }
    void Rule() => Add(new Border { Height=1, Background=Line });
    void Go(int n)
    {
        if(active!=null && (!listening || n!=2)) return;
        page=n;
        editing=expanded=updating=resetting=unlinking=false;
        token=""; confirm=null;
        if(active==null) state="ready";
        Draw();
        scroll.ScrollToHome();
    }

    void Draw()
    {
        RequestedThemeVariant = Light ? ThemeVariant.Light : ThemeVariant.Dark;
        Background=Brush(Light?"#F5F8F8":"#101E29");
        // Reuse the scroll view and action bar without reparenting live controls.
        if (Content is DockPanel previous)
        {
            previous.Children.Remove(scroll);
            previous.Children.Remove(bottom);
            actions.Children.Clear();
        }
        var title=Row(new Image {Source=logo,Width=38,Height=38},
            new StackPanel { Children={Label("Chatterbox",21,Ink,true),Label("for Animates · "+Animates.AppVersion,12,Sub)} });
        var header = new StackPanel { Spacing=15 };
        header.Children.Add(Pair(title,Btn(T(Light?"Dark":"Light",Light?"夜间":"白天",Light?"ダーク":"ライト"),()=>{
                account.LightMode=!Light; Changed(); Draw();
            }),Btn(T("English","简体中文","日本語"),()=>{
                account.Language=(account.Language+1)%3; Changed(); Draw();
            })));
        var tabs=new Grid {ColumnDefinitions=new ColumnDefinitions("*,*,*"),ColumnSpacing=9};
        var labels=new[]{ T("Manager","管理 Bot","管理 Bot"), T("Companions","角色","コンパニオン"), T("Group chat","群聊","グループチャット") };
        for(int i=0;i<3;i++)
        {
            int n=i;
            var b=Btn(labels[i],()=>Go(n),false,active==null && (i==0 || (i==1 ? account.Manager!=null : account.Bots.Keys.Any(Ready))));
            b.HorizontalAlignment=HorizontalAlignment.Stretch;
            if(page==i){b.Background=Brush(Light?"#D7F0EA":"#214640"); b.Foreground=Accent;}
            Grid.SetColumn(b,n); tabs.Children.Add(b);
        }
        header.Children.Add(tabs);
        var top=new Border {Background=Surface,Child=header,Padding=new Thickness(26,17,26,13),
            BorderBrush=Line, BorderThickness=new Thickness(0,0,0,1)};
        body.Children.Clear();
        body.IsEnabled = active==null || listening;
        if(page==0) Manager(); else if(page==1) People(); else Groups();
        Footer();
        var layout=new DockPanel { Background=Background };
        DockPanel.SetDock(top,Dock.Top);
        layout.Children.Add(top);
        layout.Children.Add(bottom);
        layout.Children.Add(scroll);
        Content=layout;
    }

    readonly Border bottom=new();
    void Footer()
    {
        if (bottom.Child is DockPanel panel) panel.Children.Clear();
        bottom.Child=null;
        actions.Children.Clear();
        if(active!=null)
        {
            if(listening) actions.Children.Add(Btn(T("Stop round","停止本轮","返信停止"),()=>{host.StopTurns();Report("stopped");}));
            if(creating is string name) actions.Children.Add(Btn(T("Name taken?","重名？换一个","名前を変更"),()=>Program.Open(gateway.Suggest(name,true))));
            if(pairing is string code) actions.Children.Add(Btn(T("Copy again","重新复制","再コピー"),()=>Copy(code)));
            actions.Children.Add(Btn(listening ? T("Pause","暂停","一時停止") : T("Cancel","取消","キャンセル"),()=>active?.Cancel(),true));
        }
        else if(page==0 && account.Manager!=null && !updating && !resetting)
            actions.Children.Add(Btn(T("Companions →","选择角色 →","コンパニオンへ →"),()=>Go(1),true));
        else if(page==1)
            actions.Children.Add(Btn(T("Group chat →","前往群聊 →","グループチャットへ →"),()=>Go(2),true,account.Bots.Keys.Any(Ready)));
        else if(page==2 && current!=null)
            actions.Children.Add(Btn(T("▶  Start chat","▶  开始聊天","▶  開始"),()=>Run(host.Listen,true),true));
        var content = new DockPanel();
        DockPanel.SetDock(actions,Dock.Right);
        actions.Margin=new Thickness(8,0,0,0);
        content.Children.Add(actions); content.Children.Add(status);
        bottom.Child=content;
        bottom.Padding=new Thickness(26,14); bottom.BorderThickness=new Thickness(0,1,0,0);
        bottom.BorderBrush=Line; bottom.Background=Surface;
        DockPanel.SetDock(bottom,Dock.Bottom);
        Report(state);
    }
    void Report(string value)
    {
        state=value;
        var s=value.Split('|',2);
        status.Foreground=s[0] is "error" or "unsafe" ? Brush(Light?"#9E4222":"#FFBF81") : Accent;
        status.Text="●  "+(s[0] switch {
            "error"=>T("Check connection","请检查连接","接続を確認"),
            "auth"=>T("Approve in your browser","请在浏览器授权","ブラウザーで許可"),
            "creating"=>T("Confirm in Telegram","在 Telegram 确认创建","Telegram で確定"),
            "bind"=>T("Send the copied command in your group","请在群里发送复制的指令","グループにコマンドを送信"),
            "copy"=>T("Copy this command","请手动复制","コピーしてください"),
            "unsafe"=>T("Group paused. Check members.","群组已暂停，请核对成员","停止中。メンバーを確認"),
            "photosOff" => T("Enable photo sharing in Group chat","请先在群聊页开启「分享图片」","グループチャットで写真の共有をオンにしてください"),
            "photo" => T("Loading photo…","正在读取图片…","写真を読み込んでいます…"),
            "album" => T("Send one photo at a time","请单独发送一张图片","写真は1枚ずつ送信してください"),
            "ask" => T("Typing…","正在输入…","入力中…"),
            "retry"=>T("Reconnecting…","正在重连…","再接続中…"),
            "checking"=>T("Checking…","正在检查…","確認中…"),
            "authorize"=>T("Allow offline access to renew your login.","请授权离线访问以自动续期","自動更新にはオフラインアクセスが必要です"),
            _=>T("Ready","就绪","準備完了")
        })+(s.Length==2?"  ·  "+s[1]:"");
    }

    async void Copy(string text)
    {
        try
        {
            if(Clipboard==null) throw new InvalidOperationException();
            await Clipboard.SetTextAsync(text);
            if(pairing==text) Report("bind");
        }
        catch { if(pairing==text) Report("copy|"+text); else Report("error|Clipboard"); }
    }
    async void Run(Func<CancellationToken,Task> job,bool listen=false)
    {
        if(active!=null) return;
        using var source=new CancellationTokenSource();
        if(!listen) source.CancelAfter(TimeSpan.FromMinutes(7));
        active=source;
        listening=listen;
        state="checking";
        Draw();
        try
        {
            await job(source.Token);
            if(state=="checking") state="ready";
        }
        catch(OperationCanceledException) when(source.IsCancellationRequested){state="ready";}
        catch(OperationCanceledException){state=confirm!=null?"ready":"error|Timeout";}
        catch(Exception ex){state="error|"+Conversation.Safe(ex);}
        finally
        {
            active=null;
            listening=false;
            creating=pairing=null;
            Draw();
        }
    }
}
