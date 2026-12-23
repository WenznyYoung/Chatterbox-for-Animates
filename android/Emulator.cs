#if EMULATOR_CHECK
using System.Net;
using System.Text;
namespace Chatterbox;

// Only synthetic accounts are used in the emulator build. Even MCP requests stay on the test runner.
sealed class Emulator() : DelegatingHandler(new SocketsHttpHandler { UseProxy=false, AllowAutoRedirect=false })
{
    public static Account Create(Vault vault)
    {
        var account = new Account { Owner=55555 };
        account.Bots.Add("Benny",new Bot(22222,"Benny_test_bot","22222:offline_bot_credential"));
        account.Groups.Add(new Group { Id=-7878, Roles=["Benny"], Listener="Benny" });
        vault.Save("account",account);
        return vault.Load<Account>("account")!;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
    {
        var uri=request.RequestUri!;
        var method=uri.Host=="api.telegram.org" ? uri.Segments.Last() : "mcp";
        if (request.Method!=HttpMethod.Post) return new(HttpStatusCode.NoContent);
        var json=await request.Content!.ReadAsStringAsync(ct);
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
#endif
