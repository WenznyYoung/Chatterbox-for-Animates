using System.Text.RegularExpressions;

namespace Chatterbox;

enum PhotoResult { Skipped, Existing, Uploaded, Failed }

interface IAvatarSource
{
    Task<PhotoResult> Fill(Account account, string name, HttpClient http, CancellationToken ct);
}

sealed class Gateway(Account account, HttpClient http, Action save)
{
    readonly Telegram api = new(http, "");
    Task<JsonNode> Call(Bot bot, string method, object args, CancellationToken ct) => api.Call(bot.Token, method, args, ct);
    static Bot Identity(JsonNode node, string token)
    {
        if ((long?)node["id"] is not long id || id <= 0 || (string?)node["username"] is not string name ||
            !Regex.IsMatch(name, @"\A[A-Za-z0-9_]{5,32}\z")) throw new ProbeError("Telegram · invalid bot");
        return new Bot(id, name, token);
    }

    public async Task Setup(string token, Func<string, bool> confirm, CancellationToken ct)
    {
        var info = await api.Call(token, "getMe", new {}, ct);
        var manager = Identity(info, token);
        if (account.Manager != null && account.Manager.Id != manager.Id)
            throw new ProbeError("Use the original Manager Bot or reset Chatterbox.");
        var hook = await Call(manager, "getWebhookInfo", new {}, ct);
        if (!string.IsNullOrEmpty((string?)hook["url"])) throw new ProbeError("Webhook · use a dedicated Manager Bot");
        if (!confirm(manager.Username)) throw new OperationCanceledException();
        if ((bool?)info["can_manage_bots"] != true)
        {
            await Call(manager, "setMySettings", new { can_manage_bots = true }, ct);
            if ((bool?)(await Call(manager,"getMe",new {},ct))["can_manage_bots"] != true)
                throw new ProbeError("BotFather → Bot Management Mode");
        }
        account.Manager = manager;
        save();
    }

    public Uri Suggest(string name, bool replace)
    {
        if (account.Bots.ContainsKey(name)) throw new ProbeError("Already connected");
        if (replace || !account.Pending.TryGetValue(name, out var username))
        {
            username = Telegram.NewUsername(name);
            account.Pending[name] = username;
            save();
        }
        return new Uri($"https://t.me/newbot/{account.Manager!.Username}/{username}?name={name}");
    }

    // Match only a locally initiated creation. Preserve other pending Companion events before acknowledging.
    public async Task<PhotoResult> Create(string name, Action<Uri> open, CancellationToken ct, IAvatarSource? avatars = null)
    {
        if (account.Bots.ContainsKey(name)) throw new ProbeError("Already connected");
        var manager = account.Manager!;
        long offset = 0;
        bool opened = false;
        while (!account.Bots.ContainsKey(name))
        {
            var events = await Call(manager, "getUpdates", new { offset, timeout = opened ? 15 : 0, allowed_updates = new[]{"managed_bot"} }, ct);
            foreach (var update in events.AsArray())
            {
                var ev = update!["managed_bot"];
                if (ev?["bot"] is JsonNode child && (long?)ev["user"]?["id"] is long user && user > 0 &&
                    ev["user"]?["is_bot"]?.GetValue<bool>() == false)
                {
                    var bot = Identity(child, "");
                    var role = account.Pending.FirstOrDefault(x => string.Equals(x.Value, bot.Username, StringComparison.OrdinalIgnoreCase)).Key;
                    if (role != null && (account.Owner == 0 || account.Owner == user))
                    {
                        account.Owner = user;
                        account.Bots[role] = bot;
                        account.Pending.Remove(role);
                        save();
                    }
                    else if (role != null) throw new ProbeError("Use the same Telegram account for all Companions.");
                }
                offset = (long)update["update_id"]! + 1;
            }
            if (account.Bots.ContainsKey(name)) break;
            if (!opened && events.AsArray().Count == 0)
            {
                open(Suggest(name, false));
                opened = true;
            }
        }
        if (offset > 0) await Call(manager, "getUpdates", new { offset, timeout = 0, limit = 1, allowed_updates = new[]{"managed_bot"} }, ct);
        await Configure(name, ct);
        // Optional upload is confined to creation, never startup, token checks or reconnects.
        return avatars == null ? PhotoResult.Skipped : await avatars.Fill(account,name,http,ct);
    }

    public async Task Configure(string name, CancellationToken ct)
    {
        var stored = account.Bots[name];
        string token = (string)(await Call(account.Manager!, "getManagedBotToken", new { user_id = stored.Id }, ct))!;
        var me = await api.Call(token, "getMe", new {}, ct);
        var current = Identity(me, token);
        if (current.Id != stored.Id || !current.Username.Equals(stored.Username, StringComparison.OrdinalIgnoreCase))
            throw new ProbeError("Telegram · bot identity mismatch");
        if (!string.IsNullOrEmpty((string?)(await Call(current, "getWebhookInfo", new {}, ct))["url"]))
            throw new ProbeError("Telegram · webhook active");
        if ((bool?)me["can_read_all_group_messages"] != true || (bool?)me["can_join_groups"] != true)
        {
            await Call(current, "setMySettings", new { can_join_groups = true, can_read_all_group_messages = true }, ct);
            me = await Call(current, "getMe", new {}, ct);
            if ((bool?)me["can_read_all_group_messages"] != true || (bool?)me["can_join_groups"] != true)
                throw new ProbeError("BotFather → Allow Groups ON · Group Privacy OFF");
        }
        account.Bots[name] = current;
        save();
    }

    public async Task<JsonArray> Updates(string role, long offset, int timeout, CancellationToken ct) =>
        (await Call(account.Bots[role], "getUpdates", new { offset, timeout, allowed_updates = new[]{"message","my_chat_member"} }, ct)).AsArray();

    public PrivateRoom Policy(Group group) => new(group.Id, group.Alias, account.Owner, group.Nick,
        group.Roles.ToDictionary(x => account.Bots[x].Id, x => x));

    // Telegram doesn't expose a complete member list. Probe known bots as themselves,
    // then verify a temporary roster against the owner and total count before committing.
    public async Task<Group> Discover(Group group, CancellationToken ct)
    {
        var names = group.Roles.Concat(account.Bots.Keys).Distinct()
            .Where(n => account.Bots.TryGetValue(n, out var b) && b.Token.Length > 0).ToArray();
        var checks = names.Select(async name =>
        {
            var bot = account.Bots[name];
            try
            {
                var m = await Call(bot, "getChatMember", new { chat_id = group.Id, user_id = bot.Id }, ct);
                return (long?)m["user"]?["id"] == bot.Id && (string?)m["status"] is "administrator" or "member";
            }
            catch (ProbeError e) when (e.Message.Contains("HTTP 400.") || e.Message.Contains("HTTP 403."))
            {
                return false; // Not a member or inaccessible. Verify rejects any unaccounted participant.
            }
        });
        var present = await Task.WhenAll(checks);
        var roles = names.Where((_,i) => present[i]).ToList();
        if (roles.Count == 0) throw new ProbeError("Private · no known bots in the group");
        var candidate = new Group
        {
            Id = group.Id, Alias = group.Alias, Nick = group.Nick, Roles = roles,
            Listener = roles.Contains(group.Listener) ? group.Listener : roles[0]
        };
        await Verify(candidate,ct);
        return candidate;
    }

    public void SaveRoster() => save();

    public async Task<int> MemberCount(Group group,CancellationToken ct) =>
        (int)(await Call(account.Bots[group.Listener], "getChatMemberCount", new { chat_id = group.Id }, ct))!;

    public async Task<RoomCheck> Verify(Group group, CancellationToken ct)
    {
        try { return await CheckRoster(group,ct); }
        catch (HttpRequestException) when (OperatingSystem.IsAndroid() && !ct.IsCancellationRequested)
        {
            // Mobile network changes may reset reads. Require a complete new check before any delivery.
            await Task.Delay(1000,ct);
            return await CheckRoster(group,ct);
        }
    }

    async Task<RoomCheck> CheckRoster(Group group, CancellationToken ct)
    {
        var leader = account.Bots[group.Listener];
        long chat_id = group.Id;
        var info = Call(leader, "getChat", new { chat_id }, ct);
        var count = MemberCount(group,ct);
        // Each bot confirms its own membership. No bot needs admin rights to inspect other users.
        var ownerCheck = Call(leader, "getChatAdministrators", new { chat_id }, ct);
        var members = group.Roles.Select(async name =>
        {
            var bot = account.Bots[name];
            var m = await Call(bot, "getChatMember", new { chat_id, user_id = bot.Id }, ct);
            if ((long?)m["user"]?["id"] != bot.Id || (string?)m["status"] is not ("administrator" or "member"))
                throw new ProbeError(name + " · check group membership");
            return bot.Id;
        }).ToArray();
        await Task.WhenAll(members.Cast<Task>().Append(ownerCheck).Append(info).Append(count));
        var chat = info.Result;
        if ((long?)chat["id"] != chat_id || (string?)chat["type"] is not ("group" or "supergroup") ||
            chat["username"] != null || chat["active_usernames"] is JsonArray { Count: > 0 } ||
            chat["linked_chat_id"] != null || (bool?)chat["is_forum"] == true)
            throw new ProbeError("Private group only · no public link, channel or forum");
        var confirmed = members.Select(x => x.Result).ToHashSet();
        if (ownerCheck.Result.AsArray().Any(m => (long?)m?["user"]?["id"] == account.Owner &&
            (string?)m?["status"] is "creator" or "administrator" && (bool?)m?["user"]?["is_bot"] == false))
            confirmed.Add(account.Owner);
        var check = new RoomCheck(chat_id, true, count.Result, confirmed);
        if (!Policy(group).CanDeliver(check)) throw new ProbeError("Private · verify owner and selected bots only");
        group.Title = (string?)chat["title"] ?? "Private";
        return check;
    }

    public async Task<ChatPhoto> Download(string role, string fileId, CancellationToken ct)
    {
        var bot = account.Bots[role];
        var file = await Call(bot,"getFile",new { file_id=fileId },ct);
        return await ChatPhoto.Read(http,bot,file,ct);
    }

    public async Task Typing(string name, long chat, CancellationToken ct)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(4));
            do
            {
                await Call(account.Bots[name], "sendChatAction", new { chat_id = chat, action = "typing" }, ct);
            } while (await timer.WaitForNextTickAsync(ct));
        }
        catch (Exception) { /* A missing typing indicator must never block a reply. */ }
    }

    public async Task Send(string name, long chat, string text, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await Call(account.Bots[name], "sendMessage", new { chat_id = chat, text, link_preview_options = new { is_disabled = true } }, ct);
    }
}
