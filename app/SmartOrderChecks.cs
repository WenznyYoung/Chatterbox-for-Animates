using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;

namespace Chatterbox;

static partial class Smoke
{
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

    static void CheckNicknames(MainWindow window,Vault vault,Action capture)
    {
        IEnumerable<FrameworkElement> Walk(DependencyObject parent)
        {
            foreach(var child in LogicalTreeHelper.GetChildren(parent).OfType<FrameworkElement>())
            {
                yield return child;
                foreach(var nested in Walk(child)) yield return nested;
            }
        }
        void Click(string name) => Walk(window.Body).OfType<Button>().Single(b =>
            AutomationProperties.GetName(b)==name || b.Content as string==name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TextBox Field() => Walk(window.Body).OfType<TextBox>().Single();
        Account Saved() => vault.Load<Account>("account")!;
        Check(window.VersionText.Text.Trim()=="v"+Animates.AppVersion,"header displays build version");
        Click("Nixie · 昵称");
        var panel=window.Body.Children.OfType<StackPanel>().Single(p=>p.Visibility==Visibility.Visible && p.Children.OfType<WrapPanel>().Any());
        void Add() => Walk(panel).OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="添加昵称")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Add();
        foreach (var invalid in new[]{"   ","nIxIe","ASAMI","Nix,Nixy","@Nix"})
        {
            Field().Text=invalid;
            Click("添加");
        }
        Check(Saved().Nicknames.Count==0,"reject empty, reserved, duplicate and multi-value names");
        Field().Text="   Nix  ";
        Click("添加");
        Check(Saved().NameOwner("NIX")=="Nixie","nickname trimmed and stored in encrypted profile");
        Add();
        Field().Text="nix";
        Click("添加");
        Field().Text="小妮";
        Click("添加");
        Check(Saved().NamesFor("Nixie").SequenceEqual(["Nixie","Nix","小妮"]),"case-insensitive duplicates and Unicode tags");
        Add();
        Field().Text="Benny";
        Click("添加");
        capture();
        Click("取消");
        Click("移除昵称 小妮");
        Click("移除昵称 Nix");
        Check(Saved().NamesFor("Nixie").SequenceEqual(["Nixie"]) && !Saved().Nicknames.ContainsKey("Nixie"),
            "removal saves immediately without deleting the original name");
        Click("Nixie · 昵称");
    }
}
