using ModelContextProtocol.Authentication;

namespace Chatterbox;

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
