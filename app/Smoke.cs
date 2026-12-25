using System.Net;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ModelContextProtocol.Authentication;

namespace Chatterbox;

// Explicit offline test mode. Only synthetic profiles, no real credentials or network.
static partial class Smoke
{
    static readonly List<string> trace = new();
    static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        trace.Add("PASS " + name);
    }

    public static int Run()
    {
        var folder = Path.Combine(Path.GetTempPath(),"Chatterbox-test-" + Guid.NewGuid().ToString("N"));
        var vault = new Vault(folder);
        try
        {
            Task.Run(() => CheckRenewal(new Vault(Path.Combine(folder,"renewal")))).GetAwaiter().GetResult();
            Task.Run(() => Test(vault)).GetAwaiter().GetResult();
            TestMigration(folder);
            CheckSmartOrder(vault);
            var samples=Task.Run(()=>CheckAvatars(folder)).GetAwaiter().GetResult();
            Check(Conversation.Split("Hello!\nStill here.").SequenceEqual(new[]{"Hello!\nStill here."}),
                "single line break stays inside the message");
            Check(Conversation.Split(" \r\nA\n\n<NEXT>\n \nB<next/>C\r\rD\n\nE<next>",3).SequenceEqual(
                new[]{"A","B","C\n\nD\n\nE"}),"mixed separators, no empty sends, overflow in third bubble");
            Check(Conversation.Split("你好✨\n　\nこんばんは\u2029🐾").SequenceEqual(new[]{"你好✨","こんばんは","🐾"}),
                "Unicode paragraph separators and emoji");
            try { _ = Conversation.Split("\n<next>\n").ToArray(); throw new Exception("empty message accepted"); }
            catch (ProbeError) { Check(true,"no false success on empty replies"); }
            var old = JsonSerializer.Deserialize<Group>(JsonSerializer.Serialize(new { Instructions=Group.LegacyDefault }))!;
            Check(old.MaxBubbles==10 && old.MinDelayMs==300 && old.MaxDelayMs==1000 && old.Instructions==Group.Default &&
                new Group { Instructions=Group.LegacyDefault+" Custom" }.Instructions.EndsWith(" Custom"),
                "legacy defaults migrate without touching custom prompts");
            var prior = JsonSerializer.Deserialize<Group>(JsonSerializer.Serialize(new { Instructions=Group.LimitDefault, MaxBubbles=17 }))!;
            Check(prior.Instructions==Group.Default && prior.MaxBubbles==17 &&
                new Group { Instructions=Group.LimitDefault+" Custom" }.Instructions==Group.LimitDefault+" Custom",
                "replace the old numbered default only, preserving group caps and custom instructions");
            var many = string.Join("<next>",Enumerable.Range(1,21));
            Check(Conversation.Split(many).Count()==10 && Conversation.Split(many).Last().StartsWith("10\n\n11") &&
                Conversation.Split(many,1).Single().EndsWith("21") && Conversation.Split(many,20).Count()==20,
                "bubble caps 1, 10 and 20 preserve overflow");
            var delays = Enumerable.Range(0,100).Select(_=>Conversation.NextDelay(300,1000)).ToArray();
            Check(delays.All(x=>x>=300 && x<=1000) && delays.Distinct().Count()>1 &&
                Conversation.NextDelay(0,0)==0 && Conversation.NextDelay(2000,2000)==2000,
                "random and fixed bubble delay boundaries");
            var profile = vault.Load<Account>("account")!;
            profile.Groups.Add(new Group { Id=-7979, Nick="Kai", Title="夜聊", Listener="Mika", Roles=new(){"Mika","Benny"}, Muted=new(){"Benny"} });
            for (int page = 0; page < 6; page++)
            {
                var sample = page==0 ? new Account() : profile;
                sample.Language = page switch { 1 or 4 or 5 => 1, 2 => 2, _ => 0 };
                if (page == 3) sample.Groups[0].Smart = false;
                vault.Save("account",sample);
                var window = new MainWindow(vault,true,sampleAvatars:samples);
                window.Preview(page);
                if (page == 0) { using var icon = File.Create(Path.Combine(folder, "Chatterbox.ico")); window.SaveIcon(icon); }
                var view = (FrameworkElement)window.Content;
                void Capture(int id, int width=720, int height=692)
                {
                    var size = new Size(width,height);
                    view.Measure(size);
                    view.Arrange(new Rect(size));
                    view.UpdateLayout();
                    var bmp = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                    bmp.Render(view);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bmp));
                    using var file = File.Create(Path.Combine(folder,"view"+id+".png"));
                    encoder.Save(file);
                }
                Capture(page);
                var first = window.Body.Children[0];
                var password = window.Body.Children.OfType<PasswordBox>().FirstOrDefault();
                if (password != null) password.Password = "example";
                var dark = window.Background;
                window.Day.IsChecked = true;
                Capture(page+6);
                Check(first == window.Body.Children[0] && dark != window.Background &&
                    window.Night.IsChecked == false && vault.Load<Account>("account")!.LightMode &&
                    (password == null || password.Password == "example"),"live light theme and saved preference " + page);
                if (page == 5)
                {
                    var reopened = new MainWindow(vault,true);
                    Check(reopened.Day.IsChecked == true,"theme restored at launch");
                    reopened.AllowShutdown();
                    reopened.Close();
                    var editor = window.Body.Children.OfType<Expander>().Single();
                    editor.ApplyTemplate();
                    var toggle = ((StackPanel)VisualTreeHelper.GetChild(editor,0)).Children
                        .OfType<System.Windows.Controls.Primitives.ToggleButton>().Single();
                    toggle.IsChecked = true;
                    Check(editor.IsExpanded, "prompt toggle opens editor");
                    Capture(12,595,1060);
                    window.Night.IsChecked = true;
                    Capture(13,595,1060);
                    Check(editor.IsExpanded && editor.Parent == window.Body && !vault.Load<Account>("account")!.LightMode,
                        "night mode preserves expanded editor");
                    var content = (StackPanel)editor.Content;
                    var sliders = content.Children.OfType<BubbleSlider>().ToArray();
                    var limit = sliders[0].High;
                    var range = sliders[1];
                    var text = content.Children.OfType<TextBox>().Single();
                    limit.Value = 1;
                    range.Low.Value = 2;
                    Check(range.Low.Value==range.High.Value,"lower thumb cannot cross upper thumb");
                    range.Low.Value = 0;
                    range.High.Value = 0;
                    Check(vault.Load<Account>("account")!.Groups[1].MaxDelayMs==0,"zero delay persists");
                    range.High.Value = 2;
                    range.Low.Value = 0.7;
                    limit.Value = 17;
                    text.Text = "Only for this group. {max}";
                    var saved = vault.Load<Account>("account")!.Groups;
                    Check(saved[1].MaxBubbles==17 && saved[1].MinDelayMs==700 && saved[1].MaxDelayMs==2000 &&
                        saved[1].Instructions==text.Text && saved[0].MaxBubbles==10 &&
                        saved[0].Instructions!=text.Text && saved[0].MinDelayMs==300 && saved[0].MaxDelayMs==1000,
                        "sliders and prompt persist in the selected group only");
                    Capture(14,720,692);
                    window.CheckLanguageSwitch(Check,()=>Capture(15));
                }
                if (page == 0)
                {
                    window.Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(window.Actions.Children.Count==0,"no companion navigation before manager setup");
                    Check(password?.Password=="example" && password.Parent==window.Body,"switching language preserves manager input");
                }
                if (page == 1)
                {
                    var option = window.Body.Children.OfType<DockPanel>().SelectMany(x=>x.Children.OfType<CheckBox>()).Single();
                    Check(option.IsChecked==true,"local avatar checkbox defaults on");
                    option.IsChecked=false;
                    option.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                    Check(!vault.Load<Account>("account")!.UseLocalAvatars,"local avatar checkbox opt-out persists");
                    Capture(18,595,800);
                    CheckNicknames(window,vault,()=>Capture(20,595,1040));
                    window.Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Capture(19,595,800);
                    window.Preview(0);
                    window.Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    window.Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Capture(16);
                    IEnumerable<Button> ManagerButtons() => window.Body.Children.OfType<DockPanel>()
                        .SelectMany(row => row.Children.OfType<StackPanel>())
                        .SelectMany(actions => actions.Children.OfType<Button>());
                    Check(!window.Body.Children.OfType<PasswordBox>().Any() &&
                        !ManagerButtons().Any(b => b.Content.ToString()!.Contains("BotFather")) &&
                        !ManagerButtons().Any(b => (string)b.Content=="选择角色 →") &&
                        (string)window.Actions.Children.OfType<Button>().Single().Content=="选择角色 →",
                        "configured manager shows exactly one companion action in the footer");
                    ManagerButtons().Single(b => (string)b.Content=="更新 Token").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Capture(17,595,540);
                    var field = window.Body.Children.OfType<PasswordBox>().Single();
                    field.Password="example";
                    Check(window.Actions.Children.Count==0 && !ManagerButtons().Any(b=>b.Content.ToString()!.Contains("BotFather")),
                        "token update hides creation guide and companion action");
                    ManagerButtons().Single(b => (string)b.Content=="取消").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Check(field.Password.Length==0 && !window.Body.Children.OfType<PasswordBox>().Any(),
                        "cancel clears input and restores manager summary");
                    window.CheckManagerFooter(Check);
                }
                window.AllowShutdown();
                window.Close();
            }
            trace.Add("PASS setup, chat, member editor and second group views");
            return 0;
        }
        catch (Exception ex) { trace.Add(ex.ToString()); return 1; }
        finally
        {
            Console.WriteLine(folder);
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder,"test.txt"),trace);
            foreach (var line in trace) Console.WriteLine(line);
        }
    }

    static JsonNode Message(int id,string text,bool bot=false) => JsonSerializer.SerializeToNode(new
    {
        update_id=id, message = new { message_id=id, date = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            chat = new {id=-7878,type="group"}, from=new {id=55555,is_bot=bot}, text }
    })!;

    static async Task Test(Vault vault)
    {
        var a = new Account();
        var fake = new Fixture();
        using var client = new HttpClient(fake);
        var g = new Gateway(a, client, ()=>vault.Save("account",a));
        var companion = new Companion(vault, () => new Mcp(fake));
        using var timer = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var ct = timer.Token;
        await g.Setup(Fixture.Manager, _=>true,ct);
        Check(a.Manager?.Username=="mock_manager_bot" && fake.Enabled,"dedicated manager");
        foreach (var role in new[]{"Asami","Benny"})
        {
            var login = new Login(vault,role);
            await login.StoreTokensAsync(new TokenContainer { AccessToken = "offline-credential", ClientId="offline-id",
                TokenType="Bearer", RefreshToken="offline-refresh", ObtainedAt=DateTimeOffset.UtcNow },ct);
            var token = await new Login(vault,role).GetTokensAsync(ct);
            Check(token?.ClientId=="offline-id" && token.RefreshToken=="offline-refresh","DPAPI login round trip " + role);
            Check(await companion.Call(role,null,ct)==role,"MCP initialize and tools/list " + role);
            await g.Create(role,uri=>fake.Pending=uri.Segments.Last(),ct);
            Check(a.Bots[role].Token.Length>0 && a.Owner==55555,"managed child and group settings " + role);
        }
        var originalManager = a.Manager;
        try { await g.Setup(a.Bots["Asami"].Token,_=>true,ct); throw new Exception("Unexpected manager replacement"); }
        catch (ProbeError ex) when (ex.Message.Contains("original Manager")) {}
        const string rotated = Fixture.Manager + "_new";
        try { await g.Setup(rotated,_=>false,ct); throw new Exception("Unexpected token replacement"); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) {}
        Check(a.Manager==originalManager && vault.Load<Account>("account")!.Manager==originalManager,
            "wrong manager and cancelled update preserve previous token");
        await g.Setup(rotated,_=>true,ct);
        a = vault.Load<Account>("account")!;
        Check(a.Manager?.Token==rotated && a.Bots.Count==2,"same manager accepts new token and retains bots");
        g = new Gateway(a,client,()=>vault.Save("account",a));
        var h = new Host(a,g,companion, _=>{});
        var draft = new Group { Listener="Asami",Roles=new(){"Asami","Benny"}, RandomOrder=false };
        await h.Bind(draft,"/bind test",()=>fake.Queue.Enqueue(Message(1,"/bind test")),ct);
        vault.Save("account",a);
        Check(a.Groups.Single().Id==-7878,"pair private group");
        int starts = fake.Starts, timings = 0;
        await companion.Warm("Benny",ct);
        Check(fake.Starts == starts + 1 && fake.Prompts.Count == 0, "warm without ask");
        var room = new Conversation(a,draft,g,companion,trace.Add) { FirstBubble = (_,_,_) => timings++ };
        room.Accept(Message(2,"早上好，こんにちは"),ct);
        await room.Current;
        Check(fake.Prompts.Count == 2 && fake.Sent.SequenceEqual(new[]{"first","second","third","fourth","fifth","last"}) &&
            fake.Senders.SequenceEqual(Enumerable.Repeat(a.Bots["Asami"].Id,3).Concat(Enumerable.Repeat(a.Bots["Benny"].Id,3))),
            "two asks produce six ordered Telegram sends, three per bot");
        Check(fake.Prompts[0].StartsWith("Speak naturally as Asami with User and Benny.") &&
            fake.Prompts[0].Contains("Usually 1–3 short messages are enough.") &&
            fake.Prompts[0].Split("<next>").Length==2 && !fake.Prompts[0].Contains("Maximum messages per turn") &&
            !Group.Default.Contains("{max}"), "short default prompt with one separator instruction and no numeric cap");
        Check(fake.Prompts[0].Contains("早上好，こんにちは"),"readable Chinese and Japanese prompts");
        Check(new[]{"first","second","third"}.All(text => fake.Prompts[1].Contains(text)), "all three bubbles in same-round context");
        Check(fake.Typing.SequenceEqual(new[]{a.Bots["Asami"].Id,a.Bots["Benny"].Id}) && timings == 1,
            "each speaker types as its own bot and only the first bubble is timed");
        fake.FailTyping = true;
        room.Accept(Message(3,"again"),ct);
        await room.Current;
        Check(new[]{"fourth","fifth","last"}.All(text => fake.Prompts[2].Contains(text)) && !fake.Prompts[2].Contains("second"),"unseen bubbles only across rounds");
        fake.FailTyping = false;
        Check(fake.Starts == starts + 2 && timings == 2 && fake.Prompts.Count == 4,
            "warm connections reused across turns even if typing fails");
        draft.Smart=false; draft.Count=0;
        room.Accept(Message(4,"@Benny hi"),ct);
        await room.Current;
        Check(fake.Prompts.Count==5 && !fake.Prompts[^1].Contains("history") && fake.Prompts[^1].Contains("Asami"),"manual zero and mention");
        room.Accept(Message(5,"bot",true),ct);
        room.Accept(Message(6,"stop me"),ct);
        room.Accept(Message(7,"/stop"),ct);
        await room.Current;
        Check(fake.Prompts.Count==5,"bot loop prevention and stop");
        fake.JoinDuringAsk=true;
        int before=fake.Sent.Count;
        room.Accept(Message(8,"private"),ct);
        await room.Current;
        Check(room.Paused && fake.Sent.Count==before && fake.Prompts.Count==6,"membership change blocks delivery");
        fake.Count=3;
        using var live = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var host = new Host(a,g,companion,s=>
        {
            if (s=="live") fake.Queue.Enqueue(Message(9,"@Benny ping"));
            if (s=="sent") live.Cancel();
        });
        try { await host.Listen(live.Token); } catch(OperationCanceledException) when (live.IsCancellationRequested) {}
        Check(!ct.IsCancellationRequested && fake.Sent.Count==before+1,"poll through send and pause");
        await MembershipTest(a, g, draft, room, companion, fake, vault, ct);
        fake.Count=3;
        int calls=fake.Prompts.Count, sent=fake.Sent.Count;
        fake.Reply=string.Join("<next>",Enumerable.Range(1,11));
        draft.MinDelayMs=draft.MaxDelayMs=0;
        draft.MaxBubbles=10;
        draft.Instructions="Test limit {max}";
        var bubbles = new Conversation(a,draft,g,companion,trace.Add);
        bubbles.Accept(Message(22,"@Benny test"),ct);
        await bubbles.Current;
        Check(fake.Prompts.Count==calls+1 && fake.Sent.Count==sent+10 && fake.Sent.Last()=="10\n\n11" &&
            fake.Prompts.Last().StartsWith("Test limit 10"),"one ask, ten sends, configured prompt and merged remainder");
        draft.MaxBubbles=1;
        bubbles.Accept(Message(23,"@Benny test"),ct);
        await bubbles.Current;
        Check(fake.Sent.Count==sent+11 && fake.Prompts.Last().StartsWith("Test limit 1"),"configured cap follows next ask");
        fake.FailAsk = true;
        bubbles.Accept(Message(24,"@Benny test"),ct);
        await bubbles.Current;
        Check(fake.Prompts.Count == calls+3 && fake.Sent.Count == sent+11, "failed ask is never replayed");
        starts = fake.Starts;
        bubbles.Accept(Message(25,"@Benny test"),ct);
        await bubbles.Current;
        Check(fake.Starts == starts+1 && fake.Sent.Count == sent+12,"next turn reconnects after failed ask");
        draft.RandomOrder=true;
        a.Nicknames["Benny"]=["Ben","PrivateAlias"];
        fake.Reply="Asami, over to you!";
        int previousAsks=fake.Prompts.Count;
        bubbles.Accept(Message(26,"So Ben, what about Asami?"),ct);
        await bubbles.Current;
        Check(fake.Prompts.Count==previousAsks+2 &&
            fake.Senders.TakeLast(2).SequenceEqual([a.Bots["Benny"].Id,a.Bots["Asami"].Id]) &&
            fake.Prompts.TakeLast(2).All(p=>!p.Contains("PrivateAlias")) &&
            draft.Roles.SequenceEqual(["Asami","Benny"]), "nickname reorders one round without exposing aliases or changing the saved order");
        a.Nicknames.Clear();
        await companion.Close();
        await TestPhotos(a,draft,g,fake,client,vault,ct);
    }

    static async Task TestPhotos(Account a,Group draft,Gateway g,Fixture fake,HttpClient client,Vault vault,CancellationToken ct)
    {
        fake.Missing.Add(a.Bots["Mika"].Id);
        var companion = new Companion(vault,()=>new Mcp(fake),client);
        var statuses=new List<string>();
        var room=new Conversation(a,draft,g,companion,statuses.Add);
        draft.RandomOrder=false;
        draft.Smart=true;
        fake.Reply="photo reaction";
        int asks=fake.Prompts.Count;
        JsonNode Photo(int id,string caption="")
        {
            var update=Message(id,"");
            var msg=update["message"]!.AsObject();
            msg.Remove("text");
            msg["photo"]=JsonNode.Parse("""[{"file_id":"preview","width":100,"height":80},{"file_id":"large","width":1280,"height":960},{"file_id":"huge","width":4000,"height":3000,"file_size":6000000}]""");
            if (caption.Length>0) msg["caption"]=caption;
            return update;
        }
        Check(draft.SharePhotos && JsonSerializer.Deserialize<Group>("{}")!.SharePhotos,
            "new groups and profiles without a photo setting default to sharing");
        draft.SharePhotos=false;
        var restored=JsonSerializer.Deserialize<Group[]>(JsonSerializer.Serialize(new[]{draft,new Group()}))!;
        Check(!restored[0].SharePhotos && restored[1].SharePhotos,
            "photo opt-out survives restart independently of other groups");
        room.Accept(Photo(24),ct);
        Check(!draft.SharePhotos && statuses.Last()=="photosOff" && fake.Downloads==0,"disabled photo sharing skips download");
        draft.SharePhotos=true;
        var album=Photo(25);
        album["message"]!["media_group_id"]="album";
        room.Accept(album,ct);
        Check(statuses.Last()=="album" && fake.Downloads==0,"albums do not start multiple paid turns");
        var forwarded=Photo(26);
        forwarded["message"]!["forward_origin"]=new JsonObject();
        room.Accept(forwarded,ct);
        var bot=Photo(27);
        bot["message"]!["from"]!["is_bot"]=true;
        room.Accept(bot,ct);
        room.Accept(Photo(28,"/stop"),ct);
        Check(fake.Downloads==0 && fake.Prompts.Count==asks && statuses.Last()=="stopped","ignore forwarded and bot images, respect stop");
        room.Accept(Photo(29),ct);
        await room.Current;
        Check(fake.Downloads==1 && fake.Uploads==2 && fake.ImageIds.TakeLast(2).SequenceEqual(new[]{"photo-asami","photo-raccoon"}) &&
            fake.Prompts.Count==asks+2 && fake.Prompts[^1].Contains("photo reaction") && fake.Prompts[^1].Contains("[Photo]"),
            "one Telegram download, two Companion-specific uploads, same-round context");
        room.Accept(Photo(30,"@Benny 这是什么？"),ct);
        await room.Current;
        Check(fake.Downloads==2 && fake.Uploads==3 && fake.Prompts.Count==asks+3 && fake.ImageIds.Last()=="photo-raccoon" &&
            fake.Prompts.Last().Contains("@Benny 这是什么？"),"photo caption targets one bot and preserves Unicode");
        room.Accept(Message(31,"@Asami follow up"),ct);
        await room.Current;
        Check(fake.ImageIds.Last()==null && fake.Uploads==3 && fake.Prompts.Last().Contains("这是什么？") &&
            !fake.Prompts.Last().Contains("photo-raccoon"),"Smart history carries caption, never bytes or image IDs");
        var spoof=Photo(32);
        spoof["message"]!["sender_chat"]=new JsonObject();
        room.Accept(spoof,ct);
        Check(room.Paused && fake.Downloads==2,"anonymous sender cannot upload");
        room.Apply(await g.Discover(draft,ct));
        fake.BadUrl=true;
        room.Accept(Photo(33,"@Benny"),ct);
        await room.Current;
        Check(fake.Uploads==3 && statuses.Last().Contains("unsupported photo upload") && fake.Prompts.Count==asks+4,
            "reject unexpected upload host without sending the caption as a text-only ask");
        fake.BadUrl=false;
        room.Accept(Photo(34),ct);
        room.Stop();
        await room.Current;
        Check(fake.Downloads==3,"stop cancels pending photo");
        var doc=Photo(35,"@Asami");
        var body=doc["message"]!.AsObject();
        body.Remove("photo");
        body["document"]=JsonNode.Parse("""{"file_id":"large","mime_type":"image/png","file_size":4200000}""");
        room.Accept(doc,ct);
        Check(statuses.Last().Contains("4 MiB") && fake.Downloads==3,"oversized file is rejected before transfer");
        body["message_id"]=36L;
        body["document"]!["file_size"]=1200L;
        room.Accept(doc,ct);
        await room.Current;
        Check(fake.Downloads==4 && fake.Uploads==4 && fake.ImageIds.Last()=="photo-asami","single image document");
        fake.Count=4;
        room.Accept(Photo(37),ct);
        await room.Current;
        Check(room.Paused && fake.Downloads==4 && fake.Uploads==4,"unverified roster blocks photo download and upload");
        fake.Count=3;
        draft.SharePhotos=false;
        await companion.Close();
    }

    static async Task MembershipTest(Account a, Gateway gateway, Group draft, Conversation existing,
        Companion companion, Fixture fake, Vault vault, CancellationToken ct)
    {
        var alias = draft.Alias;
        await gateway.Create("Mika",uri=>fake.Pending=uri.Segments.Last(),ct);
        await new Login(vault,"Mika").StoreTokensAsync(new TokenContainer { TokenType="Bearer", AccessToken="offline", ObtainedAt=DateTimeOffset.UtcNow },ct);
        fake.Count=4;
        existing.Apply(await gateway.Discover(draft, ct));
        Check(draft.Roles.SequenceEqual(new[]{"Asami","Benny","Mika"}) && draft.Alias == alias &&
            !draft.RandomOrder && draft.Count==0,"append to existing room without changing identity or settings");
        draft.Count=200;
        existing.Accept(Message(10,"@Mika welcome"),ct);
        await existing.Current;
        Check(fake.Prompts[^1].Contains("welcome") && !fake.Prompts[^1].Contains("早上好") &&
            !fake.Prompts[^1].Contains("Chat history"),"manual history respects new member boundary");
        existing.Accept(Message(11,"@Benny hello"),ct);
        await existing.Current;
        Check(fake.Prompts[^1].Contains("早上好"),"returning members keep history");
        draft.Muted.Add("Benny");
        int asks=fake.Prompts.Count;
        existing.Accept(Message(12,"@Benny mute"),ct);
        await existing.Current;
        Check(fake.Prompts.Count==asks,"a muted member cannot be triggered by mention");
        fake.Missing.Add(a.Bots["Mika"].Id);
        fake.Count=3;
        existing.Apply(await gateway.Discover(draft,ct));
        draft.Smart=true;
        fake.Missing.Clear();
        fake.Count=4;
        existing.Apply(await gateway.Discover(draft,ct));
        existing.Accept(Message(13,"@Mika welcome back"),ct);
        await existing.Current;
        Check(!fake.Prompts[^1].Contains("Chat history"),"rejoining starts fresh in Smart mode");
        var other = new Host(a,gateway,companion,_=>{});
        fake.Count=5;
        Check(!await other.Refresh(draft,ct) && other.Paused(draft) && draft.Roles.Count==3,
            "an unknown extra member blocks sync without changing the saved roster");
        fake.Count=3;
        fake.Missing.Add(a.Bots["Mika"].Id);
        Check(await other.Refresh(draft,ct) && draft.Roles.Count==2, "sync departures");
        using var test = CancellationTokenSource.CreateLinkedTokenSource(ct);
        int stage=0;
        var liveHost = new Host(a,gateway,companion, s =>
        {
            if (s=="live")
            {
                fake.Missing.Clear();
                fake.Count=4;
                var join=Message(14,"");
                join["message"]!["new_chat_members"]=new JsonArray();
                fake.Queue.Enqueue(join);
            }
            if (s=="synced")
            {
                stage++;
                if (stage==1)
                {
                    fake.Count=3;
                    fake.Missing.Add(a.Bots["Asami"].Id);
                    var leave=Message(15,"");
                    leave["message"]!["left_chat_member"]=new JsonObject();
                    fake.Queue.Enqueue(leave);
                }
                if (stage==2) fake.Queue.Enqueue(Message(16,"@Mika hello"));
            }
            if (s=="sent") test.Cancel();
        });
        try { await liveHost.Listen(test.Token); } catch(OperationCanceledException) when (test.IsCancellationRequested) {}
        Check(stage==2 && !ct.IsCancellationRequested && draft.Listener=="Benny" && fake.Polled==a.Bots["Benny"].Id &&
            draft.Roles.SequenceEqual(new[]{"Benny","Mika"}),"live join, listener replacement and next reply");
        fake.Missing.Clear(); fake.Count=4;
        await other.Refresh(draft,ct);
        draft.Muted.Clear();
        draft.Roles = new(){"Asami","Benny"};
        draft.Listener="Asami";
        vault.Save("account",a);
    }

    sealed class Mcp(Fixture f) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            if(request.Method!=HttpMethod.Post) return new(HttpStatusCode.NoContent);
            var data=(await request.Content!.ReadFromJsonAsync<JsonNode>(ct))!;
            string method=(string)data["method"]!;
            if (data["id"]==null) return new(HttpStatusCode.Accepted);
            object result;
            if(method=="initialize") Interlocked.Increment(ref f.Starts);
            if(method=="initialize") result = new {protocolVersion="2025-06-18",capabilities=new {tools=new {}},serverInfo=new {name="fake",version="1"}};
            else if(method=="tools/list") result = new {tools=new[]{new {name="ask",inputSchema=new {type="object"}}}};
            else if(method=="tools/call" && (string?)data["params"]?["name"]=="prepare_image")
            {
                if ((string?)data["params"]?["arguments"]?["source"]!="upload") throw new ProbeError("Unexpected source");
                result=new {content=Array.Empty<object>(),structuredContent=new {
                    status="upload_required",image_id="photo-"+request.RequestUri!.Segments.Last(),max_bytes=4194304,
                    accepted_types=new[]{"image/jpeg"},upload_command="curl -F 'file=@<path>;filename=fixture-file'",
                    upload_url=f.BadUrl?"https://invalid.example/upload":"https://upload.imagedelivery.net/example"}};
            }
            else if(method=="tools/call" && (string?)data["params"]?["name"]=="ask")
            {
                f.ImageIds.Add((string?)data["params"]?["arguments"]?["image_id"]);
                f.Prompts.Add((string)data["params"]!["arguments"]!["text"]!);
                if(f.FailAsk){ f.FailAsk=false; return new(HttpStatusCode.InternalServerError); }
                if(f.JoinDuringAsk){ f.Count++; f.JoinDuringAsk=false; }
                string answer = f.Reply ?? f.Prompts.Count switch
                {
                    1 => "first\n\nsecond\n\nthird",
                    2 => "fourth\r\n\r\nfifth\r\n \r\nlast",
                    _ => request.RequestUri!.AbsolutePath.EndsWith("asami") ? "first<next>second" : "last"
                };
                result = new {content=new[]{new {type="text",text=answer}}, structuredContent=new {status="completed",text=answer}};
            }
            else throw new Exception("Unexpected MCP method " + method);
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new {jsonrpc="2.0",id=data["id"],result})};
        }
    }

    sealed class Fixture : HttpMessageHandler
    {
        public const string Manager="11111:offline_manager_credential";
        public bool Enabled,JoinDuringAsk,BadUrl;
        public int Downloads,Uploads;
        public List<string?> ImageIds=new();
        public string? Pending, Reply;
        public int Count=3, PhotoChecks, AvatarUploads;
        public long Polled;
        public HashSet<long> Missing = new();
        public List<string> Prompts=new(),Sent=new();
        public List<long> Senders=new(), Typing=new();
        public bool FailTyping, FailAsk;
        public int Starts;
        public Queue<JsonNode> Queue=new();
        readonly Dictionary<long,string> bots=new(){{11111,"mock_manager_bot"}};
        readonly HashSet<long> ready=new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            var uri=request.RequestUri!;
            if(uri.Host=="upload.imagedelivery.net" && request.Content is MultipartFormDataContent form)
            {
                var part=form.Single();
                if(part.Headers.ContentDisposition?.FileName?.Trim('"')!="fixture-file" || part.Headers.ContentType?.MediaType!="image/jpeg"
                    || request.Headers.Authorization!=null || (await part.ReadAsByteArrayAsync(ct)).Length!=12) throw new ProbeError("Unexpected multipart body");
                Uploads++;
                return new(HttpStatusCode.OK){Content=JsonContent.Create(new {success=true})};
            }
            if(request.Method==HttpMethod.Get && uri.AbsolutePath.StartsWith("/file/bot22222:") && uri.AbsolutePath.EndsWith("/photos/file_1.jpg"))
            {
                Downloads++;
                return new(HttpStatusCode.OK){Content=new ByteArrayContent(new byte[]{255,216,255,1,2,3,4,5,6,7,255,217})};
            }
            long id=long.Parse(uri.Segments[1][3..].Split(':')[0]);
            if (uri.Segments.Last()=="setMyProfilePhoto" && request.Content is MultipartFormDataContent && ready.Contains(id))
            {
                AvatarUploads++;
                return new(HttpStatusCode.OK){Content=JsonContent.Create(new {ok=true,result=true})};
            }
            var data=(await request.Content!.ReadFromJsonAsync<JsonNode>(ct))!;
            object result;
            switch(uri.Segments.Last())
            {
                case "getFile":
                    if ((string?)data["file_id"]!="large") throw new InvalidDataException();
                    result=new {file_path="photos/file_1.jpg"};break;
                case "getUserProfilePhotos": PhotoChecks++; result=new {total_count=0,photos=Array.Empty<object>()};break;
                case "getMe": result=new {id,username=bots[id],can_manage_bots=Enabled,can_join_groups=true,can_read_all_group_messages=ready.Contains(id)};break;
                case "getWebhookInfo": result=new {url=""};break;
                case "setMySettings":
                    if(id==11111) Enabled=(bool)data["can_manage_bots"]!;
                    else if ((bool)data["can_read_all_group_messages"]!) ready.Add(id);
                    result=true; break;
                case "getUpdates":
                    result=Array.Empty<object>();
                    if(id==11111 && Pending!=null)
                    {
                        long key=22221+bots.Count;
                        bots[key]=Pending;
                        result=new[]{new {update_id=key,managed_bot=new {bot=new {id=key,username=Pending},user=new {id=55555,is_bot=false}}}};
                        Pending=null;
                    }
                    else if (id!=11111 && (long)data["offset"]! != -1)
                    {
                        Polled=id;
                        if (Queue.Count>0) result=new[]{ Queue.Dequeue() };
                        else await Task.Delay(40,ct);
                    }
                    break;
                case "getManagedBotToken":result=(long)data["user_id"]!+":offline_bot_credential";break;
                case "getChat":result=new {id=-7878,type="group",title="Weekend café"};break;
                case "getChatMember":result=new {status=Missing.Contains(id)?"left":"member",user=new {id}};break;
                case "getChatAdministrators":result=new[]{new {status="creator",user=new {id=55555,is_bot=false}}};break;
                case "getChatMemberCount":result=Count;break;
                case "sendChatAction":
                    if ((string?)data["action"]=="typing" && (long?)data["chat_id"]==-7878) Typing.Add(id);
                    if (FailTyping) return new(HttpStatusCode.TooManyRequests);
                    result=true;break;
                case "sendMessage":Senders.Add(id);Sent.Add((string)data["text"]!);result=new {message_id=42};break;
                default:throw new Exception("Unexpected Telegram method");
            }
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new {ok=true,result})};
        }
    }
}

public partial class MainWindow
{
    internal void CheckManagerFooter(Action<bool,string> check)
    {
        if (!previewMode) throw new InvalidOperationException();
        Button ActionButton() => Actions.Children.OfType<Button>().Single();
        check((string)ActionButton().Content=="选择角色 →","cancel restores manager footer");
        bool busy=false;
        Run(ct =>
        {
            Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            busy = (string)ActionButton().Content=="キャンセル";
            return Task.CompletedTask;
        });
        check(busy && (string)ActionButton().Content=="コンパニオンへ →","busy footer stays exclusive across language changes");
        Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check((string)ActionButton().Content=="Companions →","English footer");
        ActionButton().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check(page==1 && (string)ActionButton().Content=="Group chat →","footer navigates to Companions");
        ActionButton().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        check(page==2 && Actions.Children.Count==1,"group chat retains start action");
        ShowStatus("verifying");
        Go(0);
        check(State.Text=="Ready" && (string)ActionButton().Content=="Companions →","leaving chat clears verification status");
    }

    internal void CheckLanguageSwitch(Action<bool,string> check, Action capture)
    {
        if (!previewMode) throw new InvalidOperationException();
        void Cycle() => Lang.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        bool live=false, ready=false, error=false, binding=false;
        Run(ct =>
        {
            Report("ask|Benny");
            Cycle();
            live = Lang.IsEnabled && !ct.IsCancellationRequested && listening && State.Text.Contains("Benny") &&
                State.Text.Contains("入力中") && Actions.Children.Count==2 &&
                (string)((Button)Actions.Children[1]).Content=="一時停止" &&
                Body.Children.OfType<Expander>().Single().IsExpanded;
            Cycle();
            Report("sent");
            Cycle();
            ready = State.Text=="就绪" && (string)((Button)Actions.Children[1]).Content=="暂停";
            capture();
            Report("error|Reauthorize Asami");
            Cycle();
            error = State.Text.Contains("Asami") && State.Text.Contains("認証") && !State.Text.Contains("夜聊");
            return Task.CompletedTask;
        },true);
        check(live && ready && error,"live language switch preserves controls, ready status and specific errors without group names");
        Run(ct =>
        {
            pairingCode="/bind example";
            Report("bind");
            Cycle();
            binding = Lang.IsEnabled && !ct.IsCancellationRequested && Hint.Text==pairingCode &&
                (string)((Button)Actions.Children[0]).Content=="Copy";
            return Task.CompletedTask;
        });
        check(binding,"switching language keeps the active pairing command and copy action");
    }
}
