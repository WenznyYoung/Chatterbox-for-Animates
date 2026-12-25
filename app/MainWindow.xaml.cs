using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace Chatterbox;

public partial class MainWindow : Window
{
    readonly Vault vault;
    readonly Account account;
    readonly Gateway gateway;
    readonly LocalAvatars? avatars;
    readonly Companion companion;
    readonly Host host;
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(40) };
    readonly List<string> selected = new();
    CancellationTokenSource? running;
    string currentStatus = "ready";
    string? pairingCode, creatingBot;
    PasswordBox? managerInput;
    Guid? expandedGroup;
    int page;
    int room;
    bool listening, editing, previewMode;
    CancellationTokenSource? refreshing;
    static Brush ColorOf(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
    string T(string en, string zh, string ja) => account.Language switch { 1 => zh, 2 => ja, _ => en };
    bool Ready(string role) => vault.Has(role) && account.Bots.TryGetValue(role, out var bot) && bot.Token.Length > 0;
    void Save() => vault.Save("account", account);
    internal MainWindow(Vault vault, bool preview = false, bool upgradeLogins = false, LocalAvatars? sampleAvatars = null)
    {
        this.vault = vault;
        avatars = preview ? sampleAvatars : new LocalAvatars(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        account = vault.Load<Account>("account") ?? new Account();
        InitializeComponent();
        VersionText.Text = "   v" + Animates.AppVersion;
        ApplyTheme();
        SourceInitialized += (_,_) => ThemeTitleBar();
        MaxHeight = SystemParameters.WorkArea.Height;
        gateway = new(account, http, Save);
        companion = new(vault);
        previewMode = preview;
        host = new(account, gateway, companion, Report) {
            Authorized = Ready,
            FirstBubble = (a,b,c) => State.ToolTip = T($"First bubble · checks {a} ms · Animates {b} ms · delivery {c} ms",
                $"首条气泡 · 准备 {a} 毫秒 · Animates {b} 毫秒 · 发送 {c} 毫秒",
                $"最初の吹き出し · 準備 {a} ms · Animates {b} ms · 送信 {c} ms")
        };
        host.Changed += g =>
        {
            if (page == 2 && account.Groups.ElementAtOrDefault(room) == g) Draw();
        };
        foreach (var name in account.Bots.Keys.Where(Ready)) selected.Add(name);
        room = account.Groups.Count > 0 ? 0 : -1;
        page = account.Groups.Count > 0 ? 2 : account.Manager == null ? 0 : selected.Count > 0 ? 2 : 1;
        Loaded += (_,_) =>
        {
            if (upgradeLogins && PendingLogins() is { Length: > 0 } pending)
            {
                upgradeLogins = false;
                UpgradeLogins(pending);
            }
            else if (page == 2) RefreshSelected();
        };
        if (!preview) SetupTray();
        Lang.Click += (_,_) =>
        {
            account.Language = (account.Language + 1) % 3;
            Save();
            if (menu.Items.Count > 0)
            {
                menu.Items[0].Text = T("Open","显示窗口","表示");
                menu.Items[2].Text = T("Quit","退出程序","終了");
            }
            Draw();
            ShowStatus(currentStatus);
        };
        Closed += (_,_) => { refreshing?.Cancel(); running?.Cancel(); if (!preview) DisposeTray(); http.Dispose(); };
        Draw();
        Idle();
    }

    internal void Preview(int index)
    {
        Logo.Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(trayIcon.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        if (index >= 2)
        {
            SwitchRoom(index == 2 ? -1 : index == 5 ? 1 : 0);
            if (index == 4) { editing = true; Draw(); }
        }
        else Go(index);
    }

    void Idle() => ShowStatus("ready");

    static void Empty(Panel parent) => parent.Children.Clear();
    static StackPanel Row() => new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    static TextBlock Label(string text, double size = 14, string color = Muted, bool bold = false)
    {
        var label = new TextBlock { Text=text, FontSize=size, TextWrapping=TextWrapping.Wrap,
            VerticalAlignment=VerticalAlignment.Center, FontWeight=bold ? FontWeights.SemiBold : FontWeights.Normal };
        label.SetResourceReference(TextBlock.ForegroundProperty,color);
        return label;
    }
    void Add(UIElement value, int top = 12)
    {
        if (value is FrameworkElement element) element.Margin = new Thickness(0,top,0,0);
        Body.Children.Add(value);
    }
    void Heading(string text, string note)
    {
        Add(Label(text,23,TextColor,true),0);
        Add(Label(note),7);
    }
    Button Btn(string text, Action click, bool primary = false)
    {
        var button = new Button { Content = text };
        if (primary)
        {
            button.SetResourceReference(ForegroundProperty,Ink);
            button.SetResourceReference(BackgroundProperty,"Primary");
            button.Padding = new Thickness(19,10,19,10);
        }
        button.Click += (_,_) => { try { click(); } catch (Exception e) { Failure(e); } };
        return button;
    }
    static DockPanel Item(UIElement left, params UIElement[] right)
    {
        var line = new DockPanel();
        var actions = Row();
        foreach (var action in right) actions.Children.Add(action);
        DockPanel.SetDock(actions, Dock.Right);
        line.Children.Add(actions);
        line.Children.Add(left);
        return line;
    }
    void Go(int i)
    {
        refreshing?.Cancel();
        if (currentStatus == "verifying") Idle();
        if (i != 0) ClearManagerInput();
        page = i;
        editing = false;
        Draw();
        Scroll.ScrollToTop();
        if (i == 2) RefreshSelected();
    }
    void SwitchRoom(int index)
    {
        room = index;
        Go(2);
    }
    async void RefreshSelected()
    {
        if (previewMode || running != null || account.Groups.ElementAtOrDefault(room) is not Group g) return;
        refreshing?.Cancel();
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        refreshing = cancel;
        try
        {
            ShowStatus("verifying");
            if (await host.Refresh(g,cancel.Token) && !cancel.IsCancellationRequested)
                Report("synced");
        }
        catch (OperationCanceledException) { if (refreshing == cancel && page == 2 && running == null) Idle(); }
        catch (Exception e) { if (refreshing == cancel && !cancel.IsCancellationRequested) Failure(e); }
        finally { if (refreshing == cancel) refreshing = null; }
    }
    internal void Draw()
    {
        Lang.Content = T("English", "简体中文", "日本語");
        Describe(Lang,T("Switch language","切换语言","言語を切り替える"));
        Describe(Day,T("Light mode","白天模式","ライトモード"));
        Describe(Night,T("Dark mode","夜间模式","ダークモード"));
        Hint.Text = T("Close to tray · Right-click the tray icon to quit", "关闭窗口会缩到托盘，右键托盘图标退出", "閉じるとトレイに格納 · 右クリックで終了");
        var tabs = new[]{T("Manager","管理 Bot","管理 Bot"), T("Companions","角色","コンパニオン"), T("Group chat","群聊","グループチャット")};
        if (running == null)
        {
            Empty(Actions);
            if (page == 2 && room >= 0 && account.Groups.Count > 0)
            {
                var start = Btn(T("Start chat","开始聊天","開始"),()=>Run(host.Listen,true),true);
                var row = Row();
                row.Children.Add(new System.Windows.Shapes.Path { Data=Geometry.Parse("M1 1 L11 7 1 13Z"),
                    Fill=ColorOf("#142432"), Margin=new Thickness(0,0,9,0), VerticalAlignment=VerticalAlignment.Center });
                row.Children.Add(Label((string)start.Content,15,Ink,true));
                System.Windows.Automation.AutomationProperties.SetName(start,(string)start.Content);
                start.Content = row;
                Actions.Children.Add(start);
            }
        }
        else DrawRunningActions();
        Empty(Steps);
        Empty(Body);
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            var b = Btn(tabs[i], () => Go(index));
            b.Style = (Style)Resources["Tab"];
            var color = page == i ? Mint : Muted;
            var row = Row();
            row.Children.Add(Glyph(i switch {
                0 => "M5 6H17Q19 6 19 8V16Q19 18 17 18H5Q3 18 3 16V8Q3 6 5 6Z M11 6V2 M8 11V13 M14 11V13 M1 10V14 M21 10V14",
                1 => "M12 7A3.5 3.5 0 1 1 5 7A3.5 3.5 0 1 1 12 7 M2 19V18C2 11 15 11 15 18V19 M15 4C19 5 19 10 15 11 M17 14Q21 15 20 19",
                _ => "M6 3H16Q20 3 20 7V13Q20 17 16 17H10L5 20V17Q2 16 2 13V7Q2 3 6 3Z M7 8H15 M7 12H12"
            },color));
            row.Children.Add(Label(tabs[i],15,color,true));
            b.Content = row;
            System.Windows.Automation.AutomationProperties.SetName(b,tabs[i]);
            if (page == i) b.SetResourceReference(BorderBrushProperty,Mint);
            b.IsEnabled = i == 0 || (i == 1 && account.Manager != null) || (i == 2 && (account.Bots.Keys.Any(Ready) || account.Groups.Count > 0));
            Steps.Children.Add(b);
        }
        switch (page) { case 0: ManagerPage(); break; case 1: PeoplePage(); break; default: GroupsPage(); break; }
    }
    void ShowStatus(string code)
    {
        currentStatus = code;
        var s = code.Split('|');
        var key = s[0];
        State.SetResourceReference(TextBlock.ForegroundProperty,key is "unsafe" or "error" or "shortlogin" or "photoFailed" ? Gold : Mint);
        bool reauthorize = key == "error" && s.Length > 1 && s[1].StartsWith("Reauthorize ",StringComparison.Ordinal);
        if (reauthorize) s[1] = s[1]["Reauthorize ".Length..];
        State.Text = (key switch
        {
            "updated" => T("Manager token updated","管理 Bot 的 Token 已更新","管理 Bot のトークンを更新しました"),
            "manager" => T("Manager connected","管理 Bot 已连接","管理 Bot 接続済み"),
            "auth" => T("Approve in your browser","请在浏览器中授权","ブラウザーで許可してください"),
            "shortlogin" => T("Temporary login only. Offline access was not granted.","仅临时授权，未获得自动续期权限","一時認証のみ。自動更新は許可されていません"),
            "login" => T("Authorized","授权成功","認証完了"),
            "creating" => T("Confirm the suggested name in Telegram","请在 Telegram 确认预填的用户名","Telegram で候補名を確定してください"),
            "photoFailed" => T("Bot ready. Could not set avatar","Bot 已就绪，头像未能设置","Bot の設定が完了しました。画像は未設定です"),
            "photoAdded" => T("Bot and avatar ready","Bot 和头像已设置","Bot と画像を設定しました"),
            "bot" => T("Companion bot ready","角色 Bot 已就绪","コンパニオンの Bot の準備ができました"),
            "copy" => T("Copy the command below","请复制下方配对指令","下のコマンドをコピーしてください"),
            "bind" => T("Paste the copied command into the private group","配对指令已复制，请在私人群里发送","非公開グループにコピーしたコマンドを送信してください"),
            "bound" => T("Group verified. Start chat below.","群组核验通过，点击开始聊天","確認完了。チャットを開始してください"),
            "ready" or "live" or "sent" or "stopped" or "paused" or "synced" => T("Ready","就绪","準備完了"),
            "verifying" => T("Checking members…","正在核验成员…","メンバーを確認中…"),
            "choose" => T("Choose a Companion","请先选择角色","選択してください"),
            "photosOff" => T("Enable photo sharing in Group chat","请先在群聊页开启「分享图片」","グループチャットで写真の共有をオンにしてください"),
            "photo" => T("Loading photo…","正在读取图片…","写真を読み込んでいます…"),
            "album" => T("Send one photo at a time","请单独发送一张图片","写真は1枚ずつ送信してください"),
            "ask" => T("Typing…","正在输入…","入力中…"),
            "unsafe" => T("Group paused. Check members and restart.","群组已暂停，请核对群成员后重新启动","メンバーを確認して再開してください"),
            "retry" => T("Reconnecting…","正在重新连接…","再接続中…"),
            "error" when reauthorize => T("Pause and update your login under Companions","请暂停监听，到「角色」页更新授权","一時停止して「コンパニオン」で認証を更新してください"),
            "error" when code.Contains("HTTP 429") => T("Telegram rate limit","Telegram 发送频率受限","Telegram の送信制限"),
            "error" => T("Error","出现问题","エラー"),
            _ => T("Checking…","正在检查…","確認中…")
        }) + (s.Length > 1 && key is "error" or "auth" or "creating" or "shortlogin" or "login" or "bot" or "photoFailed" or "photoAdded" or "ask"
            ? "  ·  " + s[1] : "");
    }

    void Report(string code)
    {
        ShowStatus(code);
        var s = code.Split('|');
        var key = s[0];
        if (key == "unsafe" && listening) Draw();
        if (previewMode) return;
        // Diagnostic codes contain no tokens, names, group identifiers, or messages.
        try
        {
            Directory.CreateDirectory(Vault.Home);
            var diagnostic = key == "error" && s.Length > 1 ?
                string.Join(" ", new[]{"getMe","getUpdates","getChat","getChatMember","setMySettings","getManagedBotToken","sendMessage","OAuth","Token","Timeout","401","403","400","404","409","429","HttpRequestException","InvalidOperationException","JsonException","McpException","TaskCanceledException","Private","Reauthorize","credits","limited","no text reply"}.Where(s[1].Contains)) : "";
            File.AppendAllText(Path.Combine(Vault.Home,"events.log"), $"{DateTime.UtcNow:u} {key} {diagnostic}\n");
        }
        catch (IOException) {} catch (UnauthorizedAccessException) {}
    }

    void DrawRunningActions()
    {
        if (running is not { } source) return;
        Empty(Actions);
        var cancel = T("Cancel","取消","キャンセル");
        if (listening)
        {
            cancel = T("Pause","暂停","一時停止");
            Actions.Children.Add(Btn(T("Stop round","停止本轮","返信停止"), () => { host.StopTurns(); Report("stopped"); }));
        }
        else if (pairingCode is string code)
        {
            Hint.Text = code;
            Actions.Children.Add(Btn(T("Copy","复制","コピー"),()=>Clipboard.SetText(code)));
        }
        else if (creatingBot is string name)
        {
            Hint.Text = T("Too many tries? Skip now and resume later. Use Retry only if the username is taken.",
                "提示 Too many tries 时先跳过，稍后继续。仅在用户名被占用时换名。","Too many tries の場合は一旦スキップし、後で再開してください。再生成は名前が使用済みの場合のみです。");
            cancel = T("Skip for now","先跳过","スキップ");
            Actions.Children.Add(Btn(T("Name taken? Retry","重名？换一个","使用済み？再生成"),()=>Program.Open(gateway.Suggest(name,true))));
        }
        Actions.Children.Add(Btn(cancel,source.Cancel,true));
    }

    void Failure(Exception ex) => Report("error|" + Conversation.Safe(ex));
    async void Run(Func<CancellationToken, Task> action, bool listen = false)
    {
        if (running != null) return;
        using var source = new CancellationTokenSource();
        if (!listen) source.CancelAfter(TimeSpan.FromMinutes(7));
        refreshing?.Cancel();
        running = source;
        listening = listen;
        Steps.IsEnabled = false;
        Body.IsEnabled = listen;
        if (listen) Draw();
        else DrawRunningActions();
        Report("checking");
        try { await action(source.Token); }
        catch (OperationCanceledException) { Report("paused"); }
        catch (Exception ex) { Failure(ex); }
        finally
        {
            running = null;
            listening = false;
            Empty(Actions);
            pairingCode = creatingBot = null;
            Steps.IsEnabled = Body.IsEnabled = true;
            Draw();
        }
    }

    void ClearManagerInput()
    {
        managerInput?.Clear();
        managerInput = null;
    }

    void ManagerPage()
    {
        var manager = account.Manager;
        if (manager != null && managerInput == null)
        {
            Heading(T("Manager Bot configured","管理 Bot 已配置","管理 Bot は設定済みです"),
                T("This bot creates and manages your Companion bots. Keep it out of your groups.",
                  "它负责创建和管理角色 Bot，无需加入群聊。",
                  "コンパニオン用の Bot を作成・管理します。グループには追加しないでください。"));
            Add(Label("@"+manager.Username,17,Mint,true),20);
            if (running == null)
                Actions.Children.Add(Btn(T("Companions →","选择角色 →","コンパニオンへ →"),()=>Go(1),true));
            Divider(24);
            Add(Item(Label(T("Use a new token for this same bot if you replaced the old one.",
                "仅在原管理 Bot 的 Token 变更后更新。","同じ管理 Bot のトークンを再発行した場合に更新します。"),13),
                Btn(T("Update token","更新 Token","トークンを更新"),() =>
                {
                    managerInput = new PasswordBox { MaxLength=180 };
                    Draw();
                    managerInput.Focus();
                })),18);
            Add(Item(Label(T("Reset removes local settings and logins. Telegram bots remain.",
                "重置会清除本机配置和授权，保留 Telegram 上的 Bot。",
                "リセットするとこの PC の設定と認証を削除します。Telegram の Bot は残ります。"),13),
                Btn(T("Reset","重置本机","リセット"),Reset)),16);
            return;
        }

        bool updating = manager != null;
        if (updating)
            Heading(T("Update Manager Bot token","更新管理 Bot 的 Token","管理 Bot のトークンを更新"),
                "@"+manager!.Username+"  ·  "+T("Enter the new token for this bot. Your groups and Companions will stay linked.",
                    "请输入这个 Bot 的新 Token。群绑定和角色授权会保留。",
                    "この Bot の新しいトークンを入力してください。グループとコンパニオンの設定は保持されます。"));
        else
        {
            Heading(T("Connect your Manager Bot","连接你的管理 Bot","管理 Bot を接続"),
                T("Your Manager Bot creates a bot for each Companion. Keep the manager out of groups.",
                "只需创建一个专用管理 Bot，角色 Bot 由它创建。管理 Bot 不用拉进群。",
                "管理 Bot がコンパニオンごとに専用の Bot を作成します。管理 Bot はグループに入れないでください。"));
            Add(Item(Label(T("Send /newbot to @BotFather. Pick a display name and a unique username ending in bot.",
                "向 @BotFather 发 /newbot。显示名可重复，用户名要唯一且以 bot 结尾。", "@BotFather に /newbot を送信。表示名は自由です。末尾が bot の未使用のユーザー名を選びます。")),
                Btn("↗  BotFather",()=>Program.Open(new("https://t.me/BotFather")))),25);
        }

        var password = managerInput ??= new PasswordBox { MaxLength=180 };
        string title = updating ? T("New token","新 Token","新しいトークン") : T("Manager token","管理 Bot 的 Token","管理 Bot のトークン");
        Add(Label(title,14,TextColor,true),24);
        System.Windows.Automation.AutomationProperties.SetName(password,title);
        Add(password,7);
        Add(Label(T("Stored with Windows account protection on this PC. Never share it.", "使用当前 Windows 账户加密保存，请勿分享。","この PC の Windows アカウントで暗号化して保存します。共有しないでください。"),13),6);
        var submit = Btn(updating ? T("Save token","保存 Token","保存") : T("Connect manager →","连接管理 Bot →","管理 Bot を接続 →"),() =>
        {
            var token = password.Password.Trim();
            password.Clear();
            Run(async ct =>
            {
                await gateway.Setup(token, name => MessageBox.Show(this,
                    updating ? T("Replace this bot’s saved token?","要替换此管理 Bot 已保存的 Token 吗？","この Bot の保存済みトークンを更新しますか？") :
                    T("Enable management and process pending events on this dedicated bot? Do not use a bot running another service.",
                    "启用管理模式并处理这个专用 Bot 的待处理事件？请勿使用正在运行其他服务的 Bot。",
                    "専用 Bot の管理モードを有効にし、保留中のイベントを処理します。他のサービス用 Bot は使用しないでください。"),
                    "@"+name, MessageBoxButton.OKCancel) == MessageBoxResult.OK, ct);
                ClearManagerInput();
                Report(updating ? "updated" : "manager");
                if (!updating) Go(1);
            });
        },true);
        if (updating)
            Add(Item(Label(""), Btn(T("Cancel","取消","キャンセル"),()=>{ ClearManagerInput(); Idle(); Draw(); }),submit),20);
        else Add(Item(Label(""),submit),20);
    }

    void Reset()
    {
        if (MessageBox.Show(this,T("Remove all saved Chatterbox accounts, groups and authorizations on this PC?","清除本机保存的 Chatterbox 配置、群组及授权？","保存した設定、グループ、認証情報をすべて削除しますか？"),"Chatterbox",MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        ClearManagerInput();
        host.Clear();
        foreach (var name in Animates.Roles.Keys) vault.Forget(name);
        account.Owner = 0; account.Manager = null;
        account.Nicknames.Clear();
        account.Groups.Clear(); account.Pending.Clear(); account.Bots.Clear(); selected.Clear(); room = -1;
        Save(); Go(0); Idle();
    }
}
