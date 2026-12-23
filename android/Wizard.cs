using Android.App;
using Android.Content;
using Android.OS;
using Android.Widget;
using static Chatterbox.Program;

namespace Chatterbox;

public sealed partial class MainActivity
{
    string? proposedName, pendingToken;
    string Checking => T("Checking Telegram…","正在核对 Telegram…","Telegram を確認中…");
    string Companions => T("Companions","角色","コンパニオン");

    void Step(int step,string title)
    {
        var track=Row(18);
        for(int i=1;i<=4;i++)
            track.AddView(new Android.Views.View(this){Background=Shape(i<=step?Mint:Surface,2)},
                new Android.Widget.LinearLayout.LayoutParams(0,Dp(4),1){LeftMargin=i==1?0:Dp(6)});
        Label(title,26,Ink,20);
    }

    void Manager()
    {
        bool update=Profile.Manager!=null;
        Step(1,update?T("Update token","更新 Token","トークンを更新"):
            setup==null?T("Connect a Manager Bot","连接管理 Bot","管理 Bot を接続"):T("Bring your groups","导入已有群聊","グループを引き継ぐ"));
        if(pendingToken!=null)
        {
            Label("@"+proposedName,20,Mint,20);
            Label(T("Use this dedicated bot to create and manage your Companion bots? Keep it out of the group.",
                "确认用这个专用 Bot 创建和管理角色 Bot？管理 Bot 不需要进群。",
                "この専用 Bot でコンパニオンの Bot を管理しますか？管理 Bot はグループに招待しないでください。"));
            Primary(T("Confirm and continue","确认并继续","確認して次へ"),()=>Link(pendingToken!,true));
            back=()=>{ pendingToken=null; Go(Page.Manager); };
            return;
        }
        if(!update && setup==null)
        {
            Label(T("Start a private Telegram group with your Animates Companions. You’ll copy just two things during setup.",
                "和 Animates 角色在 Telegram 私人群里聊天。整个配置只需复制两次。","Animates のコンパニオンと Telegram の非公開グループで話せます。コピーは2回だけです。"));
            Label(T("Send /newbot to @BotFather. Pick a name, then a unique username ending in bot.",
                "向 @BotFather 发送 /newbot，输入显示名，再取一个以 bot 结尾的唯一用户名。","@BotFather に /newbot を送り、表示名と bot で終わる未使用のユーザー名を設定します。"),16,Ink,22);
            Btn(T("Open BotFather  ↗","打开 BotFather  ↗","BotFather を開く  ↗"),()=>Open(new Uri("https://t.me/BotFather?text=%2Fnewbot")));
        }
        else Label(update?"@"+Profile.Manager!.Username:T("Pause desktop first. Use the original Manager Bot token.","请先暂停桌面端，再填入原管理 Bot 的 Token。","PC での受信を停止し、元の管理 Bot のトークンを入力してください。"));
        Label(update||setup!=null?"Manager Bot":T("Copy 1 of 2  ·  Manager Bot token","第 1 次复制  ·  管理 Bot 的 Token","コピー 1/2  ·  管理 Bot のトークン"),14,Mint,24);
        var input=Field("","BotFather Token",180,true);
        Label(T("Stored encrypted on this phone. Never share your token.","仅加密保存在本机，请勿分享 Token。","この端末に暗号化して保存します。共有しないでください。"),14);
        Primary(T("Check token","核对 Token","トークンを確認"),()=>{
            string token=input.Text!.Trim();
            if(token.Length==0){ input.Error=T("Paste your token","请粘贴 Token","トークンを貼り付けてください"); return; }
            input.Text="";
            Link(token,false);
        });
        if(update) back=()=>Go(Page.Account);
        else if(setup!=null) back=()=>{setup=null;Go(Page.Manager);};
        else
        {
            Btn(T("Import desktop groups","导入桌面端群聊","PC からグループを読み込む"),()=>{
                var picker=new Intent(Intent.ActionOpenDocument);
                picker.AddCategory(Intent.CategoryOpenable);
                picker.SetType("*/*");
                StartActivityForResult(picker,71);
            },flat:true);
            Label(T("Unofficial community app · Android Alpha 1","非官方社区应用 · Android Alpha 1","非公式コミュニティアプリ · Android Alpha 1"),12,Quiet);
        }
    }

    void Link(string token,bool confirmed) => Run(Checking,async ct=>{
        pendingToken=null;
        if(setup!=null)
        {
            var imported=await setup.Connect(token,ct);
            ct.ThrowIfCancellationRequested();
            imported.Language=Profile.Language;
            imported.LightMode=Profile.LightMode;
            Store.Save("account",imported);
            Profile=imported;
            setup=null;
            page=Page.Home;
            return;
        }
        try
        {
            bool update=Profile.Manager!=null;
            await Program.Gateway.Setup(token,name=>{
                if(confirmed) return name==proposedName;
                proposedName=name;
                pendingToken=token;
                return false;
            },ct);
            page=update?Page.Account:Page.Pick;
        }
        catch(System.OperationCanceledException) when(pendingToken!=null && !ct.IsCancellationRequested) { }
    });

    protected override void OnActivityResult(int requestCode,Result resultCode,Intent? data)
    {
        base.OnActivityResult(requestCode,resultCode,data);
        if(requestCode!=71 || resultCode!=Result.Ok || data?.Data==null || Profile.Manager!=null) return;
        try
        {
            using var stream=ContentResolver!.OpenInputStream(data.Data)!;
            var buf=new byte[65537];
            int n=stream.ReadAtLeast(buf,buf.Length,false);
            if(n==buf.Length) throw new InvalidDataException();
            setup=JsonSerializer.Deserialize<Setup>(buf.AsSpan(0,n));
            if(setup?.Groups==null || setup.Bots==null) throw new InvalidDataException();
            note="";
        }
        catch { setup=null; note=T("Select your own Chatterbox-rooms.json","请选择自己的 Chatterbox-rooms.json","ご自身の Chatterbox-rooms.json を選択してください"); }
        Draw();
    }

    void Pick()
    {
        Step(2,T("Choose Companions","选择角色","コンパニオンを選択"));
        Label(T("Try two to start. More voices can mean longer conversations and higher credit use.",
            "建议从两位开始。角色越多，对话可能越长，也会消耗更多额度。","まずは2人がおすすめです。人数が多いほど会話が長くなり、消費も増えます。"));
        var next=Primary("",()=>Go(Page.Connect));
        void Update()
        {
            next.Text=T("Continue","继续","次へ")+"  ·  "+selection.Count;
            next.Enabled=selection.Count>0;
            next.Alpha=next.Enabled?1f:.55f;
        }
        foreach(string role in Animates.Roles.Keys)
        {
            string hint=Profile.Bots.TryGetValue(role,out var bot)?"   @"+bot.Username:"";
            Toggle(role+hint,selection.Contains(role),on=>{
                if(on) selection.Add(role); else selection.Remove(role);
                Update();
            });
        }
        Update();
        back=()=>Go(Profile.Groups.Count==0?Page.Account:Page.Home);
    }

    void Connect()
    {
        string? name=selection.FirstOrDefault(n=>!Ready(n) || !Profile.Bots.TryGetValue(n,out var b) || b.Token=="");
        if(name==null) { page=Page.Invite; Invite(); return; }
        Step(3,name+"   ·   "+(selection.IndexOf(name)+1)+" / "+selection.Count);
        Label(string.Join("   ·   ",selection),14,Mint);
        back=()=>Go(Page.Pick);
        if(!Ready(name))
        {
            Label(T("Approve access for this Companion in your browser, then return here. Allow offline access to stay connected.",
                "在浏览器登录 Animates，批准这位角色的访问和离线续期权限，然后返回这里。",
                "ブラウザで Animates にログインし、このコンパニオンとオフラインアクセスを許可してから戻ります。"),16,Ink,24);
            Primary(AuthLabel(name),()=>Authorize(name));
            return;
        }
        Label("✓  "+T("Animates connected","Animates 已授权","Animates に接続済み"),16,Mint,24);
        Label(T("Confirm in Telegram with the same account. Keep the suggested username. This bot will read group messages.",
            "请用同一个 Telegram 账号确认，保留预填的用户名。这个 Bot 将能读取群消息。",
            "同じ Telegram アカウントで確認してください。ユーザー名は変更しないでください。この Bot はグループのメッセージを読み取ります。"));
        bool exists=Profile.Bots.ContainsKey(name);
        if(Profile.Pending.TryGetValue(name,out var pending))
        {
            Label("@"+pending,16,Ink);
            Btn(T("Username taken? Generate another","用户名已被占用？换一个","使用済みの場合は再生成"),()=>{Program.Gateway.Suggest(name,true);Go(Page.Connect);});
        }
        Primary(exists?T("Finish setup","完成配置","設定を完了"):T("Create bot for ","创建 Bot · ","Bot を作成 · ")+name,()=>Run(
            T("Confirm in Telegram and come back","在 Telegram 确认后返回","Telegram で確認して戻ってください"),async ct=>{
                if(exists) await Program.Gateway.Configure(name,ct);
                else await Program.Gateway.Create(name,Open,ct);
            }));
    }

    string AuthLabel(string name) => T("Authorize ","授权 ","認証 · ")+name;
    void Authorize(string name) => Run(T("Return here after approval","授权后请返回这里","許可してから戻ってください"),async ct=>{
#if EMULATOR_CHECK
        await Emulator.Grant(name,ct);
#else
        await new Companion(Store).Call(name,null,ct,replaceLogin:true);
#endif
        if(!Ready(name)) throw new ProbeError("Reauthorize");
    });

    void Invite()
    {
        Step(4,T("Link your private group","绑定私人群","非公開グループを連携"));
        Label(T("Create a private group in Telegram with just you and the bots below. Tap a bot to add it, or search by username. Leave the Manager Bot out.",
            "在 Telegram 新建私人群，只加入你和下方所有 Bot。点名字邀请，或在建群时搜索用户名。请勿加入管理 Bot。",
            "Telegram で自分と下の Bot 全員だけの非公開グループを作ります。タップして招待するか、ユーザー名で検索します。管理 Bot は招待しません。"));
        foreach(string role in selection) InviteBot(role);
        Label(T("Copy 2 of 2  ·  Link command","第 2 次复制  ·  绑定命令","コピー 2/2  ·  連携コマンド"),14,Mint,24);
        Label(T("After everyone joins, copy the command below and send it in that group within 7 minutes.",
            "等所有 Bot 进群后，点击下方按钮复制命令，7 分钟内粘贴到该群并发送。",
            "全員が参加したら下のボタンでコピーして、7分以内にグループに貼り付けて送信してください。"));
        Primary(T("Copy /bind command","复制 /bind 命令","/bind をコピー"),Bind);
        if(Profile.Groups.Count>0)
            Btn(T("Already linked? Return to groups","已绑定的群？返回群聊","連携済みのグループに戻る"),()=>Go(Page.Home));
        back=()=>Go(Page.Pick);
    }

    void InviteBot(string role)
    {
        string username=Profile.Bots[role].Username;
        Btn("+   @"+username+"   ↗",()=>Open(new Uri($"https://t.me/{username}?startgroup=chatterbox")));
    }

    void Bind() => Run(Checking,async ct=>{
        var draft=new Group { Roles=[..selection], Listener=selection[0] };
        var code="/bind "+Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        var host=new Host(Profile,Program.Gateway,new Companion(Store),_=>{});
        await host.Bind(draft,code,()=>{
            ct.ThrowIfCancellationRequested();
            var clipboard=(ClipboardManager)GetSystemService(ClipboardService)!;
            clipboard.PrimaryClip=ClipData.NewPlainText("Chatterbox",code);
            operation!.CancelAfter(TimeSpan.FromMinutes(7));
            note=T("Copied! Paste in your private group and send within 7 minutes.","已复制！请在 7 分钟内粘贴到私人群并发送。","コピーしました。7分以内に非公開グループに貼り付けて送信してください。");
            Draw();
        },ct);
        Save();
        index=Profile.Groups.Count-1;
        selection.Clear();
        page=Page.Home;
    });

    async void Run(string message,Func<CancellationToken,Task> action)
    {
        if(operation!=null || RelayService.Running) return;
        using var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        operation=cancel;
        note=message;
        Draw();
        try { await action(cancel.Token); note=""; }
        catch(System.OperationCanceledException) { note=T("Cancelled or timed out. Try again.","操作取消或超时，可重试。","キャンセルまたはタイムアウトしました。再試行してください。"); }
        catch(Exception e)
        {
            note=e switch
            {
                ProbeError p when p.Message.Contains("429") => p.Message,
                ProbeError p when p.Message.Contains("409") => T("Stop the other device first.","请先暂停另一台设备。","他の端末で受信を停止してください。"),
                ProbeError {Message:"Group already linked"} => T("Already linked. Open Groups.","已绑定，请返回群聊。","連携済みです。グループに戻ってください。"),
                ActivityNotFoundException => T("Install Telegram and a browser.","请安装 Telegram 和浏览器。","Telegram とブラウザをインストールしてください。"),
                _ when page==Page.Manager => T("Check token, dedicated bot and connection.","请检查管理 Bot 的 Token、专用状态和网络。","管理 Bot のトークンと接続を確認してください。"),
                _ when page==Page.Invite => T("Check the private group, selected bots and connection.","请核对私人群、所选 Bot 和网络。","非公開グループ、選択した Bot、接続を確認してください。"),
                _ => T("Check network and approvals. Retry with the same account.","请检查连接和授权，使用同一账号重试。","接続と認証を確認し、同じアカウントで再試行してください。")
            };
        }
        finally { operation=null; Draw(); }
    }
}
