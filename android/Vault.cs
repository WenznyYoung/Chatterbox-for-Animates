using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using System.Text;

namespace Chatterbox;

sealed class Vault(string folder)
{
    const string Alias = "Chatterbox.Mobile.v1";
    readonly object gate = new();

    static IKey Key(bool create)
    {
        using var keys = KeyStore.GetInstance("AndroidKeyStore")!;
        keys.Load(null);
        if (keys.GetKey(Alias, null) is IKey key) return key;
        if (!create) throw new CryptographicException();
        using var generator = KeyGenerator.GetInstance("AES","AndroidKeyStore")!;
        using var builder = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt);
        using var spec = builder.SetBlockModes("GCM")!.SetEncryptionPaddings("NoPadding")!.SetKeySize(256)!.Build()!;
        generator.Init(spec);
        return generator.GenerateKey()!;
    }

    string FileFor(string name)
    {
        if (name != "account" && !Animates.Roles.ContainsKey(name)) throw new InvalidDataException();
        return Path.Combine(folder, name + ".bin");
    }

    public T? Load<T>(string name) where T:class
    {
        lock (gate)
        {
            string path = FileFor(name);
            if (!File.Exists(path)) return null;
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length < 29) throw new InvalidDataException();
            using var cipher = Cipher.GetInstance("AES/GCM/NoPadding")!;
            using var iv = new GCMParameterSpec(128,bytes[..12]);
            using var key = Key(false);
            cipher.Init(Javax.Crypto.CipherMode.DecryptMode,key,iv);
            cipher.UpdateAAD(Encoding.UTF8.GetBytes(name));
            var raw = cipher.DoFinal(bytes,12,bytes.Length-12)!;
            try { return JsonSerializer.Deserialize<T>(raw) ?? throw new InvalidDataException(); }
            finally { CryptographicOperations.ZeroMemory(raw); }
        }
    }

    public void Save<T>(string name,T data)
    {
        lock (gate)
        {
            var path = FileFor(name);
            using var key = Key(true);
            using var cipher = Cipher.GetInstance("AES/GCM/NoPadding")!;
            cipher.Init(Javax.Crypto.CipherMode.EncryptMode,key);
            cipher.UpdateAAD(Encoding.UTF8.GetBytes(name));
            var raw = JsonSerializer.SerializeToUtf8Bytes(data);
            try
            {
                var bytes = cipher.DoFinal(raw)!;
                var iv = cipher.GetIV()!;
                if (iv.Length != 12) throw new CryptographicException();
                File.WriteAllBytes(path+".tmp", [..iv,..bytes]);
                File.Move(path+".tmp",path,true);
            }
            finally { CryptographicOperations.ZeroMemory(raw); }
        }
    }

    public void Forget(string name) { lock (gate) File.Delete(FileFor(name)); }
}
