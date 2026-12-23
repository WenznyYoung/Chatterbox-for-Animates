using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;
using Android.Text;
using Color = Android.Graphics.Color;
using Layout = Android.Widget.LinearLayout.LayoutParams;

namespace Chatterbox;

[Activity(Name="io.github.wenznyyoung.chatterbox.preview.MainActivity", MainLauncher=true, Exported=true,
    LaunchMode=LaunchMode.SingleTop, ConfigurationChanges=ConfigChanges.Orientation|ConfigChanges.ScreenSize)]
public sealed class MainActivity : Activity
{
    const string Mint="#8CE2CB", Quiet="#AAC2CB", Ink="#10222C", Orange="#FFBE82";
    LinearLayout body=null!;
    ScrollView scroll=null!;
    TextView state=null!, events=null!;
    CancellationTokenSource? operation;
    Account? account;
    Setup? setup;
    int index;
    string note="";
    string? pending;

    int Dp(int value) => (int)(Resources!.DisplayMetrics!.Density*value+.5f);
    GradientDrawable Shape(string color)
    {
        var shape=new GradientDrawable();
        shape.SetColor(Color.ParseColor(color));
        shape.SetCornerRadius(Dp(14));
        return shape;
    }
    T Add<T>(T v,int space=10) where T:View
    {
        body.AddView(v,new Layout(-1,-2){TopMargin=Dp(space)});
        return v;
    }
    TextView Label(string text,int size=15,string color=Quiet,int gap=10)
    {
        var v=Add(new TextView(this){Text=text,TextSize=size},gap);
        v.SetTextColor(Color.ParseColor(color));
        v.SetLineSpacing(Dp(2),1);
        if(size>=18) v.SetTypeface(Typeface.Default,TypefaceStyle.Bold);
        return v;
    }
    void Button(string label,Action click,string? accent=null)
    {
        var b=Add(new Button(this){Text=label,TextSize=16,Background=Shape(accent??"#223842")});
        b.SetAllCaps(false);
        b.SetMinHeight(Dp(50));
        b.SetTextColor(Color.ParseColor(accent==null?Mint:Ink));
        b.Click+=(_,_)=>click();
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window!.AddFlags(WindowManagerFlags.Secure);
        scroll=new ScrollView(this);
        scroll.SetFitsSystemWindows(true);
        body=new LinearLayout(this){Orientation=Orientation.Vertical};
        body.SetPadding(Dp(22),Dp(16),Dp(22),Dp(40));
        scroll.AddView(body);
        SetContentView(scroll);
#if EMULATOR_CHECK
        Draw();
        Start("chat");
#else
        try { account=Program.Store.Load<Account>("account"); }
        catch { note="无法读取本机授权。请在系统设置清除应用数据，再导入。"; }
        Draw();
#endif
    }

    protected override void OnStart()
    {
        base.OnStart();
        RelayService.Visible=true;
        RelayService.Changed+=Refresh;
        if (operation==null && setup==null) Draw();
    }
    protected override void OnStop()
    {
        RelayService.Visible=false;
        RelayService.Changed-=Refresh;
        base.OnStop();
    }
    protected override void OnDestroy()
    {
        operation?.Cancel();
        base.OnDestroy();
    }

    bool displayedRunning;
    void Refresh()
    {
        if (displayedRunning!=RelayService.Running) { Draw(); return; }
        state.Text="●  "+RelayService.Status;
        events.Text=string.Join("\n",RelayService.Events);
    }

    void Draw()
    {
        body.RemoveAllViews();
        displayedRunning=RelayService.Running;
        Label("CHATTERBOX   /   ANDROID  01",12,Mint);
        Label("锁屏群聊测试",27,"#F3FAFC",6);
        state=Label("●  "+RelayService.Status,16,Mint,16);
        state.Background=Shape("#1A3039");
        state.SetPadding(Dp(16),Dp(14),Dp(16),Dp(14));
        if (note!="") Label(note,15,Orange);
        if (displayedRunning)
        {
            Label("可以切换到 Telegram 或锁屏。为避免重复监听，请保持电脑端暂停。");
            Button("停止监听",()=>StartService(new Intent(this,typeof(RelayService)).SetAction("stop")),Orange);
        }
        else if (operation!=null)
        {
            Button("取消",()=>operation?.Cancel());
        }
        else if (setup!=null)
        {
            Label($"已读取 {setup.Groups.Count} 个群 · {setup.Bots.Count} 个 Bot",18,"#FFFFFF");
            Label("输入原管理 Bot 的 Token 以获取角色 Bot。管理 Token 不保存。");
            var token=Add(new EditText(this){Hint="Manager Bot Token",InputType=InputTypes.ClassText|InputTypes.TextVariationPassword,SaveEnabled=false});
            Button("连接原有 Bot",()=>{
                var draft=setup;
                if(draft==null) return;
                string secret=token.Text!.Trim();
                token.Text="";
                Run("正在核对 Bot…",async ct=>{
                    var imported=await draft.Connect(secret,ct);
                    ct.ThrowIfCancellationRequested();
                    Program.Store.Save("account",imported);
                    account=imported; index=0; setup=null;
                });
            },Mint);
            Button("返回",()=>{setup=null;note="";Draw();});
        }
        else
        {
            if(account is { Groups.Count:>0 })
            {
                var g=account.Groups[index];
                Label($"群 {index+1} / {account.Groups.Count}    ·    {g.Id}",14,Quiet,20);
                Label(string.Join("  ·  ",g.Roles),19,"#FFFFFF",4);
                if(account.Groups.Count>1)
                    Button("切换到下一个群",()=>{index=(index+1)%account.Groups.Count;note="";Draw();});
                Label("先暂停桌面端。测试模式下，只有你发的 /ping 会触发回复，不使用 Animates 额度。");
                Button("开始 /ping 测试",()=>Start("ping"),Mint);
                Label("真实群聊",18,"#FFFFFF",22);
                var active=g.Roles.Except(g.Muted).ToArray();
                bool ready=active.Length>0;
                foreach(var name in active)
                {
                    var ok=Login.CanRefresh(Program.Store,name);
                    ready &= ok;
                    Button((ok?"✓  重新授权   ":"授权   ")+name,()=>Run("请在浏览器批准 "+name+"，然后返回这里。",async ct=>{
                        await new Companion(Program.Store).Call(name,null,ct,replaceLogin:true);
                        if(!Login.CanRefresh(Program.Store,name)) throw new ProbeError("Reauthorize");
                    }));
                }
                Label($"使用 Animates 额度。图片分享{(g.SharePhotos?"开启":"关闭")}。使用默认提示词与 Smart 历史。");
                if(ready) Button("开始群聊",()=>Start("chat"),Orange);
            }
            else
            {
                Label("复用电脑上的私人群",19,"#FFFFFF",24);
                Label("选择从 Windows 导出的 Chatterbox-rooms.json，再填写管理 Bot 的 Token。角色授权在本机完成。");
                Label("不需要重新建群或创建 Bot。请勿分享配置文件。");
            }
            Button(account==null?"选择群配置文件":"重新导入群配置",()=>{
                var picker=new Intent(Intent.ActionOpenDocument);
                picker.AddCategory(Intent.CategoryOpenable);
                picker.SetType("*/*");
                StartActivityForResult(picker,71);
            },account==null?Mint:null);
        }
        Label("本次记录   ·   最新在上",14,Mint,24);
        events=Label(RelayService.Events.Count==0?"收发时间和屏幕状态会显示在这里。":string.Join("\n",RelayService.Events),14);
        scroll.ScrollTo(0,0);
    }

    protected override void OnActivityResult(int requestCode,Result resultCode,Intent? data)
    {
        base.OnActivityResult(requestCode,resultCode,data);
        if(requestCode!=71 || resultCode!=Result.Ok || data?.Data==null) return;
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
        catch { setup=null; note="请选择桌面端导出的群配置文件。"; }
        Draw();
    }

    async void Run(string message,Func<CancellationToken,Task> action)
    {
        if(operation!=null) return;
        using var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(5));
        operation=cancel;
        note=message;
        Draw();
        try { await action(cancel.Token); note=""; }
        catch(System.OperationCanceledException) { note="已取消或超时"; }
        catch(Exception e) { note=e is ProbeError { Message:"Wrong manager" } ? "请使用原管理 Bot 的 Token。" : "连接失败，请检查网络、管理 Token 和授权。"; }
        finally { operation=null; if(!IsDestroyed) Draw(); }
    }

    void Start(string action)
    {
        if(Build.VERSION.SdkInt>=BuildVersionCodes.Tiramisu &&
           CheckSelfPermission("android.permission.POST_NOTIFICATIONS")!=Permission.Granted)
        {
            pending=action;
            RequestPermissions(["android.permission.POST_NOTIFICATIONS"],72);
            return;
        }
        note="";
        StartForegroundService(new Intent(this,typeof(RelayService)).SetAction(action).PutExtra("index",index));
    }

    public override void OnRequestPermissionsResult(int requestCode,string[] permissions,Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode,permissions,grantResults);
        if(requestCode!=72 || pending==null) return;
        var action=pending;pending=null;
        if(grantResults.FirstOrDefault(Permission.Denied)==Permission.Granted) Start(action);
        else { note="请允许通知，以便随时停止监听。"; Draw(); }
    }
}
