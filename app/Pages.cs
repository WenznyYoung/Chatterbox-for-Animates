using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Chatterbox;

public partial class MainWindow
{
    string[] PendingLogins() => Animates.Roles.Keys
        .Where(name => (vault.Has(name) || account.Bots.ContainsKey(name)) && !Login.CanRefresh(vault,name))
        .ToArray();

    async Task Authorize(string name, CancellationToken ct)
    {
        Report("auth|"+name);
        await companion.Call(name,null,ct,replaceLogin:true);
        Report((Login.CanRefresh(vault,name) ? "login|" : "shortlogin|")+name);
    }

    void UpgradeLogins(string[] names)
    {
        Go(1);
        Run(async ct =>
        {
            foreach (string name in names)
            {
                ct.ThrowIfCancellationRequested();
                await Authorize(name,ct);
                if (!Login.CanRefresh(vault,name)) return;
            }
            if (account.Groups.Count > 0) Go(2);
        });
    }

    void PeoplePage()
    {
        Heading(T("Choose your Companions","选择群聊角色","コンパニオンを選ぶ"),
            T("Authorize each Companion, then confirm their bot in Telegram. Use the same Telegram account each time. Keep the suggested username.",
            "逐个授权要加入的角色，再用同一个 Telegram 账号确认创建各自的 Bot。请保留预填的用户名。",
            "参加させるコンパニオンごとに認証し、同じ Telegram アカウントで Bot 作成を確定します。ユーザー名は変更しないでください。"));
        if (avatars is { Available:true }) AvatarOptions(avatars);
        var pending = PendingLogins();
        if (pending.Length > 0)
            Add(Item(Label(T("Approve offline access once for automatic renewal.",
                "在浏览器中批准离线访问，即可自动续期。","オフラインアクセスを許可すると自動更新できます。"),13,Gold),
                Btn(T("Update logins","更新授权","認証を更新") + $" ({pending.Length})",()=>UpgradeLogins(pending))),12);
        foreach (string name in Animates.Roles.Keys)
        {
            var signed = vault.Has(name);
            var info = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
            info.Children.Add(Label(name,16,TextColor,true));
            if (account.Bots.TryGetValue(name, out var bot)) info.Children.Add(Label("@"+bot.Username,12,Mint));
            var auth = Btn(!signed ? T("Authorize","授权","認証") : pending.Contains(name)
                ? T("Update login","更新授权","認証を更新") : T("✓ Reconnect","✓ 重新授权","✓ 再認証"),
                () => Run(ct => Authorize(name,ct)));
            if (!signed || pending.Contains(name)) Tint(auth);
            var create = Btn(bot != null ? T("Check bot","检查 Bot","Bot 確認") : account.Pending.ContainsKey(name) ? T("Resume","继续创建","再開") : T("Create bot","创建 Bot","Bot 作成"),
                () => Run(async ct =>
                {
                    var photo = PhotoResult.Skipped;
                    if (bot == null)
                    {
                        Report("creating|"+name);
                        photo = await gateway.Create(name, uri =>
                        {
                            creatingBot = name;
                            DrawRunningActions();
                            Program.Open(uri);
                        },ct,avatars);
                    }
                    else await gateway.Configure(name,ct);
                    if (!selected.Contains(name)) selected.Add(name);
                    Report((photo switch
                    {
                        PhotoResult.Uploaded => "photoAdded|",
                        PhotoResult.Failed => "photoFailed|",
                        _ => "bot|"
                    })+name);
                }));
            if (signed && !Ready(name)) Tint(create);
            create.IsEnabled = signed;
            auth.MinWidth = create.MinWidth = 114;
            CompanionRow(name,info,auth,create);
        }
        var next = Btn(T("Group chat →","前往群聊 →","グループチャットへ →"),()=>Go(2),true);
        next.IsEnabled = account.Bots.Keys.Any(Ready);
        if (running == null) Actions.Children.Add(next);
        Add(Label(T("Use dedicated bots only. They will receive group messages.","只使用专用角色 Bot，它们将接收群消息。","グループの発言を受信する専用 Bot です。"),13),14);
    }

    void AvatarOptions(LocalAvatars source)
    {
        var option = new CheckBox
        {
            Content=T("Use local Animates avatars","使用本地 Animates 头像","ローカルの Animates 画像を使う"),
            Style=(Style)Resources["AvatarOption"], IsChecked=account.UseLocalAvatars
        };
        var open = Btn(T("Open folder","打开头像目录","フォルダーを開く"),() =>
        {
            if (!Directory.Exists(source.Folder)) throw new ProbeError(T("Folder not found","找不到头像目录","フォルダーが見つかりません"));
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(source.Folder) { UseShellExecute=true });
        });
        open.ToolTip = source.Folder;
        open.FontSize=12;
        open.Padding=new Thickness(10,6,10,6);
        option.Click += (_,_) =>
        {
            account.UseLocalAvatars = option.IsChecked==true;
            Save();
        };
        Add(Item(option,open),14);
        Add(Label(T("When enabled, new bots use local icons uploaded to Telegram. Existing photos stay unchanged.",
            "勾选后，创建角色 Bot 时会把本地头像上传到 Telegram。已有头像不会被覆盖。",
            "有効にすると Bot 作成時に画像を Telegram に送信します。設定済みの画像は変わりません。"),12),4);
        Divider(12);
    }

    void GroupsPage()
    {
        if (account.Groups.Count == 0) room = -1;
        if (room >= account.Groups.Count) room = 0;
        var tabs = new WrapPanel();
        for (int i=0; i<account.Groups.Count; i++)
        {
            int target = i;
            var g = account.Groups[i];
            var text = Label($"{i+1} · {g.Title}",14,i == room ? Mint : TextColor,true);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.TextWrapping = TextWrapping.NoWrap;
            text.MaxWidth = 180;
            var btn = Btn("",()=>SwitchRoom(target));
            btn.Content = text;
            btn.ToolTip = g.Title;
            if (i == room) Tint(btn);
            btn.Margin = new Thickness(0,0,7,6);
            tabs.Children.Add(btn);
        }
        if (account.Groups.Count > 0)
        {
            var add = Btn(T("+ Link group","+ 绑定新群","＋ 登録"),()=>SwitchRoom(-1));
            add.IsEnabled = !listening;
            add.Margin = new Thickness(0,0,0,6);
            tabs.Children.Add(add);
            Add(tabs,0);
        }
        if (room == -1) LinkPage();
        else ChatPage();
    }

    void Members(Group group)
    {
        bool paused = host.Paused(group);
        string caption = paused ? T("Last known members","上次确认的成员","前回確認したメンバー") : T("Members","群成员","メンバー");
        var edit = Btn(editing ? T("Done","完成","完了") : T("Edit members","编辑成员","メンバー編集"),()=>{ editing = !editing; Draw(); });
        var sync = Btn(T("Refresh","刷新","更新"),RefreshSelected);
        sync.IsEnabled = !listening;
        Add(Item(Label($"{caption}  ·  {group.Roles.Count+1}",20,paused ? Gold : TextColor,true),sync,edit),12);
        var members = new WrapPanel();
        TextBlock Member(string name, bool muted, bool owner)
        {
            var captionText = muted ? name + T(" · silent"," · 不发言"," · 休止") : name;
            var label = Label(captionText,14,owner ? Mint : muted ? Muted : TextColor,true);
            var entry = WithAvatar(name,label,owner);
            entry.Margin = new Thickness(0,0,24,10);
            members.Children.Add(entry);
            return label;
        }
        var ownerLabel = Member(group.Nick + T(" (you)","（你）","（自分）"),false,true);
        foreach (var name in group.Roles)
            Member(name,group.Muted.Contains(name),false);
        Add(members,14);
        Divider(10);
        if (paused) Add(Label(T("Paused. Check that only you and your bots are in this private group.",
            "已暂停。请确认群内只有你和已配置的角色 Bot。","停止中。あなたと設定済みの Bot だけが参加しているか確認してください。"),13,Gold),4);
        if (!editing) return;
        Add(Label(T("Your display name","你的称呼","あなたの表示名"),14,TextColor,true),10);
        var nick = new TextBox { Text=group.Nick, MaxLength=32 };
        nick.TextChanged += (_,_) =>
        {
            group.Nick = string.IsNullOrWhiteSpace(nick.Text) ? "User" : nick.Text.Trim();
            ownerLabel.Text = group.Nick + T(" (you)","（你）","（自分）");
            Save();
        };
        System.Windows.Automation.AutomationProperties.SetName(nick,T("Your display name","你的称呼","あなたの表示名"));
        Add(nick,6);
        Add(Label(T("Choose who replies. Turning a bot off keeps it in Telegram. Add or remove bots in Telegram to change membership.",
            "打开开关让角色参与回复。关闭只停止发言，实际移出成员请在 Telegram 中操作。",
            "返信するコンパニオンを選びます。オフにしても Bot は残ります。退出は Telegram 側で行ってください。"),13),5);
        foreach (string name in group.Roles)
        {
            var role = new CheckBox { Content=name, IsChecked=!group.Muted.Contains(name), FontWeight=FontWeights.SemiBold };
            role.Click += (_,_) =>
            {
                host.Stop(group);
                if (role.IsChecked == true) group.Muted.Remove(name); else group.Muted.Add(name);
                Save(); Draw();
            };
            string handle="@"+account.Bots[name].Username;
            Add(Item(role,Btn(handle,()=>Clipboard.SetText(handle))),6);
        }
        var other = account.Bots.Keys.Where(Ready).Except(group.Roles).ToArray();
        Add(Label(T("Invite a bot in Telegram. New members start without earlier local messages.",
            "在 Telegram 邀请角色入群。新角色不会收到入群前的本地记录。","Telegram で追加します。参加前の履歴は渡しません。"),13,Mint),12);
        foreach (var name in other)
        {
            string handle=account.Bots[name].Username;
            Add(Item(Label(name,14,TextColor,true),Btn("@"+handle,()=>Clipboard.SetText("@"+handle)),
                Btn(T("Invite ↗","邀请入群 ↗","招待 ↗"),()=>Program.Open(new($"https://t.me/{handle}?startgroup=chatterbox")))),7);
        }
        Add(Item(Label(T("Only this group's local history.","仅清空本群在 Chatterbox 中的临时记录。","このグループのローカル履歴のみ。"),12),
            Btn(T("Clear context","清空上下文","履歴をクリア"),() =>
            {
                if (MessageBox.Show(this,T("Stop this round and clear local context?","结束本轮并清空本群本地上下文？","今回の返信を止めてローカル履歴を消去しますか？"),group.Title,MessageBoxButton.YesNo)==MessageBoxResult.Yes)
                    host.ClearHistory(group);
            })),12);
        if (!listening)
        {
            Add(Item(Label(T("Add a new Companion?","还没配置新角色？","新しいコンパニオンを設定しますか？"),13),
                Btn(T("Configure →","配置角色 →","設定 →"),()=>Go(1))),12);
            Add(Item(Label(T("Telegram keeps the group and its bots.","解除绑定不会删除 Telegram 的群或 Bot。","Telegram のグループと Bot は残ります。"),12),
                Btn(T("Unlink group","解除绑定","登録解除"),() =>
                {
                    if (MessageBox.Show(this,T("Unlink this group?","解除这个群的绑定？","登録を解除しますか？"),group.Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
                    host.Forget(group); account.Groups.Remove(group); Save(); SwitchRoom(account.Groups.Count==0?-1:0);
                })),12);
        }
    }

    void LinkPage()
    {
        Heading(T("Link a private group","绑定私人群","非公開グループを登録"),
            T("Create a new private Telegram group with the selected bots. Use their exact @usernames. You must be the only human and the group owner.",
            "在 Telegram 新建私人群，只添加下方选中的角色 Bot。可点击用户名复制，或用右侧按钮添加到已有群。你要是群主，也是唯一的真人。",
            "Telegram で非公開グループを作成し、選択した Bot だけを追加します。あなたが所有者で、参加者はあなたと Bot だけにしてください。"));
        selected.RemoveAll(n => !Ready(n));
        foreach (string role in account.Bots.Keys.Where(Ready))
        {
            string username = account.Bots[role].Username;
            var check = new CheckBox { Content=role, IsChecked=selected.Contains(role), FontSize=15, FontWeight=FontWeights.SemiBold };
            check.Checked += (_,_) => { if (!selected.Contains(role)) selected.Add(role); };
            check.Unchecked += (_,_) => selected.Remove(role);
            Add(Item(check, Btn("@"+username,()=>Clipboard.SetText("@"+username)),
                Btn(T("Add to group ↗","加到群组 ↗","追加 ↗"),()=>Program.Open(new($"https://t.me/{username}?startgroup=chatterbox")))),12);
        }
        Add(Label(T("Never invite others. They could see earlier messages. Membership checks can lag and Animates memory may cross groups. You are responsible for sharing the group.",
            "请勿邀请其他人。他们可能看到之前的对话，成员检测可能延迟，Animates 记忆也可能跨群。邀请他人或在多人群发言的后果由你承担。",
            "他の人を招待すると会話が見える場合があります。検知の遅延や Animates の記憶の共有があり得ます。共有に伴う結果は利用者の責任です。"),13,Gold),24);
        Add(Label(T("When everyone is in, click below and paste the copied /bind command into the group. No message will be sent automatically.",
            "成员到齐后点击下方按钮，等提示已复制，再把 /bind 指令粘贴到群里发送。配对不会让角色发言。",
            "全員が揃ったら下のボタンを押し、コピーされた /bind コマンドをグループに送信してください。")),16);
        Add(Item(Label(""),Btn(T("Copy pairing command","复制指令并等待配对","ペアリングを開始"), () =>
        {
            if (selected.Count == 0) { ShowStatus("choose"); return; }
            var draft = new Group { Roles = new(selected), Listener = selected[0] };
            string code = "/bind " + Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
            Run(async ct =>
            {
                await host.Bind(draft,code,() =>
                {
                    Report("bind");
                    pairingCode = code;
                    DrawRunningActions();
                    try { Clipboard.SetText(code); } catch (System.Runtime.InteropServices.COMException) { ShowStatus("copy"); }
                },ct);
                Save(); room = account.Groups.Count-1;
                Report("bound"); Go(2);
            });
        },true)),18);
    }

    void ChatPage()
    {
        var g = account.Groups[room];
        Members(g);
        if (editing) return;
        var smartOrder = new CheckBox { IsChecked=g.RandomOrder };
        smartOrder.Click += (_,_) => {g.RandomOrder=smartOrder.IsChecked==true; Save(); Draw();};
        var smart = new CheckBox { IsChecked=g.Smart };
        smart.Click += (_,_) => {g.Smart=smart.IsChecked==true; Save(); Draw();};
        FrameworkElement Setting(string icon, string title, string detail, CheckBox? toggle = null, TextBlock? summary = null)
        {
            var left = new DockPanel();
            var description = new StackPanel { VerticalAlignment=VerticalAlignment.Center };
            description.Children.Add(Label(title,15,TextColor,true));
            var note = summary ?? Label(detail,13);
            note.Margin = new Thickness(0,3,12,0);
            description.Children.Add(note);
            left.Children.Add(Glyph(icon,Mint));
            left.Children.Add(description);
            if (toggle != null) Describe(toggle,title);
            return left;
        }
        Add(Item(Setting("M2 5H5C10 5 12 17 17 17H20 M17 14L20 17 17 20 M2 17H5Q7 17 9 14 M13 8Q15 5 17 5H20 M17 2L20 5 17 8",
            T("Smart order","智能发言顺序","スマート発言順"),
            g.RandomOrder ? T("Mention a name or nickname to have that Companion reply first. Others reply in random order.",
                "提到名字或昵称时，先点到的角色先回复，其余角色随机排序。","名前やニックネームを呼ばれた順に返信し、残りはランダムに続きます。")
             : T("Companions reply in your chosen order. Click a name to move it up.",
                "按下方顺序回复。点击角色名可向前移动一位。","設定した順番で返信します。名前をクリックすると一つ前に移動します。"),smartOrder), smartOrder),16);
        if (!g.RandomOrder)
        {
            var order = new WrapPanel();
            int rank=0;
            foreach (var name in g.Roles.Where(role=>!g.Muted.Contains(role)))
            {
                int pos = g.Roles.IndexOf(name);
                int previous = g.Roles.FindLastIndex(pos, pos+1, other => other!=name && !g.Muted.Contains(other));
                var chip = Btn((rank++ == 0 ? "1  " : "←  ") + name, () =>
                {
                    if (previous < 0) return;
                    (g.Roles[previous],g.Roles[pos])=(g.Roles[pos],g.Roles[previous]); Save(); Draw();
                });
                chip.Margin=new Thickness(0,0,6,5); chip.IsEnabled=previous>=0;
                order.Children.Add(chip);
            }
            order.Margin = new Thickness(32,7,0,0);
            Body.Children.Add(order);
        }
        Divider(g.RandomOrder ? 16 : 6);
        var history = Setting("M3 10A8 8 0 1 1 5 16 M2 5L3 10 8 9 M11 6V11L15 13",
            T("Smart history","智能历史","スマート履歴"),
            g.Smart ? T("Share only the messages each Companion missed.","只补发每个角色还没收到的群消息。","各コンパニオンが未受信の発言だけを送ります。")
                : T("Recent messages (0–200). Set to 0 for no history.","最近消息条数（0–200），设为 0 则不带历史。","直近の件数（0～200）。0 で履歴なし。"), smart);
        if (g.Smart) Add(Item(history,smart),16);
        else
        {
            var n = new TextBox { Text=g.Count.ToString(), MaxLength=3, Width=62, Padding=new Thickness(8,5,8,5),
                Margin=new Thickness(0,0,15,0), TextAlignment=TextAlignment.Center };
            Describe(n,T("History length","历史消息条数","履歴の件数"));
            n.TextChanged += (_,_)=> {if(int.TryParse(n.Text,out int k) && k>=0 && k<=200){g.Count=k; Save();}};
            n.LostFocus += (_,_)=>n.Text=g.Count.ToString();
            Add(Item(history,n,smart),16);
        }
        Divider(16);
        var photos = new CheckBox { IsChecked=g.SharePhotos };
        photos.Click += (_,_) =>
        {
            g.SharePhotos=photos.IsChecked==true;
            if (!g.SharePhotos) host.Stop(g);
            Save();
            Idle();
        };
        Add(Item(Setting("M3 4H21V20H3Z M3 17L9 11L13 15L16 12L21 17 M15 8A1 1 0 1 0 17 8A1 1 0 1 0 15 8",
            T("Share photos","分享图片","写真の共有"),T("Send photos to Animates for each responding Companion.","将图片发给 Animates，供本轮回复的角色查看。","返信するコンパニオンごとに写真を Animates に送信します。"),photos),photos),16);
        Divider(16);
        var title = T("Reply settings","回复设置","返信設定");
        var summary = Label("",13);
        var header = Setting("M3 6H8 M14 6H19 M3 16H11 M17 16H19 M14 6A3 3 0 1 1 8 6A3 3 0 1 1 14 6 M17 16A3 3 0 1 1 11 16A3 3 0 1 1 17 16",
            title,"",summary:summary);
        var editor = new Expander { Header=header,Content=ReplySettings(g,summary) };
        System.Windows.Automation.AutomationProperties.SetName(editor,title);
        editor.IsExpanded = expandedGroup == g.Alias;
        editor.Expanded += (_,_) =>
        {
            expandedGroup = g.Alias;
            editor.Dispatcher.InvokeAsync(() => editor.BringIntoView());
        };
        editor.Collapsed += (_,_) => expandedGroup = null;
        Add(editor,5);
        Divider(5);
        if (listening)
        {
            Add(Label(T("Listening in verified rooms. Membership changes sync automatically. Pause to add a new group.",
                "正在监听已核验的群。成员变动自动同步，绑定新群前请先暂停。","確認済みのグループを受信し、参加者を自動同期します。グループ追加時は一時停止してください。"),13,Mint),16);
            return;
        }
        Add(Label(T("Start all verified groups. Each Companion’s reply uses Animates credits.",
            "启动后监听所有已核验的群，角色回复会消耗 Animates 额度。","確認済みの全グループで受信します。返信にはクレジットを使います。"),13),16);
        Add(Label(T("@name or reply to select one · /stop ends a round","@角色名或引用可单独聊天，/stop 停止本轮","@名前・返信で相手を指定 · /stop で中断"),13),5);
    }

    StackPanel ReplySettings(Group g, TextBlock summary)
    {
        var panel = new StackPanel { Margin=new Thickness(32,7,4,9) };
        var count = Label("",14,Mint,true);
        var interval = Label("",14,Mint,true);
        var prompt = new TextBox { Text=g.Instructions, MaxLength=3500, Height=126,
            TextWrapping=TextWrapping.Wrap, AcceptsReturn=true, VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        var promptTitle = T("Custom prompt","自定义提示词","カスタムプロンプト");
        System.Windows.Automation.AutomationProperties.SetName(prompt,promptTitle);

        void RefreshValues()
        {
            int limit = g.MaxBubbles;
            count.Text = limit.ToString();
            string low = (g.MinDelayMs/1000.0).ToString("0.0");
            string high = (g.MaxDelayMs/1000.0).ToString("0.0");
            interval.Text = (low==high ? low : low+"–"+high) + T(" s"," 秒"," 秒");
            var cap = T(limit==1 ? "1 bubble" : $"Up to {limit} bubbles",$"最多 {limit} 条",$"最大 {limit} 通");
            summary.Text = cap + "  ·  " + interval.Text + "  ·  " + promptTitle;
        }
        void SaveValues()
        {
            RefreshValues();
            Save();
        }
        void SliderRow(string title, TextBlock value, BubbleSlider slider, string left, string right)
        {
            var row = Item(Label(title,14,TextColor,true),value);
            if (panel.Children.Count > 0) row.Margin = new Thickness(0,13,0,0);
            panel.Children.Add(row);
            panel.Children.Add(slider);
            panel.Children.Add(Item(Label(left,12),Label(right,12)));
        }

        string maxTitle = T("Bubbles per Companion per turn","每位角色每轮的气泡上限","1 人あたりの返信上限");
        SliderRow(maxTitle,count,new BubbleSlider(maxTitle,g.MaxBubbles,value =>
        {
            g.MaxBubbles = value;
            SaveValues();
        }),"1",Group.MaxLimit.ToString());
        SliderRow(T("Delay between bubbles","气泡间隔","メッセージの送信間隔"),interval,
            new BubbleSlider(T("Minimum delay in seconds","最短间隔（秒）","最短間隔（秒）"),
                T("Maximum delay in seconds","最长间隔（秒）","最長間隔（秒）"),
                g.MinDelayMs,g.MaxDelayMs,(low,high) =>
                {
                    g.MinDelayMs = low;
                    g.MaxDelayMs = high;
                    SaveValues();
                }),T("0 s","0 秒","0 秒"),T("2 s","2 秒","2 秒"));
        var help = Label(T("Each pause is random within this range. Match the ends for a fixed delay.",
            "每次在范围内随机等待，两个滑块重合时使用固定间隔。","範囲内で毎回ランダムに待機します。両端を重ねると固定間隔になります。"),12);
        help.Margin = new Thickness(0,5,0,0);
        panel.Children.Add(help);
        var reset = Btn(T("Reset prompt","恢复默认提示词","プロンプトを戻す"),()=>prompt.Text=Group.Default);
        reset.Padding = new Thickness(10,5,10,5);
        reset.FontSize = 12;
        var heading = Item(Label(promptTitle,14,TextColor,true),reset);
        heading.Margin = new Thickness(0,12,0,6);
        panel.Children.Add(heading);
        prompt.TextChanged += (_,_) => {g.Instructions=prompt.Text; Save();};
        panel.Children.Add(prompt);
        var tags = Label("{role}   {user}   {others}   {max}   ·   <next>",13);
        tags.Margin = new Thickness(0,6,0,0);
        panel.Children.Add(tags);
        RefreshValues();
        return panel;
    }
}
