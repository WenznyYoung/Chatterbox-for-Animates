using System.Net;
using System.Net.Http.Json;
using System.Web;
using ModelContextProtocol.Authentication;

namespace Chatterbox;

static partial class Smoke
{
    static async Task CheckRenewal(Vault vault)
    {
        const string name = "Asami";
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var ct = timeout.Token;
        var fake = new RenewalServer();
        var cache = new Login(vault,name);
        string? scopes = null;
        try
        {
            await Animates.Use(name,cache,true,_=>{},(_,_)=>Task.FromResult(""),ct,fake, uri =>
            {
                scopes = HttpUtility.ParseQueryString(uri.Query)["scope"];
                throw new ProbeError("Cancelled test login");
            });
        }
        catch (ProbeError) when (scopes != null) {}
        Check(scopes?.Split(' ').ToHashSet().SetEquals(new[]{"mcp:connect:asami","mcp:ask","offline_access"}) == true,
            "browser consent requests only this Companion, ask and offline access");
        Check(fake.UsesRefreshGrant,"registration supports refresh tokens");

        await cache.StoreTokensAsync(new TokenContainer {
            AccessToken="expired", RefreshToken="original", TokenType="Bearer",
            ClientId="offline-client", TokenEndpointAuthMethod="none", Scope=scopes,
            AuthorizationServer=RenewalServer.Issuer, ExpiresIn=3600,
            ObtainedAt=DateTimeOffset.UtcNow.AddHours(-2)
        },ct);
        var replacement = new Login(vault,name,true);
        Check(await replacement.GetTokensAsync(ct)==null, "reauthorization requests fresh consent");
        await replacement.StoreTokensAsync(null,ct);
        Check(Login.CanRefresh(vault,name),"cancelled login keeps previous grant");

        var companion = new Companion(vault,()=>new RenewalServer());
        Check(await companion.Call(name,null,ct)==name &&
            (await cache.GetTokensAsync(ct))?.RefreshToken=="rotated",
            "expired MCP access refreshes after restart and persists rotated token");
        vault.Forget(name);
    }

    sealed class RenewalServer : HttpMessageHandler
    {
        public const string Issuer = "https://api.animates.ai/api/auth";
        const string Resource = "https://mcp.animates.ai/mcp/asami";
        public bool UsesRefreshGrant;
        static HttpResponseMessage Json(object value, HttpStatusCode status=HttpStatusCode.OK)
            => new(status) {Content=JsonContent.Create(value)};

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            var uri = req.RequestUri!;
            string path = uri.AbsolutePath;
            string[] scopes={"mcp:connect:asami","mcp:ask","mcp:say","mcp:events","offline_access"};
            if(path.StartsWith("/.well-known/oauth-protected-resource"))
                return Json(new {resource=Resource,authorization_servers=new[]{Issuer},scopes_supported=scopes});
            if(path.StartsWith("/.well-known/"))
                return Json(new {issuer=Issuer,authorization_endpoint=Issuer+"/oauth2/authorize",
                    token_endpoint=Issuer+"/oauth2/token",registration_endpoint=Issuer+"/oauth2/register",
                    scopes_supported=scopes, code_challenge_methods_supported=new[]{"S256"},
                    grant_types_supported=new[]{"authorization_code","refresh_token"},
                    response_types_supported=new[]{"code"},token_endpoint_auth_methods_supported=new[]{"none"}});
            if(path.EndsWith("/register"))
            {
                var data=await req.Content!.ReadFromJsonAsync<JsonNode>(ct);
                UsesRefreshGrant=data!["grant_types"]?.AsArray().Any(x=>(string?)x=="refresh_token")==true;
                return Json(new {client_id="offline-client",token_endpoint_auth_method="none",
                    redirect_uris=data["redirect_uris"],grant_types=new[]{"authorization_code","refresh_token"}},HttpStatusCode.Created);
            }
            if(path.EndsWith("/token"))
            {
                var form=HttpUtility.ParseQueryString(await req.Content!.ReadAsStringAsync(ct));
                if(form["grant_type"]!="refresh_token" || form["refresh_token"]!="original" || form["client_id"]!="offline-client")
                    throw new Exception("Incorrect refresh request");
                return Json(new {access_token="renewed",refresh_token="rotated",token_type="Bearer",expires_in=3600});
            }
            if(req.Headers.Authorization?.Parameter!="renewed")
            {
                var response=new HttpResponseMessage(HttpStatusCode.Unauthorized);
                response.Headers.WwwAuthenticate.ParseAdd("Bearer resource_metadata=\"https://mcp.animates.ai/.well-known/oauth-protected-resource/mcp/asami\"");
                return response;
            }
            using var handler = new HttpMessageInvoker(new Mcp(new Fixture()));
            return await handler.SendAsync(req,ct);
        }
    }
}
