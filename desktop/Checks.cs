using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using ModelContextProtocol.Authentication;

namespace Chatterbox;

static partial class Smoke
{
    static readonly List<string> trace = new();
    static void Check(bool ok, string name)
    {
        if (!ok) throw new InvalidOperationException(name);
        trace.Add("PASS "+name);
    }

    public static int Run()
    {
        var folder = Path.Combine(Path.GetTempPath(),"Chatterbox-core-"+Guid.NewGuid().ToString("N"));
        byte[] key = RandomNumberGenerator.GetBytes(32);
        try
        {
            var vault = new Vault(folder,key);
            CheckRenewal(vault).GetAwaiter().GetResult();
            Test(vault).GetAwaiter().GetResult();
            var restored = new Vault(folder,key).Load<Account>("account");
            Check(restored?.Groups.Count == 1 && restored.Bots.Count == 3, "encrypted profile reopens");
            try
            {
                _ = new Vault(folder,RandomNumberGenerator.GetBytes(32)).Load<Account>("account");
                throw new InvalidOperationException("Wrong key accepted");
            }
            catch (CryptographicException) { Check(true,"wrong key rejected"); }
            var record = Path.Combine(folder,"account.bin");
            var data = File.ReadAllBytes(record);
            data[^1] ^= 1;
            File.WriteAllBytes(record,data);
            try
            {
                _ = vault.Load<Account>("account");
                throw new InvalidOperationException("Corrupt record accepted");
            }
            catch (CryptographicException) { Check(true,"tampered profile rejected"); }
            foreach (string item in trace) Console.WriteLine(item);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            if (Directory.Exists(folder)) Directory.Delete(folder,true);
        }
    }
}

sealed partial class ChatWindow
{
    internal void RenderChecks(string folder)
    {
        void Shot(string pageName)
        {
            UpdateLayout();
            var view = (Control)Content!;
            if (view.Bounds.Width < 600 || view.Bounds.Height < 400) throw new InvalidOperationException("Layout");
            using var image = new RenderTargetBitmap(new PixelSize((int)view.Bounds.Width,(int)view.Bounds.Height));
            image.Render(view);
            image.Save(Path.Combine(folder,pageName+".png"),PngBitmapEncoderOptions.Default);
            Console.WriteLine("PASS "+pageName);
        }
        if (account.Manager != null) throw new InvalidOperationException("Expected empty synthetic profile");
        account.Language = 0;
        account.LightMode = true;
        Draw();
        Shot("01-manager");
        account.Manager = new Bot(1,"sample_manager_bot","synthetic");
        vault.Save("Benny",new TokenContainer{AccessToken="example",RefreshToken="mock",TokenType="Bearer",ObtainedAt=DateTimeOffset.UtcNow});
        page = 1;
        Draw();
        editingRole="Benny";
        account.SaveNicknames("Benny",["Ben"],Save);
        Draw();
        Shot("02-companions");
        if(vault.Load<Account>("account")?.NameOwner("ben")!="Benny") throw new InvalidOperationException("Nickname persistence");
        editingRole=null;
        vault.Save("Asami",new TokenContainer{AccessToken="example",RefreshToken="mock",TokenType="Bearer",ObtainedAt=DateTimeOffset.UtcNow});
        account.Bots.Add("Asami",new Bot(2,"Asami_k7m2q9_bot","mock"));
        account.Bots.Add("Benny",new Bot(3,"Benny_b3n8y1_bot","mock"));
        selected.UnionWith(account.Bots.Keys);
        page = 2;
        account.Language = 2;
        Draw();
        Shot("03-pair-ja");
        using (active = new CancellationTokenSource())
        {
            Draw();
            foreach (bool binding in new[]{false,true})
            {
                creating = binding ? null : "Asami";
                pairing = binding ? "/bind synthetic" : null;
                Footer();
                UpdateLayout();
                if (bottom.Parent != Content || actions.Children.Count != 2 || !bottom.IsEffectivelyVisible)
                    throw new InvalidOperationException("Missing retry and cancel controls");
            }
            Console.WriteLine("PASS creation and pairing controls stay visible");
        }
        active=null;
        creating=pairing=null;
        account.Groups.Add(new Group {Id=-55,Title="Weekend café",Roles=new(){"Asami","Benny"},Listener="Asami"});
        current = account.Groups[0];
        account.Language = 0;
        account.LightMode = false;
        Draw();
        Shot("04-chat");
        account.Language = 1;
        account.LightMode = true;
        expanded = true;
        Draw();
        Shot("05-settings-zh");
        account.Language = 2;
        editing = true;
        Draw();
        Shot("06-members-ja");
        if (Directory.GetFiles(folder,"*.png").Length < 6) throw new InvalidOperationException("Missing preview screenshots");
    }
}
