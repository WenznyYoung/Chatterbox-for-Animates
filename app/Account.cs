using ModelContextProtocol.Authentication;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Chatterbox;

sealed record Bot(long Id, string Username, string Token);

sealed class Account
{
    public bool UseLocalAvatars { get; set; } = true;
    public bool LightMode { get; set; }
    public int Language { get; set; } = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch { "zh" => 1, "ja" => 2, _ => 0 };
    public Bot? Manager { get; set; }
    public long Owner { get; set; }
    public Dictionary<string, Bot> Bots { get; set; } = new();
    public Dictionary<string, string> Pending { get; set; } = new();
    public List<Group> Groups { get; set; } = new();
    public Dictionary<string,List<string>> Nicknames { get; set; } = new();

    public IEnumerable<string> NamesFor(string role) =>
        Nicknames.TryGetValue(role,out var names) ? names.Prepend(role) : [role];

    public string? NameOwner(string name) => Animates.Roles.Keys.FirstOrDefault(role =>
        NamesFor(role).Contains(name,StringComparer.OrdinalIgnoreCase));
}

sealed class Group
{
    public long Id { get; set; }
    public Guid Alias { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Nick { get; set; } = "User";
    public List<string> Roles { get; set; } = new();
    public HashSet<string> Muted { get; set; } = new();
    public string Listener { get; set; } = "";
    public bool RandomOrder { get; set; } = true;
    public bool SharePhotos { get; set; } = true;
    public bool Smart { get; set; } = true;
    public int Count { get; set; } = 10;
    public const int DefaultLimit = 10, MaxLimit = 20, DelayCeiling = 2000;
    int maxBubbles = DefaultLimit, minMs = 300, maxMs = 1000;
    public int MaxBubbles { get => maxBubbles; set => maxBubbles = Math.Clamp(value,1,MaxLimit); }
    public int MinDelayMs { get => minMs; set => minMs = Math.Clamp(value,0,DelayCeiling); }
    public int MaxDelayMs { get => maxMs; set => maxMs = Math.Clamp(value,0,DelayCeiling); }

    const string Intro = "Speak naturally as {role} with {user} and {others}. Respond in the language of the latest message. React to what others have said when relevant. Do not prefix your name or narrate for others. Keep private conversations confidential. ";
    internal const string LegacyDefault = Intro + "You can send one message or split your turn into up to three messages using <next> between them.";
    internal const string LimitDefault = Intro + "Send a single message or split your reply naturally using <next> between messages. Maximum messages per turn: {max}.";
    public const string Default = """
        Speak naturally as {role} with {user} and {others}.
        Respond in the language of the latest message.
        React to what others have said when relevant.
        Do not prefix your name or narrate for others.
        Keep private conversations confidential.

        Keep it casual and conversational, like texting in a group chat.
        Send a single message or use <next> to separate messages naturally.
        Usually 1–3 short messages are enough.
        Sometimes a single word or emoji is all you need.
        Write longer replies only when the conversation calls for it.
        """;
    string instructions = Default;
    // Upgrade only the verbatim built-in prompt. Leave customized instructions intact.
    public string Instructions
    {
        get => instructions;
        set => instructions = value is LegacyDefault or LimitDefault || string.IsNullOrWhiteSpace(value) ? Default : value;
    }
}

// All account data and per-character OAuth tokens stay in the current Windows profile.
sealed class Vault(string root)
{
    // Packaged launchers can virtualize LocalAppData. Use the same per-user path
    // regardless of whether the app was started from Explorer or a packaged host.
    public static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".chatterbox", "v1");

    public static Vault Open()
    {
        var legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chatterbox", "v1");
        var backup = Path.Combine(Path.GetDirectoryName(Home)!, "v1-backup");
        return Migrate(new Vault(backup).Has("account") ? backup : legacy, Home);
    }

    internal static Vault Migrate(string previous, string destination)
    {
        var current = new Vault(destination);
        // Never select a profile by timestamp. An intentional reset also leaves an account file.
        if (current.Has("account")) return current;
        var old = new Vault(previous);
        if (!old.Has("account")) return current;
        if (Directory.Exists(destination) && ((File.GetAttributes(destination) & FileAttributes.ReparsePoint) != 0 ||
            Directory.EnumerateFileSystemEntries(destination).Any()))
            throw new InvalidDataException("Profile destination is not empty.");
        var account = old.Load<Account>("account") ?? throw new InvalidDataException();
        var roles = Animates.Roles.Keys.Where(old.Has).ToArray();

        // Publish as one directory, retaining the originals and copying only encrypted files.
        var staging = destination + ".import-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(staging);
        var staged = new Vault(staging);
        foreach (string key in roles.Append("account"))
            File.Copy(old.FileFor(key), staged.FileFor(key), false);
        var check = staged.Load<Account>("account") ?? throw new InvalidDataException();
        if (check.Manager?.Id != account.Manager?.Id || check.Groups.Count != account.Groups.Count ||
            !check.Bots.Keys.ToHashSet().SetEquals(account.Bots.Keys)) throw new InvalidDataException();
        foreach (string role in roles)
            if (string.IsNullOrWhiteSpace(staged.Load<TokenContainer>(role)?.AccessToken))
                throw new InvalidDataException();
        if (Directory.Exists(destination)) Directory.Delete(destination, recursive:false);
        Directory.Move(staging, destination);
        return current;
    }
    readonly object gate = new();
    string FileFor(string key) => Path.Combine(root, key + ".bin");
    public bool Has(string key) => File.Exists(FileFor(key));
    public T? Load<T>(string key) where T: class
    {
        lock (gate)
        {
            if (!Has(key)) return null;
            var bytes = ProtectedData.Unprotect(File.ReadAllBytes(FileFor(key)), null, DataProtectionScope.CurrentUser);
            try { return JsonSerializer.Deserialize<T>(bytes) ?? throw new InvalidDataException(); }
            finally { CryptographicOperations.ZeroMemory(bytes); }
        }
    }

    public void Save<T>(string key, T data)
    {
        lock (gate)
        {
            Directory.CreateDirectory(root);
            var raw = JsonSerializer.SerializeToUtf8Bytes(data);
            try
            {
                var file = FileFor(key);
                File.WriteAllBytes(file + ".tmp", ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser));
                File.Move(file + ".tmp", file, true);
            }
            finally { CryptographicOperations.ZeroMemory(raw); }
        }
    }

    public void Forget(string key) { lock (gate) File.Delete(FileFor(key)); }
}

sealed class Login(Vault vault, string name, bool replacing = false) : ITokenCache
{
    // Interactive replacement starts empty. Cancellation must not destroy the previous login.
    TokenContainer? pending;

    public void Commit()
    {
        if (!replacing || string.IsNullOrEmpty(pending?.AccessToken)) throw new ProbeError("OAuth cache");
        vault.Save(name,pending);
    }

    public static bool CanRefresh(Vault vault, string name)
    {
        try { return !string.IsNullOrEmpty(vault.Load<TokenContainer>(name)?.RefreshToken); }
        catch (Exception ex) when (ex is CryptographicException or IOException or JsonException or InvalidDataException)
        {
            return false;
        }
    }

    public ValueTask<TokenContainer?> GetTokensAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return ValueTask.FromResult(replacing ? pending : vault.Load<TokenContainer>(name));
    }
    public ValueTask StoreTokensAsync(TokenContainer? tokens, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (replacing) pending = tokens;
        else if (tokens == null) vault.Forget(name);
        else vault.Save(name, tokens);
        return ValueTask.CompletedTask;
    }
}

sealed class Companion(Vault vault, Func<HttpMessageHandler>? mock = null, HttpClient? testUploads = null)
{
    // A role has one OAuth cache, even when it participates in several rooms.
    sealed class Slot
    {
        public readonly SemaphoreSlim Gate = new(1);
        public Animates.Connection? Connection;

        public async Task Close()
        {
            var old = Connection;
            Connection = null;
            if (old != null) await old.DisposeAsync();
        }
    }
    readonly Dictionary<string, Slot> slots = Animates.Roles.Keys.ToDictionary(name => name, _ => new Slot());

    async Task<McpClient> Open(string role, Slot slot, CancellationToken ct)
    {
        if (slot.Connection?.Client.Completion.IsCompleted == true) await slot.Close();
        slot.Connection ??= await Animates.Connect(role, new Login(vault,role), false, _ => {}, ct, mock?.Invoke());
        return slot.Connection.Client;
    }

    public async Task Warm(string role, CancellationToken ct)
    {
        var slot = slots[role];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            await slot.Gate.WaitAsync(timeout.Token);
            try { await Open(role,slot,timeout.Token); }
            finally { slot.Gate.Release(); }
        }
        catch (Exception) { /* Best effort. The first real request can connect normally. */ }
    }

    public Task Close() => Task.WhenAll(slots.Values.Select(async slot =>
    {
        await slot.Gate.WaitAsync();
        try { await slot.Close(); }
        finally { slot.Gate.Release(); }
    }));

    public async Task<string> Call(string role, string? prompt, CancellationToken ct, bool replaceLogin = false, ChatPhoto? photo = null)
    {
        var slot = slots[role];
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(prompt == null ? 300 : photo == null ? 100 : 155));
        var token = timeout.Token;
        await slot.Gate.WaitAsync(token);
        try
        {
            if (prompt == null)
            {
                await slot.Close();
                var login = new Login(vault,role,replaceLogin);
                var reply = await Animates.Use(role, login, true, _ => {}, async (client, t) =>
                {
                    var tools = await client.ListToolsAsync(cancellationToken: t);
                    if (!tools.Any(x=>x.Name == "ask")) throw new ProbeError("ask unavailable");
                    return role;
                }, token, mock?.Invoke());
                ct.ThrowIfCancellationRequested();
                if (replaceLogin) login.Commit();
                return reply;
            }
            var client = await Open(role,slot,token);
            var args = new Dictionary<string,object?> { ["text"] = prompt };
            if (photo != null) args["image_id"] = await photo.Upload(client,testUploads,token);
            token.ThrowIfCancellationRequested();
            var result = await client.CallToolAsync("ask",args,cancellationToken:token);
            if (result.IsError == true) throw new ProbeError(photo == null ? "ask failed" : "Animates · image request failed");
            var raw = result.StructuredContent?.GetRawText() ?? result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
            var data = JsonNode.Parse(raw ?? "{}");
            if ((string?)data?["status"] == "completed" && (string?)data?["text"] is string text && !string.IsNullOrWhiteSpace(text))
                return text.Trim();
            throw new ProbeError((string?)data?["reason"] switch
            {
                "image_unavailable" or "image_invalid" or "image_not_uploaded" or "image_too_large" or "vision_unavailable" => "Animates · image unavailable",
                "out_of_credits" => "Animates · out of credits",
                _ => (string?)data?["status"] switch
                {
                    "rate_limited" => "Animates · rate limited",
                    "paid_plan_required" => "Animates · paid plan required",
                    _ => "Animates · no text reply"
                }
            });
        }
        catch
        {
            // A failed ask may already have spent credits. Reconnect on the next message, never replay it.
            await slot.Close();
            throw;
        }
        finally { slot.Gate.Release(); }
    }
}
