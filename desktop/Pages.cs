using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Chatterbox;

sealed partial class ChatWindow
{
    void Manager()
    {
        if(resetting)
        {
            Heading(T("Reset this Mac?","重置这台 Mac？","この Mac をリセットしますか？"),
                T("This removes local logins and groups. Telegram bots stay intact.","清除本机授权与群配置。保留 Telegram 上的 Bot。","この Mac の設定と認証を消去します。Telegram の Bot は残ります。"));
            Add(Row(Btn(T("Cancel","取消","キャンセル"),()=>Go(0)),Btn(T("Reset locally","重置本机","リセット"),()=>{
                host.Clear();
                foreach(string name in Animates.Roles.Keys) vault.Forget(name);
                editingRole=null; account.Nicknames.Clear(); account.Bots.Clear(); account.Pending.Clear(); selected.Clear(); account.Groups.Clear();
                current=null; account.Owner=0; account.Manager=null; Save(); Go(0);
            },true)));
            return;
        }
        if(account.Manager is Bot manager && !updating)
        {
            Heading(T("Manager Bot connected","管理 Bot 已连接","管理 Bot 接続済み"),
                T("This bot creates Companion bots. Keep it out of the group.","它负责创建角色 Bot，无需加入群聊。","コンパニオン用 Bot を作成します。グループには追加しません。"));
            Add(Pair(Label("@"+manager.Username,17,Accent,true), Btn(T("Update token","更新 Token","トークンを更新"),()=>{updating=true; Draw();})));
            Rule();
            Add(Pair(Label(T("Remove this Mac’s local profile.","清除本机配置。","この Mac の設定を消去します。"),14,Sub),
                Btn(T("Reset…","重置本机…","リセット…"),()=>{resetting=true;Draw();})));
            return;
        }
        Heading(T("Connect your Manager Bot","连接你的管理 Bot","管理 Bot を接続"),
            T("Use a dedicated Telegram bot. It stays outside the group.","请使用一个专用管理 Bot，不要把它拉入群聊。","専用の管理 Bot を使います。グループには追加しません。"));
        if(confirm!=null)
        {
            Add(Label("@"+confirm,18,Accent,true));
            Add(Label(T("Enable management and process pending events for this bot?","确认启用管理模式并处理这个 Bot 的待处理事件？","管理モードを有効にし、保留中のイベントを処理しますか？")));
            Add(Row(Btn(T("Cancel","取消","キャンセル"),()=>Go(0)),Btn(T("Confirm","确认","確定"),Connect,true)));
            return;
        }
        if(!updating) Add(Pair(Label(T("Send /newbot to @BotFather. Choose a unique username ending in bot.","向 @BotFather 发 /newbot，选择唯一且以 bot 结尾的用户名。","@BotFather に /newbot を送信し、末尾が bot のユーザー名を選びます。"),14,Sub),
            Btn("BotFather",()=>Program.Open(new Uri("https://t.me/BotFather")))));
        Add(Label(T("Manager token","管理 Bot 的 Token","管理 Bot のトークン"),14,Ink,true));
        var field=new TextBox {Text=token,PasswordChar='●',MaxLength=180};
        field.TextChanged+=(_,_)=>{if(field.IsAttachedToVisualTree()) token=field.Text??"";};
        Add(field);
        Add(Label(T("Protected by your Mac login keychain. Never share your token.","由 Mac 登录钥匙串保护，请勿分享 Token。","ログインキーチェーンで保護されます。トークンは共有しないでください。"),13,Sub));
        var connect=Btn(T("Connect manager →","连接管理 Bot →","管理 Bot を接続 →"),()=>{token=field.Text?.Trim()??""; Connect();},true);
        Add(updating ? Row(Btn(T("Cancel","取消","キャンセル"),()=>Go(0)),connect) : Pair(Label(""),connect));
    }

    void Connect() => Run(async ct=>
    {
        string? accepted=confirm;
        confirm=null;
        await gateway.Setup(token,name=>{
            if(name==accepted) return true;
            confirm=name;
            return false;
        },ct);
        token=""; updating=false; page=1;
    });

    string? editingRole;
    void NicknameEditor(string role)
    {
        Add(Label(T("The original name always works. Nicknames apply to Smart order in every group on this Mac.",
            "原名始终有效，昵称用于这台 Mac 上所有群聊的智能顺序。",
            "元の名前も使えます。ニックネームはこの Mac の全グループでスマート順に反映されます。"),13,Sub));
        var names=account.Nicknames.GetValueOrDefault(role)??[];
        var chips=new WrapPanel();
        chips.Children.Add(Label(role,14,Accent,true));
        foreach(var name in names)
        {
            var chip=Btn(name+"  ×",()=>{
                account.SaveNicknames(role,names.Where(n=>n!=name).ToList(),Save);
                Draw();
            });
            chip.Margin=new Thickness(8,2,0,2);
            ToolTip.SetTip(chip,T("Remove nickname","移除昵称","ニックネームを削除"));
            chips.Children.Add(chip);
        }
        Add(chips);
        var input=new TextBox {MaxLength=32,PlaceholderText=T("One nickname, up to 32 characters","一个昵称，最多 32 个字符","ニックネームを1つ入力（32文字まで）")};
        var error=Label("",13,Sub);
        error.IsVisible=false;
        void Submit()
        {
            var name=(input.Text??"").Trim().Normalize();
            if(!Account.ValidNickname(name))
                error.Text=T("Include a letter or number. Omit @ and separators.","请包含文字或数字，不要加 @ 或分隔符。","文字か数字を含め、@ や区切り記号は省いてください。");
            else if(account.NameOwner(name) is string owner)
                error.Text=T($"Already used by {owner}.",$"{owner} 已使用这个名字。",$"{owner} がすでに使用しています。");
            else
            {
                account.SaveNicknames(role,[..names,name],Save);
                Draw();
                return;
            }
            error.IsVisible=true;
            input.Focus();
        }
        void CloseEditor() { editingRole=null; Draw(); }
        var add=Btn(T("+ Add","＋ 添加","＋ 追加"),Submit,true);
        input.KeyDown+=(_,e)=>{
            if(e.Key==Avalonia.Input.Key.Escape) { e.Handled=true; CloseEditor(); }
            if(e.Key==Avalonia.Input.Key.Enter)
            {
                e.Handled=true;
                add.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            }
        };
        Add(Pair(input,add,Btn(T("Done","完成","完了"),CloseEditor)));
        Add(error);
        Rule();
    }

    void People()
    {
        Heading(T("Choose your Companions","选择群聊角色","コンパニオンを選ぶ"),
            T("Start with two. Authorize each Companion, then create their bot using the same Telegram account.",
            "建议先选两位。逐个授权，再用同一个 Telegram 账号确认预填的 Bot 用户名。",
            "まずは 2 人から。認証後、同じ Telegram アカウントで Bot の作成を確定してください。"));
        foreach(string name in Animates.Roles.Keys)
        {
            bool signed=vault.Has(name), ready=Ready(name);
            var bot=account.Bots.GetValueOrDefault(name);
            var identity=new StackPanel();
            identity.Children.Add(Label(name,16,Ink,true));
            if(bot!=null) identity.Children.Add(Label("@"+bot.Username,12,Accent));
            var auth=Btn(signed? T("Reconnect","重新授权","再認証"):T("Authorize","授权","認証"),()=>Run(async ct=>{
                Report("auth|"+name);
                await companion.Call(name,null,ct,replaceLogin:true);
                Report(Login.CanRefresh(vault,name)?"ready":"authorize");
            }),!signed);
            var create=Btn(bot!=null ? T("Check bot","检查 Bot","Bot 確認") : account.Pending.ContainsKey(name)
                ? T("Resume","继续创建","再開"):T("Create bot","创建 Bot","Bot 作成"),()=>Run(async ct=>{
                    if(bot!=null) await gateway.Configure(name,ct);
                    else await gateway.Create(name,uri=>{creating=name;state="creating|"+name;Footer();Program.Open(uri);},ct);
                    selected.Add(name); Report("ready");
                }),signed && !ready,signed);
            auth.MinWidth=create.MinWidth=118;
            var edit=Btn(T("Nicknames","昵称","ニックネーム"),()=>{
                editingRole=editingRole==name?null:name;
                Draw();
            });
            Add(Pair(identity,edit,auth,create));
            if(editingRole==name) NicknameEditor(name);
        }
        if(creating!=null) Add(Label(T("Too many tries? Cancel and resume later.","次数受限时可取消，稍后继续。","回数制限の場合は後で再開してください。"),13,Sub));
    }

    void Groups()
    {
        if(account.Groups.Count>0)
        {
            var rooms = new WrapPanel();
            foreach(var g in account.Groups)
            {
                var b=Btn(g.Title,()=>{current=g;Go(2);},current==g);
                b.Margin=new Thickness(0,0,7,5);
                rooms.Children.Add(b);
            }
            rooms.Children.Add(Btn(T("+ Link group","＋ 绑定新群","＋ 登録"),()=>{current=null;Go(2);},false,active==null));
            Add(rooms);
        }
        if(current==null){ Link(); return; }
        var group=current;
        Add(Pair(Label(T("Members","群成员","メンバー")+"  ·  "+(group.Roles.Count+1),20,Ink,true),
            Btn(T("Refresh","刷新","更新"),()=>Run(async ct=>{state=await host.Refresh(group,ct)?"ready":"unsafe";}),false,active==null),
            Btn(editing?T("Done","完成","完了"):T("Edit members","编辑成员","メンバー編集"),()=>{editing=!editing;unlinking=false;Draw();})));
        if(host.Paused(group)) Add(Label(T("Paused. Verify the group owner and every bot.","已暂停，请核对群主和所有 Bot。","停止中。所有者と Bot を確認してください。"),14,Accent,true));
        if(editing){ Members(group);return; }
        Add(Label(group.Nick+"    ·    "+string.Join("    ·    ",group.Roles.Select(n=>group.Muted.Contains(n)?n+" (−)":n)),16,Accent,true));
        Rule();
        Toggle(T("Smart order","智能顺序","スマート順"),group.RandomOrder,b=>{group.RandomOrder=b;Changed();Draw();});
        if(group.RandomOrder) Add(Label(T("Names and nicknames go first in the order mentioned. Everyone else replies in random order.",
            "按名字或昵称在消息中出现的先后发言，其他人随机回复。",
            "名前やニックネームが出た順に返信し、残りのメンバーはランダムに続きます。"),13,Sub));
        else
        {
            Add(Label(T("Click a name to move it one place earlier.","点击名字让它前移一位。","名前をクリックして順番を前に移動します。"),13,Sub));
            var order=new WrapPanel();
            foreach(var role in group.Roles)
            {
                var b=Btn(role,()=>{
                    int pos=group.Roles.IndexOf(role);
                    if(pos>0){group.Roles.RemoveAt(pos);group.Roles.Insert(pos-1,role);Changed();Draw();}
                });
                b.Margin=new Thickness(0,0,6,4);order.Children.Add(b);
            }
            Add(order);
        }
        Rule();
        Toggle(T("Smart history","智能历史","スマート履歴"),group.Smart,b=>{group.Smart=b;Changed();Draw();});
        if(!group.Smart)
        {
            SliderSetting(T("Recent messages","历史消息条数","履歴の件数"),0,200,group.Count,1,x=>group.Count=(int)x);
            Add(Label(T("Zero omits history for this request. Clear context before re-enabling to avoid sharing earlier messages.",
                "0 条仅省略本次历史。重新开启前可清空上下文，避免补发旧消息。","0 件は今回の履歴を省略します。再開前に履歴をクリアすると以前の発言を共有せずに済みます。"),13,Sub));
        }
        Rule();
        Toggle(T("Share photos","分享图片","写真の共有"), group.SharePhotos, enabled=>{
            group.SharePhotos=enabled;
            if (!enabled) host.Stop(group);
            Changed();
            Report("ready");
        });
        Add(Label(T("Send photos to Animates for each responding Companion.","将图片发给 Animates，供本轮回复的角色查看。","返信するコンパニオンごとに写真を Animates に送信します。"),13,Sub));
        Rule();
        Add(Pair(Label(T("Reply settings","回复设置","返信設定"),16,Ink,true),
            Btn(T(expanded?"Close":"Customize",expanded?"收起":"自定义",expanded?"閉じる":"カスタマイズ"),()=>{expanded=!expanded;Draw();})));
        if(expanded) Settings(group);
        else Add(Label(T($"Up to {group.MaxBubbles} bubbles",$"最多 {group.MaxBubbles} 条",$"最大 {group.MaxBubbles} 通")+
            $"   ·   {group.MinDelayMs/1000.0:0.0}–{group.MaxDelayMs/1000.0:0.0} s",14,Sub));
        Rule();
        Add(Label(T("Start all verified groups. Each reply may use credits. Mention one bot to select it, or send /stop to interrupt.",
            "监听所有已核验群，角色回复会消耗额度。@ 角色可点名，/stop 停止本轮。",
            "確認済みの全グループで受信します。返信にはクレジットを使います。@名前で指定、/stop で中断。"),13,Sub));
    }

    void Link()
    {
        Heading(T("Link a private group","绑定私人群","非公開グループを登録"),
            T("Create a private Telegram group with just you as owner and the selected bots. Never invite other people. Check the exact usernames.",
            "在 Telegram 创建由你担任群主的私人群，只加入所选角色 Bot。请核对用户名，不要邀请其他真人。",
            "自分が所有する非公開グループを作成し、選択した Bot だけを追加してください。ほかの人は招待しないでください。"));
        foreach(var n in account.Bots.Keys.Where(Ready))
        {
            var check=new CheckBox{Content=n,IsChecked=selected.Contains(n)};
            check.IsCheckedChanged+=(_,_)=>{if(check.IsChecked==true) selected.Add(n);else selected.Remove(n);};
            var handle=account.Bots[n].Username;
            Add(Pair(check,Btn("@"+handle,()=>Copy("@"+handle)),Invite(handle)));
        }
        Rule();
        Add(Label(T("When everyone is in, copy the command and send it in your group within seven minutes.",
            "成员到齐后复制指令，7 分钟内在群里发送。","全員が揃ったらコマンドをコピーして 7 分以内にグループへ送信してください。"),14,Sub));
        Add(Pair(Label(""),Btn(T("Copy pairing command","复制指令并等待配对","ペアリングを開始"),()=>{
            var names=selected.Where(Ready).ToList();
            if(names.Count==0){Report("error|"+T("Select a Companion","请选择角色","選択してください"));return;}
            Run(async ct=>{
                var draft=new Group {Roles=names,Listener=names[0]};
                string code="/bind "+Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
                await host.Bind(draft,code,()=>{pairing=code;Footer();Copy(code);},ct);
                current=draft; Save(); Report("ready");
            });
        },true)));
    }
    Button Invite(string handle) => Btn(T("Invite","邀请入群","招待"),()=>Program.Open(new Uri($"https://t.me/{handle}?startgroup=chatterbox")));

    void Members(Group g)
    {
        var nick=new TextBox{Text=g.Nick,MaxLength=32,Width=210};
        nick.TextChanged+=(_,_)=>{if(!string.IsNullOrWhiteSpace(nick.Text)){g.Nick=nick.Text.Trim();Changed();}};
        Add(Pair(Label(T("Your name","你的称呼","あなたの名前")),nick));
        foreach (string role in g.Roles)
            Toggle(role,!g.Muted.Contains(role),enabled=>{if(enabled) g.Muted.Remove(role); else g.Muted.Add(role); Changed();});
        foreach (string role in account.Bots.Keys.Where(Ready).Except(g.Roles))
            Add(Pair(Label(role),Invite(account.Bots[role].Username)));
        Add(Label(T("Remove bots in Telegram. Turning one off here only silences it.","移出成员请在 Telegram 操作，这里的开关只控制发言。","退出は Telegram で操作します。ここでは返信だけを切り替えます。"),13,Sub));
        Rule();
        Add(Btn(T("Clear local context","清空本群临时上下文","ローカル履歴をクリア"),()=>{host.ClearHistory(g);Report("ready");}));
        if(!listening) Add(Btn(T("Unlink group…","解绑群聊…","登録解除…"),()=>{
            if(unlinking){host.Forget(g);account.Groups.Remove(g);current=account.Groups.FirstOrDefault();Save();Go(2);}
            else {unlinking=true;Draw();}
        }));
        if(unlinking) Add(Label(T("Click Unlink group again to confirm.","再次点击解绑群聊以确认。","もう一度押すと登録を解除します。"),14,Accent));
    }
    void Toggle(string text,bool value,Action<bool> change)
    {
        var toggle=new ToggleSwitch { IsChecked=value, OnContent="", OffContent="" };
        Avalonia.Automation.AutomationProperties.SetName(toggle,text);
        toggle.IsCheckedChanged+=(_,_)=>change(toggle.IsChecked==true);
        Add(Pair(Label(text,16,Ink,true),toggle));
    }
    Slider SliderSetting(string title,double min,double max,double start,double step,Action<double> change)
    {
        var label=Label(start.ToString("0.##"),14,Accent,true);
        label.Width=38; label.TextAlignment=TextAlignment.Right;
        var slider=new Slider {Minimum=min,Maximum=max,Value=start,TickFrequency=step,IsSnapToTickEnabled=true,Width=280};
        Avalonia.Automation.AutomationProperties.SetName(slider,title);
        slider.ValueChanged+=(_,_)=>{label.Text=slider.Value.ToString("0.##");change(slider.Value);Changed();};
        Add(Pair(Label(title),slider,label));
        return slider;
    }
    void Settings(Group g)
    {
        SliderSetting(T("Bubble limit","气泡上限","吹き出しの上限"),1,20,g.MaxBubbles,1,x=>g.MaxBubbles=(int)x);
        var low = SliderSetting(T("Minimum delay (s)","最短间隔（秒）","最短間隔（秒）"),0,2,g.MinDelayMs/1000.0,0.1,x=>g.MinDelayMs=(int)Math.Round(x*1000));
        var high = SliderSetting(T("Maximum delay (s)","最长间隔（秒）","最長間隔（秒）"),0,2,g.MaxDelayMs/1000.0,0.1,x=>g.MaxDelayMs=(int)Math.Round(x*1000));
        low.ValueChanged+=(_,_)=>{if(low.Value>high.Value) high.Value=low.Value;};
        high.ValueChanged+=(_,_)=>{if(high.Value<low.Value) low.Value=high.Value;};
        var text=new TextBox{Text=g.Instructions,AcceptsReturn=true,Height=160,MaxLength=3500,TextWrapping=TextWrapping.Wrap};
        text.TextChanged+=(_,_)=>{g.Instructions=text.Text??"";Changed();};
        Add(Pair(Label(T("Custom prompt","自定义提示词","カスタムプロンプト"),15,Ink,true),
            Btn(T("Reset prompt","恢复默认提示词","プロンプトを戻す"),()=>text.Text=Group.Default)));
        Add(text);
        Add(Label("{role}   {user}   {others}   {max}    ·    <next>",13,Sub));
    }
}
