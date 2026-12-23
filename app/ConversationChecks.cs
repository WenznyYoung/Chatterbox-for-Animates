using System.Net;
using System.Net.Http.Json;
using ModelContextProtocol.Authentication;

namespace Chatterbox;

static partial class Smoke
{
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
        using var timer = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var ct = timer.Token;
        await g.Setup(Fixture.Manager, _=>true,ct);
        Check(a.Manager?.Username=="mock_manager_bot" && fake.Enabled,"dedicated manager");
        foreach (var role in new[]{"Asami","Benny"})
        {
            var login = new Login(vault,role);
            await login.StoreTokensAsync(new TokenContainer { AccessToken = "offline-credential", ClientId="offline-id",
                TokenType="Bearer", RefreshToken="offline-refresh", ObtainedAt=DateTimeOffset.UtcNow },ct);
            var token = await new Login(vault,role).GetTokensAsync(ct);
            Check(token?.ClientId=="offline-id" && token.RefreshToken=="offline-refresh","protected login round trip " + role);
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
        var room = new Conversation(a,draft,g,companion,trace.Add);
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
        room.Accept(Message(3,"again"),ct);
        await room.Current;
        Check(new[]{"fourth","fifth","last"}.All(text => fake.Prompts[2].Contains(text)) && !fake.Prompts[2].Contains("second"),"unseen bubbles only across rounds");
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
            if(method=="initialize") result = new {protocolVersion="2025-06-18",capabilities=new {tools=new {}},serverInfo=new {name="fake",version="1"}};
            else if(method=="tools/list") result = new {tools=new[]{new {name="ask",inputSchema=new {type="object"}}}};
            else if(method=="tools/call" && (string?)data["params"]?["name"]=="ask")
            {
                f.Prompts.Add((string)data["params"]!["arguments"]!["text"]!);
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
        public bool Enabled,JoinDuringAsk;
        public string? Pending, Reply;
        public int Count=3, PhotoChecks, AvatarUploads;
        public long Polled;
        public HashSet<long> Missing = new();
        public List<string> Prompts=new(),Sent=new();
        public List<long> Senders=new();
        public Queue<JsonNode> Queue=new();
        readonly Dictionary<long,string> bots=new(){{11111,"mock_manager_bot"}};
        readonly HashSet<long> ready=new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            var uri=request.RequestUri!;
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
                case "sendMessage":Senders.Add(id);Sent.Add((string)data["text"]!);result=new {message_id=42};break;
                default:throw new Exception("Unexpected Telegram method");
            }
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new {ok=true,result})};
        }
    }
}
