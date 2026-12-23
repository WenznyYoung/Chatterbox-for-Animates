using static Chatterbox.Program;
using Android.App;
using Android.Content;
using Android.OS;

namespace Chatterbox;

[Service(Name = "io.github.wenznyyoung.chatterbox.RelayService", Exported = false)]
public sealed class RelayService : Service
{
    const int NotificationId = 41;
    const string Channel = "group_relay";
    internal static bool Running { get; private set; }
    internal static Host? Active { get; private set; }
#if EMULATOR_CHECK
    internal static bool Visible;
#endif
    internal static event Action? Changed;
    internal static string Status { get; private set; } = "";
    readonly CancellationTokenSource stop = new();

    public override IBinder? OnBind(Intent? intent) => null;

    Notification Banner()
    {
        var open = PendingIntent.GetActivity(this,0,new Intent(this,typeof(MainActivity)), PendingIntentFlags.Immutable);
        var quit = PendingIntent.GetService(this,1,new Intent(this,typeof(RelayService)).SetAction("stop"), PendingIntentFlags.Immutable);
        return new Notification.Builder(this,Channel)
            .SetSmallIcon(Resource.Drawable.notify)
            .SetContentTitle("Chatterbox")
            .SetContentText(T("Listening to private Telegram groups","正在监听 Telegram 私人群","Telegram の非公開グループを受信中"))
            .SetContentIntent(open)
            .SetOngoing(true)
            .AddAction(new Notification.Action.Builder(null,T("Stop","停止","停止"),quit).Build())
            .Build();
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == "stop") { stop.Cancel(); return StartCommandResult.NotSticky; }
        if (Running) return StartCommandResult.NotSticky;
        if (stop.IsCancellationRequested || Profile.Groups.Count==0) { StopSelf(); return StartCommandResult.NotSticky; }
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        manager.CreateNotificationChannel(new NotificationChannel(Channel,T("Group chat","群聊监听","グループチャット"),NotificationImportance.Low));
        StartForeground(NotificationId,Banner());
        Running = true;
        _ = Listen();
        return StartCommandResult.NotSticky;
    }

    void Report(string value)
    {
        var parts = value.Split('|',2);
        Status = parts[0] switch
        {
            "live" or "sent" or "synced" => T("Listening","监听中","受信中"),
            "checking" => T("Checking members…","正在核验成员…","メンバーを確認中…"),
            "ask" => parts[1]+T(" is typing…"," 正在输入…"," が入力中…"),
            "retry" => T("Reconnecting…","正在重新连接…","再接続中…"),
            "unsafe" => T("Check group members and access","请核对群成员和授权","メンバーと認証を確認してください"),
            "photo" => T("Reading photo…","正在读取图片…","写真を読み込み中…"),
            "photosOff" => T("Photo sharing is off","图片分享已关闭","写真の共有はオフです"),
            "album" => T("Send one photo at a time","请单张发图","写真は1枚ずつ送ってください"),
            "stopped" => T("Round stopped","本轮已停止","今回の返信を停止しました"),
            "end" => "",
            "conflict" => T("Stop the other device first","请先停止另一台设备的监听","他の端末で受信を停止してください"),
            _ when value.Contains("Reauthorize") => T("Renew Companion access","请重新授权角色","コンパニオンを再認証してください"),
            _ when value.Contains("out of credits") => T("Out of Animates credits","Animates 额度不足","Animates のクレジット不足"),
            _ => T("Check connection, members and access","请检查网络、成员和授权","接続、メンバー、認証を確認してください")
        };
#if EMULATOR_CHECK
        var power = (PowerManager)GetSystemService(PowerService)!;
        var locked = ((KeyguardManager)GetSystemService(KeyguardService)!).IsKeyguardLocked;
        if (parts[0]=="error") Android.Util.Log.Error("RelayCheck",value);
        Android.Util.Log.Info("RelayCheck",$"{parts[0]} visible={Visible} interactive={power.IsInteractive} locked={locked} idle={power.IsDeviceIdleMode}");
#endif
        Changed?.Invoke();
    }

    async Task Listen()
    {
        try
        {
            Report("checking");
            var vault = Program.Store;
#if EMULATOR_CHECK
            var companion = new Companion(vault,()=>new Emulator());
#else
            var companion = new Companion(vault);
#endif
            Active = new Host(Profile,Program.Gateway,companion,Report) { Authorized=Ready };
            Active.Changed += _ => Changed?.Invoke();
            await Active.Listen(stop.Token);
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
            Active=null;
            Running=false;
            Changed?.Invoke();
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
