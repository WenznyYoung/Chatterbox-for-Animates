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

    static void CheckSmartOrder(Vault vault)
    {
        var account = JsonSerializer.Deserialize<Account>("""{"Groups":[{"RandomOrder":true},{"RandomOrder":false}]}""")!;
        var group = account.Groups[0];
        group.Roles=["Asami","Benny","Nixie"];
        foreach (var name in group.Roles)
            account.Bots.Add(name,new Bot(account.Bots.Count+1,name+"_mock_bot",""));
        Check(group.RandomOrder && !account.Groups[1].RandomOrder && account.NamesFor("Nixie").SequenceEqual(["Nixie"]),
            "old profiles preserve both order choices and default to canonical names");
        account.Nicknames["Nixie"]=["Nix","Little Nix","小妮","N.x"];
        account.Nicknames["Benny"]=["Ben"];
        using var http = new HttpClient(new Fixture());
        var room=new Conversation(account,group,new Gateway(account,http,()=>{}),new Companion(vault),_=>{});
        string[] Order(string text,long? reply=null) => room.Speakers(text,reply);
        Check(Order("So nIX, Benny and Nixie?").SequenceEqual(["Nixie","Benny","Asami"]) &&
            Order("Ben, ASAMI and Nix").SequenceEqual(["Benny","Asami","Nixie"]) &&
            Order("Nixie, Asami").SequenceEqual(["Nixie","Asami","Benny"]),
            "smart order uses first mention, ignores case and deduplicates aliases");
        Check(Order("annix nixing ben_2 ben2 Nax Asami Benny Nixie").SequenceEqual(group.Roles) &&
            Order("N.x! Ben").First()=="Nixie" && Order("小妮，Benny").First()=="Nixie",
            "whole words, literal punctuation and Unicode nicknames");
        Check(Order("Nix @Benny",1).SequenceEqual(["Benny"]) &&
            Order("Ben @Nixie_mock_bot").SequenceEqual(["Nixie"]) &&
            Order("Nix, over here",2).SequenceEqual(["Benny"]),
            "direct mentions and replies outrank plain names");
        group.Muted.Add("Nixie");
        Check(Order("Nix, Ben!").SequenceEqual(["Benny","Asami"]) &&
            Order("@Nixie Benny").Length==0 && Order("Asami",3).Length==0,
            "muted names are ignored and muted targets stay silent");
        group.Muted.Clear();
        group.RandomOrder=false;
        Check(Order("Nix! Ben").SequenceEqual(["Asami","Benny","Nixie"]) &&
            Order("@Benny Nix").SequenceEqual(["Benny"]),"manual order ignores name priority");
        group.RandomOrder=true;
        group.Roles.Remove("Nixie");
        Check(Order("So Nix, Ben?").SequenceEqual(["Benny","Asami"]),"names from another group do not add speakers");
    }

    static async Task Test(Vault vault)
    {
        CheckSmartOrder(vault);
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
