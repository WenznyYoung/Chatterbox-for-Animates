using ModelContextProtocol.Authentication;

namespace Chatterbox;

static partial class Smoke
{
    static void TestMigration(string source)
    {
        var target = Path.Combine(source, "new-home", "v1");
        var legacy = new Vault(source);
        var original = legacy.Load<Account>("account")!;
        var migrated = Vault.Migrate(source, target);
        var restored = migrated.Load<Account>("account")!;
        Check(restored.Manager?.Id == original.Manager?.Id &&
            restored.Groups.Single().Alias == original.Groups.Single().Alias &&
            restored.Bots.Count == 3 && restored.Bots.Keys.All(role =>
                migrated.Load<TokenContainer>(role) != null && legacy.Has(role)),
            "migration preserves bots, group and encrypted authorizations");
        restored.Language = 2;
        migrated.Save("account",restored);
        Check(Vault.Migrate(source, target).Load<Account>("account")?.Language == 2,
            "relaunch leaves current settings intact");
        migrated.Save("account",new Account());
        Check(Vault.Migrate(source,target).Load<Account>("account")?.Manager == null,
            "reset does not reimport the legacy profile");
        var other = Path.Combine(source,"incomplete");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other,"Asami.bin"),"test");
        try { Vault.Migrate(source,other); throw new Exception("Conflict must not be overwritten"); }
        catch (InvalidDataException) { Check(!new Vault(other).Has("account"),"partial destination protected"); }
    }
}
