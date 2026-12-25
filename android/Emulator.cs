#if EMULATOR_CHECK
using Android.Views;
using Android.Widget;
using Android.Content;
using System.Net;
using System.Net.Http.Json;
using ModelContextProtocol.Authentication;
using System.Text;
namespace Chatterbox;

// Only synthetic accounts are used in the emulator build. Even MCP requests stay on the test runner.
sealed class Emulator() : DelegatingHandler(new SocketsHttpHandler { UseProxy=false, AllowAutoRedirect=false })
{
    static string? username;
    static bool created, bound;
    public static void Confirm(Uri uri)
    {
        if(!uri.AbsolutePath.StartsWith("/newbot/")) throw new InvalidOperationException();
        username=uri.Segments.Last();
    }

    public static async Task Grant(string name,CancellationToken ct)
    {
        await new Login(Program.Store,name).StoreTokensAsync(new TokenContainer {
            AccessToken="offline-credential", ClientId="offline-id", TokenType="Bearer",
            RefreshToken="offline-refresh", ObtainedAt=DateTimeOffset.UtcNow },ct);
    }

    static HttpResponseMessage Reply(object result) =>
        new(HttpStatusCode.OK) { Content=JsonContent.Create(new { ok=true,result }) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
    {
        var uri=request.RequestUri!;
        var method=uri.Host=="api.telegram.org" ? uri.Segments.Last() : "mcp";
        if (request.Method!=HttpMethod.Post) return new(HttpStatusCode.NoContent);
        var json=await request.Content!.ReadAsStringAsync(ct);
        bool manager=uri.AbsolutePath.Contains("bot11111:");
        if(method=="getMe") return manager ?
            Reply(new { id=11111,username="Chatterbox_demo_bot",can_manage_bots=true }) :
            Reply(new { id=22222,username,can_read_all_group_messages=true,can_join_groups=true });
        if(method=="getWebhookInfo") return Reply(new { url="" });
        if(method=="getManagedBotToken") return Reply("22222:offline_bot_credential");
        if(method=="getUpdates" && manager)
        {
            if(username==null || created) return Reply(Array.Empty<int>());
            created=true;
            return Reply(new[]{new { update_id=77,managed_bot=new { user=new { id=55555,is_bot=false },bot=new {id=22222,username} } }});
        }
        if(method=="getUpdates" && !bound && JsonNode.Parse(json)!["offset"]!.GetValue<int>()>=0)
        {
            var clipboard=(ClipboardManager)Android.App.Application.Context.GetSystemService(Context.ClipboardService)!;
            string? command=clipboard.PrimaryClip?.GetItemAt(0)?.Text;
            if(command==null || !command.StartsWith("/bind ")) throw new InvalidOperationException("Copy missing");
            bound=true;
            return Reply(new[]{new { update_id=88,message=new { message_id=88,date=DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                chat=new { id=-7878,type="group" },from=new { id=55555,is_bot=false },text=command } }});
        }
        using var copy=new HttpRequestMessage(HttpMethod.Post,"http://10.0.2.2:8765/"+method)
            { Content=new StringContent(json,Encoding.UTF8,"application/json") };
        try { return await base.SendAsync(copy,ct); }
        catch (HttpRequestException ex)
        {
            Android.Util.Log.Error("RelayCheck",$"{method} {ex.HttpRequestError} {ex.InnerException?.Message}");
            throw;
        }
    }
}

public sealed partial class MainActivity
{
    static IEnumerable<View> Children(ViewGroup container)
    {
        for(int i=0;i<container.ChildCount;i++)
        {
            var child=container.GetChildAt(i)!;
            yield return child;
            if(child is ViewGroup group) foreach(var nested in Children(group)) yield return nested;
        }
    }

    async Task ExerciseWizard()
    {
        try
        {
            async Task Click(string title)
            {
                for(int i=0;i<100;i++)
                {
                    await Task.Delay(100);
                    if(Children(root).OfType<Button>().FirstOrDefault(b=>b.Enabled && b.Text==title) is { } button)
                    {
                        button.PerformClick();
                        return;
                    }
                }
                throw new InvalidOperationException("Button missing "+title+" "+note);
            }
            async Task Shot(string name)
            {
                await Task.Delay(800);
                Android.Util.Log.Info("RelayCheck","SCREEN "+name);
                await Task.Delay(3800);
            }

            await Shot("manager");
            Children(root).OfType<EditText>().Single().Text="11111:offline_test_credential";
            await Click("Check token");
            await Click("Confirm and continue");
            await Shot("selection");
            await Click("Benny");
            await Click("Continue  ·  1");
            await Click("Authorize Benny");
            await Click("Create bot for Benny");
            await Shot("invite");
            await Click("Copy /bind command");
            await Click("Group settings");
            await Shot("settings");
            var smart=Children(root).OfType<CheckBox>().Single(c=>c.Text=="Smart order");
            smart.PerformClick();
            if(smart.Checked) throw new InvalidOperationException("Manual order failed");
            smart.PerformClick();
            await Click("Save changes");
            await Click("Bots and access");
            await Click("Nicknames");
            async Task AddAlias(string name)
            {
                Children(root).OfType<EditText>().Single().Text=name;
                await Click("+ Add nickname");
            }
            await AddAlias("Nixie");
            if(Children(root).OfType<EditText>().Single().Error==null) throw new InvalidOperationException("Name conflict");
            await AddAlias("Ben");
            await Click("×");
            if(Program.Profile.Nicknames.ContainsKey("Benny")) throw new InvalidOperationException("Remove nickname");
            await AddAlias("Ben");
            await Shot("nicknames");
            await Click("←  Back");
            await Click("←  Back");
            var saved=Program.Store.Load<Account>("account")!;
            if(!saved.NamesFor("Benny").SequenceEqual(["Benny","Ben"]) || !saved.Groups.Single().RandomOrder ||
               saved.Groups.Single().Id!=-7878 || saved.Owner!=55555 || !Program.Ready("Benny") ||
               saved.Bots["Benny"].Id!=22222) throw new InvalidOperationException("Restore failed");
            Android.Util.Log.Info("RelayCheck","PASS wizard and encrypted profile");
            await Click("Start listening");
            await Shot("listening");
        }
        catch(Exception e) { Android.Util.Log.Error("RelayCheck",e.ToString()); }
    }
}
#endif
