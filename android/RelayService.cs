using Android.App;
using Android.Content;
using Android.OS;

namespace Chatterbox;

[Service(Name = "io.github.wenznyyoung.chatterbox.preview.RelayService", Exported = false)]
public sealed class RelayService : Service
{
    const int NotificationId = 41;
    const string Channel = "group_relay";
    internal static bool Running { get; private set; }
    internal static bool Visible;
    internal static readonly List<string> Events = new();
    internal static event Action? Changed;
    internal static string Status { get; private set; } = "已停止";
    readonly CancellationTokenSource stop = new();
    bool ping;

    public override IBinder? OnBind(Intent? intent) => null;

    Notification Banner()
    {
        var open = PendingIntent.GetActivity(this,0,new Intent(this,typeof(MainActivity)), PendingIntentFlags.Immutable);
        var quit = PendingIntent.GetService(this,1,new Intent(this,typeof(RelayService)).SetAction("stop"), PendingIntentFlags.Immutable);
        return new Notification.Builder(this,Channel)
            .SetSmallIcon(Resource.Drawable.notify)
            .SetContentTitle(ping ? "Chatterbox · /ping" : "Chatterbox · 群聊")
            .SetContentText("正在监听 Telegram 私人群")
            .SetContentIntent(open)
            .SetOngoing(true)
            .AddAction(new Notification.Action.Builder(null,"停止",quit).Build())
            .Build();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == "stop") { stop.Cancel(); return StartCommandResult.NotSticky; }
        if (Running) return StartCommandResult.NotSticky;
        ping = intent?.Action == "ping";
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        manager.CreateNotificationChannel(new NotificationChannel(Channel,"群聊监听",NotificationImportance.Low));
        StartForeground(NotificationId,Banner());
        Running = true;
        _ = Listen(intent?.GetIntExtra("index",0) ?? 0);
        return StartCommandResult.NotSticky;
    }

    void Report(string value)
    {
        var power = (PowerManager)GetSystemService(PowerService)!;
        var locked = ((KeyguardManager)GetSystemService(KeyguardService)!).IsKeyguardLocked;
        var screen = power.IsDeviceIdleMode ? "深睡" : !power.IsInteractive ? "熄屏" : Visible ? "前台" : "后台";
        var parts = value.Split('|',2);
        Status = parts[0] switch
        {
            "live" => ping ? "等待 /ping" : "群聊监听中", "checking" => "核验群成员",
            "ask" => parts[1] + " 正在输入", "sent" => "本轮已发出", "bubble" => "首条已发出",
            "ping" => "收到 /ping", "pong" => "Pong 已发出", "retry" => "网络重连中",
            "unsafe" => "群成员变化，已暂停", "synced" => "已核验群成员", "photo" => "读取图片",
            "photosOff" => "图片分享已关闭", "album" => "请单张发图", "stopped" => "本轮已停止",
            "end" => "监听已停止", "auth" => "请重新授权角色", "conflict" => "其他设备正在监听，请暂停电脑端",
            _ => "请检查网络、群成员或授权"
        };
        Events.Insert(0,$"{DateTime.Now:HH:mm:ss}  {screen}{(locked ? "·锁定" : "")}  {Status}");
        if (Events.Count > 20) Events.RemoveAt(20);
#if EMULATOR_CHECK
        if (parts[0]=="error") Android.Util.Log.Error("RelayCheck",value);
        Android.Util.Log.Info("RelayCheck",$"{parts[0]} visible={Visible} interactive={power.IsInteractive} locked={locked} idle={power.IsDeviceIdleMode}");
#endif
        Changed?.Invoke();
    }

    async Task Listen(int index)
    {
        try
        {
            Report("checking");
            var vault = Program.Store;
#if EMULATOR_CHECK
            var account = Emulator.Create(vault);
            using var testHttp = new HttpClient(new Emulator());
            var companion = new Companion(vault,()=>new Emulator());
            var gateway = new Gateway(account,testHttp,()=>{});
            bool Ready(string role) => true;
#else
            var saved = vault.Load<Account>("account")!;
            var group = saved.Groups[index];
            var account = new Account { Owner=saved.Owner, Groups=[group],
                Bots=group.Roles.ToDictionary(name=>name,name=>saved.Bots[name]) };
            var companion = new Companion(vault);
            var gateway = new Gateway(account,Program.Http,()=>{});
            bool Ready(string role) => ping || group.Muted.Contains(role) || Login.CanRefresh(vault,role);
#endif
            var host = new Host(account,gateway,companion,Report)
            {
                Authorized=Ready, PingOnly=ping, FirstBubble=(_,_,_)=>Report("bubble")
            };
            await host.Listen(stop.Token);
        }
        catch (Exception) when (stop.IsCancellationRequested) { }
        catch (Exception e)
        {
            Report(e is ProbeError && e.Message.Contains("409") ? "conflict" : "error");
#if EMULATOR_CHECK
            Android.Util.Log.Error("RelayCheck",e.GetType().Name);
#endif
        }
        finally
        {
            Running=false;
            if (stop.IsCancellationRequested) Report("end");
            StopForeground(StopForegroundFlags.Remove);
            StopSelf();
        }
    }

    public override void OnDestroy()
    {
        stop.Cancel();
        base.OnDestroy();
    }
}
