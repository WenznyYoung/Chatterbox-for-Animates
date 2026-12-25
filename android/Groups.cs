using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using static Chatterbox.Program;

namespace Chatterbox;

public sealed partial class MainActivity
{
    string StatusText()
    {
        var text=RelayService.Status;
        return "●  "+(text!=""?text:T("Ready","就绪","準備完了"));
    }
    string RoomTitle(Group g) => string.IsNullOrWhiteSpace(g.Title)?"Telegram "+g.Id:g.Title;
    void Home()
    {
        var group=Profile.Groups[index];
        Label(RoomTitle(group),26,Ink,20);
        Label(string.Join("  ·  ",group.Roles.Except(group.Muted)),16,Quiet);
        status=Label(StatusText(),18,Mint,22);
        if(displayedRunning)
        {
            Label(T("Open Telegram and send a message. Leave the notification running. Battery restrictions may delay replies.",
                "切换到 Telegram 发消息即可。请保留常驻通知，省电限制可能导致延迟。",
                "Telegram でメッセージを送信してください。通知を残してください。省電力設定により返信が遅れる場合があります。"));
            foreach(var room in Profile.Groups.Where(r=>RelayService.Active?.Paused(r)==true))
                Label(RoomTitle(room)+T(" · paused"," · 已暂停"," · 一時停止中"),14,Alert);
            Btn(T("Stop this round","停止当前群的本轮回复","今回の返信を停止"),()=>RelayService.Active?.Stop(group));
            Btn(T("Clear temporary history","清空临时上下文","一時履歴を消去"),()=>Confirm(T("Clear this group’s context and stop its round?",
                "清空这个群的临时上下文并停止本轮回复？","このグループの一時履歴を消去して返信を停止しますか？"),()=>RelayService.Active?.ClearHistory(group)));
            Label(T("Stop listening to edit settings.","停止监听后可修改设置。","設定を変更するには受信を停止します。"),14);
            Primary(T("Stop listening","停止监听","受信を停止"),()=>StartService(new Intent(this,typeof(RelayService)).SetAction("stop")));
        }
        else
        {
            Label(T("Keep desktop paused. Messages and enabled photos go to Animates. Each reply can use credits.",
                "请暂停桌面端。消息和开启分享的图片会发给 Animates，角色回复可能消耗额度。",
                "PC の受信を停止してください。メッセージと共有対象の写真は Animates に送られ、返信にはクレジットがかかります。"));
            var missing=Profile.Groups.SelectMany(g=>g.Roles).Distinct().FirstOrDefault(n=>!Ready(n));
            if(missing!=null) Primary(AuthLabel(missing),()=>Authorize(missing));
            else Primary(Profile.Groups.Count==1?T("Start listening","开始监听","受信を開始"):
                    T("Listen to all groups","监听所有群聊","全グループで受信"),Start);
            Btn(T("Group settings","群聊设置","グループ設定"),()=>Go(Page.Room));
            Btn(T("Add a group or Companion","添加群聊或角色","グループやコンパニオンを追加"),()=>{selection.Clear();Go(Page.Pick);});
            Btn(T("Bots and access","Bot 和授权","Bot と認証"),()=>Go(Page.Account),flat:true);
        }
        if(Profile.Groups.Count>1)
        {
            Label(T("Other groups","其他群聊","他のグループ"),18,Ink,20);
            foreach(var other in Profile.Groups.Where(r=>r!=group))
                Btn(RoomTitle(other),()=>{index=Profile.Groups.IndexOf(other);Go(Page.Home);});
        }
    }

    void Start()
    {
        if(RelayService.Running || waitingPermission) return;
        if(OperatingSystem.IsAndroidVersionAtLeast(33) &&
           CheckSelfPermission("android.permission.POST_NOTIFICATIONS")!=Permission.Granted)
        {
            waitingPermission=true;
            RequestPermissions(["android.permission.POST_NOTIFICATIONS"],72);
            return;
        }
        note="";
        StartForegroundService(new Intent(this,typeof(RelayService)).SetAction("chat"));
    }

    public override void OnRequestPermissionsResult(int requestCode,string[] permissions,Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode,permissions,grantResults);
        if(requestCode!=72 || !waitingPermission) return;
        waitingPermission=false;
        if(grantResults.FirstOrDefault(Permission.Denied)==Permission.Granted) Guard(Start);
        else { note=T("Allow notifications in Android settings to show the Stop control.","请在系统设置允许通知，方便随时停止监听。","停止ボタンを表示するため、設定で通知を許可してください。"); Draw(); }
    }

    string nicknameRole="";
    void NicknamePage()
    {
        var role=nicknameRole;
        Label(role,24,Ink,20);
        Label(T("Smart order always recognizes this name. Nicknames apply to all groups on this phone.",
            "智能顺序始终识别原名。昵称对本机所有群聊生效。",
            "スマート順では元の名前も認識します。ニックネームはこの端末の全グループで使えます。"),14);
        var input=Field("",T("One nickname, up to 32 characters","输入一个昵称，最多 32 个字符","ニックネームを1つ入力（32文字まで）"),32);
        var names=Profile.Nicknames.GetValueOrDefault(role)??[];
        void AddName()
        {
            string name=(input.Text??"").Trim().Normalize();
            if(!Account.ValidNickname(name))
                input.Error=T("Include a letter or number. Omit @ and separators.","请包含文字或数字，不要加 @ 或分隔符。","文字か数字を含め、@ や区切り記号は省いてください。");
            else if(Profile.NameOwner(name) is string owner)
                input.Error=T($"Already used by {owner}.",$"{owner} 已使用这个名字。",$"{owner} がすでに使用しています。");
            else
            {
                Profile.SaveNicknames(role,[..names,name],Save);
                Draw();
            }
        }
        Btn(T("+ Add nickname","＋ 添加昵称","＋ ニックネームを追加"),AddName);
        input.ImeOptions=Android.Views.InputMethods.ImeAction.Done;
        input.EditorAction+=(_,e)=>{
            if(e.ActionId==Android.Views.InputMethods.ImeAction.Done) { e.Handled=true; Guard(AddName); }
        };
        foreach(var name in names)
        {
            var row=Row();
            Label(name,16,Ink,0,row);
            Btn("×",()=>{
                Profile.SaveNicknames(role,names.Where(n=>n!=name).ToList(),Save);
                Draw();
            },row).ContentDescription=T("Remove ","移除 ","削除 ")+name;
        }
        back=()=>Go(Page.Account);
    }

    void AccountPage()
    {
        Label("@"+Profile.Manager!.Username,20,Ink,20);
        Btn(T("Update manager token","更新管理 Bot 的 Token","管理トークンを更新"),()=>Go(Page.Manager));
        foreach(var name in Profile.Bots.Keys)
        {
            Label(name,18,Ink,20);
            Btn(T("Nicknames","昵称","ニックネーム"),()=>{nicknameRole=name;Go(Page.Nicknames);});
            InviteBot(name);
            Btn(T("Renew access","重新授权","再認証"),()=>Authorize(name));
            Btn(T("Reconnect bot","重新连接 Bot","Bot を再接続"),()=>Run(Checking,ct=>Program.Gateway.Configure(name,ct)),flat:true);
        }
        Btn(T("Reset this phone","重置本机","端末の設定をリセット"),()=>Confirm(
            T("Forget all local groups and access? Telegram bots will remain.","清除本机所有群配置和授权？Telegram 上的 Bot 将保留。","端末の全設定と認証を消去しますか？Telegram の Bot は残ります。"),()=>{
                foreach(var role in Animates.Roles.Keys) Store.Forget(role);
                Store.Forget("account");
                Profile=new Account { Language=Profile.Language,LightMode=Profile.LightMode };
                selection.Clear();
                index=0;
                Go(Page.Manager);
            }),flat:true);
        back=()=>Go(Profile.Groups.Count==0?Page.Pick:Page.Home);
    }

    void Slider(string title,int min,int max,int value,Action<int> changed)
    {
        var label=Label(title+"   "+value,16,Ink,14);
        var bar=Add(new SeekBar(this){Max=max,Min=min,Progress=value},0);
        bar.SetMinimumHeight(Dp(48));
        bar.ContentDescription=title;
        bar.ProgressChanged+=(_,e)=>{label.Text=title+"   "+e.Progress; changed(e.Progress);};
    }

    void Room(Group group)
    {
        // Work on a draft so Back can discard all changes, including the reply order.
        var draft=JsonSerializer.Deserialize<Group>(JsonSerializer.Serialize(group))!;
        Label(RoomTitle(group),24,Ink,16);
        Label(T("Defaults are recommended. Checked Companions can reply.","推荐保持默认设置。勾选的角色可以回复。","初期設定がおすすめです。チェックしたコンパニオンが返信します。"));
        back=()=>Go(Page.Home);
        Btn(T("Refresh members","刷新成员","メンバーを更新"),()=>Run(Checking,async ct=>{
            var verified=await Program.Gateway.Discover(group,ct);
            group.Roles=verified.Roles;
            group.Muted.IntersectWith(group.Roles);
            group.Listener=verified.Listener;
            group.Title=verified.Title;
            Save();
        }));
        string Hint() => draft.RandomOrder ? T("Names and nicknames go first in the order mentioned. Everyone else replies in random order.",
            "按名字或昵称在消息中出现的先后发言，其他人随机回复。",
            "名前やニックネームが出た順に返信し、残りのメンバーはランダムに続きます。") :
            T("Use ↑ to move someone earlier.","点击 ↑ 将角色前移。","↑ で返信順を繰り上げます。");
        var smart=Toggle(T("Smart order","智能顺序","スマート順"),draft.RandomOrder,on=>draft.RandomOrder=on);
        var hint=Label(Hint(),14,Quiet,0);
        var list=Add(new LinearLayout(this){Orientation=Orientation.Vertical});
        void Roster()
        {
            list.RemoveAllViews();
            foreach(string name in draft.Roles)
            {
                var row=Horizontal();
                list.AddView(row);
                var item=Add(new CheckBox(this){Text=name,TextSize=16,Checked=!draft.Muted.Contains(name)},6,row,0,1);
                item.ButtonTintList=Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.ParseColor(Mint));
                item.SetTextColor(Android.Graphics.Color.ParseColor(Ink));
                item.SetMinHeight(Dp(48));
                item.CheckedChange+=(_,e)=>{if(e.IsChecked) draft.Muted.Remove(name);else draft.Muted.Add(name);};
                int i=draft.Roles.IndexOf(name);
                if(!draft.RandomOrder && i>0) Btn("↑",()=>{
                    (draft.Roles[i-1],draft.Roles[i])=(draft.Roles[i],draft.Roles[i-1]);
                    Roster();
                },row).ContentDescription=T("Move up ","上移 ","上に移動 ")+name;
            }
        }
        smart.CheckedChange+=(_,_)=>{ hint.Text=Hint(); Roster(); };
        Roster();
        Label(T("Your display name","群内称呼","表示名"),16,Ink,16);
        var nick=Field(draft.Nick,"User",60);
        Toggle(T("Share photos with Companions","向角色分享图片","コンパニオンと写真を共有"),draft.SharePhotos,on=>draft.SharePhotos=on);
        Toggle(T("Smart history","智能历史记录","スマート履歴"),draft.Smart,on=>draft.Smart=on);
        Slider(T("Manual history · messages","手动历史条数","手動履歴の件数"),0,200,draft.Count,n=>draft.Count=n);
        Slider(T("Bubbles per reply","每次回复气泡上限","返信の最大吹き出し数"),1,Group.MaxLimit,draft.MaxBubbles,n=>draft.MaxBubbles=n);
        DelayControl(draft);
        Label(T("Custom prompt","自定义提示词","カスタムプロンプト"),18,Ink,22);
        Label("{role}   {user}   {others}   {max}   <next>",14,Mint);
        var prompt=Field(draft.Instructions,"",6000,multi:true);
        Btn(T("Restore default prompt","恢复默认提示词","初期プロンプトに戻す"),()=>prompt.Text=Group.Default);
        Btn(T("Unlink group","解除绑定","連携を解除"),()=>Confirm(T("Unlink this group on this phone?","解除本机上的群绑定？","この端末でグループ連携を解除しますか？"),()=>{
            Profile.Groups.Remove(group);
            Save();
            index=0;
            selection.Clear();
            Go(Profile.Groups.Count==0?Page.Pick:Page.Home);
        }),flat:true);
        Primary(T("Save changes","保存修改","変更を保存"),()=>{
            draft.Nick=string.IsNullOrWhiteSpace(nick.Text)?"User":nick.Text.Trim();
            draft.Instructions=prompt.Text!;
            Profile.Groups[index]=draft;
            Save();
            Go(Page.Home);
        });
    }
}
