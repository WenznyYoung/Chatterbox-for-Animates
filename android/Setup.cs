namespace Chatterbox;

sealed record Setup(long Manager, long Owner, Dictionary<string,long> Bots, List<Setup.Room> Groups)
{
    public sealed record Room(long Id, Guid Alias, List<string> Roles, string Listener, HashSet<string> Muted, bool RandomOrder, bool SharePhotos);

    public async Task<Account> Connect(string token, CancellationToken ct)
    {
        if (Owner <= 0 || Manager <= 0 || Groups.Count == 0 || Bots.Count == 0 ||
            Bots.Keys.Any(k=>!Animates.Roles.ContainsKey(k)) || Bots.Values.Distinct().Count()!=Bots.Count ||
            Groups.Any(g => g.Id >= 0 || g.Alias == Guid.Empty || !g.Roles.Contains(g.Listener) ||
                g.Roles.Distinct().Count()!=g.Roles.Count || !g.Roles.All(Bots.ContainsKey)))
            throw new ProbeError("Invalid profile");

        var api = new Telegram(Program.Http, "");
        var me = await api.Call(token, "getMe", new {}, ct);
        if ((long?)me["id"] != Manager) throw new ProbeError("Wrong manager");
        if (Groups.Select(g=>g.Id).Distinct().Count()!=Groups.Count ||
            Groups.Any(g=>g.Muted==null || !g.Muted.IsSubsetOf(g.Roles)) ||
            (string?)me["username"] is not string managerName) throw new ProbeError("Invalid profile");
        var account = new Account { Owner=Owner, Manager=new Bot(Manager,managerName,token) };
        foreach (var (role,id) in Bots)
        {
            var child = (string)(await api.Call(token,"getManagedBotToken", new { user_id=id }, ct))!;
            var bot = await api.Call(child,"getMe",new {},ct);
            if ((long?)bot["id"] != id || (bool?)bot["can_read_all_group_messages"] != true ||
                (string?)bot["username"] is not string name ||
                !string.IsNullOrEmpty((string?)(await api.Call(child,"getWebhookInfo",new {},ct))["url"]))
                throw new ProbeError("Check bot");
            account.Bots.Add(role, new Bot(id,name,child));
        }
        foreach (var room in Groups)
            account.Groups.Add(new Group { Id=room.Id, Alias=room.Alias, Listener=room.Listener, Roles=room.Roles,
                Muted=room.Muted, RandomOrder=room.RandomOrder, SharePhotos=room.SharePhotos });
        return account;
    }
}
