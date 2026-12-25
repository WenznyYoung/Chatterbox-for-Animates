using System.Reflection;
using ModelContextProtocol.Authentication;
using ModelContextProtocol.Client;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Web;

namespace Chatterbox;
static class Animates
{
    public static readonly string AppVersion = typeof(Animates).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
    public static readonly Dictionary<string, string> Roles = new()
    {
        ["Asami"] = "asami",
        ["Benny"] = "raccoon",
        ["Mika"] = "mika",
        ["Yuki"] = "yuki",
        ["Ani"] = "ani",
        ["Jareth"] = "jareth",
        ["Nixie"] = "nixie",
        ["Valentine"] = "valentine"
    };

    public static async Task<string> Check(string name, Action<string> log, CancellationToken ct)
    {
        return await Use(name, null, true, log, async (client, token) =>
        {
            var tools = await client.ListToolsAsync(cancellationToken: token);
            if (!tools.Any(t => t.Name == "ask")) throw new ProbeError("MCP: connected but ask is missing.");
            return $"PASS MCP · {name} · {tools.Count} tools including ask. No chat sent.";
        }, ct);
    }

    public static async Task<string> Use(string name, ITokenCache? cache, bool interactive,
        Action<string> log, Func<McpClient, CancellationToken, Task<string>> run, CancellationToken ct,
        HttpMessageHandler? testTransport = null, Action<Uri>? openBrowser = null)
    {
        await using var connection = await Connect(name, cache, interactive, log, ct, testTransport, openBrowser);
        return await run(connection.Client, ct);
    }

    internal sealed record Connection(McpClient Client, HttpClientTransport Transport) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try { await Client.DisposeAsync(); }
            finally { await Transport.DisposeAsync(); }
        }
    }

    internal static async Task<Connection> Connect(string name, ITokenCache? cache, bool interactive,
        Action<string> log, CancellationToken ct, HttpMessageHandler? testTransport = null, Action<Uri>? openBrowser = null)
    {
        string slug = Roles[name];
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var callback = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/callback");
        var options = new HttpClientTransportOptions
        {
            Endpoint = new Uri("https://mcp.animates.ai/mcp/" + slug),
            TransportMode = HttpTransportMode.StreamableHttp,
            EnableStandaloneGetStream = false,
            ConnectionTimeout = TimeSpan.FromMinutes(5),
            OAuth = new ClientOAuthOptions
            {
                RedirectUri = callback,
                TokenCache = cache,
                DynamicClientRegistration = new() { ClientName = "Chatterbox for Animates (Unofficial)" },
                // ScopeSelector replaces the SDK's candidates, including its automatic offline_access.
                ScopeSelector = _ => new[] { "mcp:connect:" + slug, "mcp:ask", "offline_access" },
                AuthorizationCallbackHandler = async (context, token) =>
                {
                    if (!interactive) throw new ProbeError("Reauthorize " + name);
                    var uri = context.AuthorizationUri;
                    if (uri.GetLeftPart(UriPartial.Path) != "https://api.animates.ai/api/auth/oauth2/authorize")
                        throw new ProbeError("OAuth: unexpected authorization endpoint.");
                    log("MCP · client registered. Approve in your browser.");
                    (openBrowser ?? Program.Open)(uri);
                    return await Receive(listener, uri, callback, token);
                }
            }
        };
        log($"MCP · {name} · discovering OAuth and registering a native client…");
        var http = new HttpClient(testTransport ?? new TraceHandler(log)) { Timeout = TimeSpan.FromMinutes(5) };
        var transport = new HttpClientTransport(options, http, ownsHttpClient: true);
        try
        {
            var client = await McpClient.CreateAsync(transport, new McpClientOptions
            {
                ProtocolVersion = "2025-06-18",
                InitializationTimeout = TimeSpan.FromMinutes(5),
#if ANDROID
            ClientInfo = new() { Name = "chatterbox-android", Version = AppVersion }
#else
            ClientInfo = new() { Name = "chatterbox", Version = AppVersion }
#endif
            }, cancellationToken: ct);
            return new(client, transport);
        }
        catch
        {
            await transport.DisposeAsync();
            throw;
        }
    }

    // Native OAuth runs in the browser. Discovery and DCR do not share web session cookies.
    sealed class TraceHandler(Action<string> log) : DelegatingHandler(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            if (uri.Scheme != "https" || !uri.IsDefaultPort || uri.Host is not ("api.animates.ai" or "mcp.animates.ai"))
                throw new ProbeError("Unexpected OAuth or MCP origin.");
            var response = await base.SendAsync(request, ct);
            var stage = uri.AbsolutePath switch
            {
                "/api/auth/oauth2/register" => "registration",
                "/api/auth/oauth2/token" => "exchange",
                _ when uri.AbsolutePath.StartsWith("/.well-known/") => "discovery",
                _ => "MCP"
            };
            log($"{stage} · HTTP {(int)response.StatusCode}");
            return response;
        }
    }

    internal static async Task<AuthorizationResult> Receive(TcpListener socket, Uri auth, Uri redirect, CancellationToken ct)
    {
        string? state = HttpUtility.ParseQueryString(auth.Query)["state"];
        if (string.IsNullOrEmpty(state)) throw new ProbeError("OAuth: state missing.");
        while (true)
        {
            using var client = await socket.AcceptTcpClientAsync(ct);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            try
            {
                var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
                var parts = (await reader.ReadLineAsync(timeout.Token))?.Split(' ');
                if (parts?.Length != 3 || parts[0] != "GET" || !parts[1].StartsWith(redirect.AbsolutePath + "?", StringComparison.Ordinal)) continue;
                bool local = false;
                string? header;
                while (!string.IsNullOrEmpty(header = await reader.ReadLineAsync(timeout.Token)))
                    if (header.Equals("Host: " + redirect.Authority, StringComparison.OrdinalIgnoreCase)) local = true;
                var q = HttpUtility.ParseQueryString(parts[1][(redirect.AbsolutePath.Length + 1)..]);
                if (!local || q["state"] != state) continue;
                string? code = q["code"];
                bool ok = !string.IsNullOrEmpty(code) && q["error"] == null;
                string body = ok ? "Authorization received. Return to Chatterbox to see the result." : "Authorization declined. You may close this tab.";
                await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n" + body), timeout.Token);
                if (!ok) throw new ProbeError("OAuth: authorization declined.");
                return new AuthorizationResult { Code = code!, State = state, Iss = q["iss"] };
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            catch (IOException) { }
        }
    }
}
