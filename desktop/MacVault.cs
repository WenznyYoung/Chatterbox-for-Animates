using System.Runtime.InteropServices;
using System.Text;

namespace Chatterbox;

// The login keychain holds one random key, never a command-line argument.
// Each record has its own nonce. A record cannot be renamed to another role.
sealed class Vault(string folder, byte[] key)
{
    readonly object gate = new();
    string PathFor(string name)
    {
        if (name != "account" && !Animates.Roles.ContainsKey(name))
            throw new ArgumentException("Unknown profile entry");
        return Path.Combine(folder, name + ".bin");
    }

    public bool Has(string name) => File.Exists(PathFor(name));

    public T? Load<T>(string name) where T : class
    {
        lock (gate)
        {
            if (!Has(name)) return null;
            var bytes = File.ReadAllBytes(PathFor(name));
            if (bytes.Length < 29 || bytes[0] != 1) throw new InvalidDataException();
            var plain = new byte[bytes.Length - 29];
            try
            {
                using var aes = new AesGcm(key, 16);
                aes.Decrypt(bytes.AsSpan(1,12), bytes.AsSpan(29), bytes.AsSpan(13,16), plain, Encoding.UTF8.GetBytes(name));
                return JsonSerializer.Deserialize<T>(plain) ?? throw new InvalidDataException();
            }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
    }

    public void Save<T>(string name, T value)
    {
        lock (gate)
        {
            Directory.CreateDirectory(folder);
            var file = PathFor(name);
            var tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var plain = JsonSerializer.SerializeToUtf8Bytes(value);
            try
            {
                var bytes = new byte[29 + plain.Length];
                bytes[0] = 1;
                RandomNumberGenerator.Fill(bytes.AsSpan(1,12));
                using var aes = new AesGcm(key,16);
                aes.Encrypt(bytes.AsSpan(1,12), plain, bytes.AsSpan(29), bytes.AsSpan(13,16), Encoding.UTF8.GetBytes(name));
                var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
                if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                using (var stream = new FileStream(tmp,options)) { stream.Write(bytes); stream.Flush(true); }
                File.Move(tmp,file,true);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(plain);
                File.Delete(tmp);
            }
        }
    }

    public void Forget(string name) { lock (gate) File.Delete(PathFor(name)); }
}

// Use Security.framework directly. Fail closed on denial, lock or a missing
// previously used key. The macOS runner tests with a unique throwaway service.
static class MacKeychain
{
    const string Security = "/System/Library/Frameworks/Security.framework/Security";
    const string CF = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    static readonly nint sec = NativeLibrary.Load(Security);
    static readonly nint cf = NativeLibrary.Load(CF);
    static nint Symbol(nint lib, string name) => Marshal.ReadIntPtr(NativeLibrary.GetExport(lib,name));
    [DllImport(CF)] static extern nint CFDictionaryCreateMutable(nint alloc, nint capacity, nint keyCallbacks, nint valueCallbacks);
    [DllImport(CF)] static extern void CFDictionarySetValue(nint dict,nint key,nint value);
    [DllImport(CF)] static extern nint CFStringCreateWithCString(nint alloc, [MarshalAs(UnmanagedType.LPUTF8Str)] string str, uint encoding);
    [DllImport(CF)] static extern nint CFDataCreate(nint alloc,byte[] bytes,nint length);
    [DllImport(CF)] static extern nint CFDataGetBytePtr(nint data);
    [DllImport(CF)] static extern nint CFDataGetLength(nint data);
    [DllImport(CF)] static extern void CFRelease(nint value);
    [DllImport(Security)] static extern int SecItemCopyMatching(nint query,out nint result);
    [DllImport(Security)] static extern int SecItemAdd(nint values,nint result);
    [DllImport(Security)] static extern int SecItemDelete(nint query);

    sealed class Query : IDisposable
    {
        public readonly nint Handle = CFDictionaryCreateMutable(0,0,
            NativeLibrary.GetExport(cf,"kCFTypeDictionaryKeyCallBacks"),
            NativeLibrary.GetExport(cf,"kCFTypeDictionaryValueCallBacks"));
        public Query(string service)
        {
            Set("kSecClass", Symbol(sec,"kSecClassGenericPassword"));
            Store("kSecAttrService", CFStringCreateWithCString(0,service,0x08000100));
            Store("kSecAttrAccount", CFStringCreateWithCString(0,"Profile key",0x08000100));
        }
        public void Set(string name,nint value) => CFDictionarySetValue(Handle,Symbol(sec,name),value);
        public void Store(string name,nint owned) { Set(name,owned); CFRelease(owned); }
        public void Dispose() => CFRelease(Handle);
    }

    public static byte[] Open(string service,bool allowCreation)
    {
        using var query = new Query(service);
        query.Set("kSecReturnData",Symbol(cf,"kCFBooleanTrue"));
        int status = SecItemCopyMatching(query.Handle,out var result);
        if (status == 0)
        {
            try
            {
                if (CFDataGetLength(result) != 32) throw new CryptographicException("Keychain item length");
                byte[] key = new byte[32];
                Marshal.Copy(CFDataGetBytePtr(result),key,0,32);
                return key;
            }
            finally { CFRelease(result); }
        }
        if (status != -25300 || !allowCreation) throw new CryptographicException($"Keychain read ({status})");
        using var insert = new Query(service);
        var created = RandomNumberGenerator.GetBytes(32);
        insert.Store("kSecValueData",CFDataCreate(0,created,created.Length));
        status = SecItemAdd(insert.Handle,0);
        if (status == 0) return created;
        CryptographicOperations.ZeroMemory(created);
        throw new CryptographicException($"Keychain write ({status})");
    }

    internal static void RoundTrip()
    {
        string service = "io.github.wenznyyoung.chatterbox.test." + Guid.NewGuid().ToString("N");
        byte[] original = Open(service,true);
        try
        {
            byte[] copy = Open(service,false);
            bool match = CryptographicOperations.FixedTimeEquals(original,copy);
            CryptographicOperations.ZeroMemory(copy);
            if (!match) throw new InvalidDataException("Keychain round trip failed");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(original);
            using var query = new Query(service);
            if (SecItemDelete(query.Handle) != 0) throw new InvalidOperationException("Keychain test cleanup failed");
        }
    }
}
