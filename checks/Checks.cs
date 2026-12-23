using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Chatterbox;
using System.Text.RegularExpressions;

RoomChecks.Run();

foreach (string character in new[] { "Asami", "Benny", "Mika", "Yuki", "Ani", "Jareth", "Nixie", "Valentine", new string('A', 21) })
{
    var tags = new HashSet<string>();
    for (int i = 0; i < 100; i++)
    {
        string username = Telegram.NewUsername(character);
        if (username.Length > 32 || !Regex.IsMatch(username, $"^{character}_[a-z0-9]{{6}}_bot$"))
            throw new Exception("Unexpected username format");
        string tag = username.Split('_')[1];
        if (!tag.Any(char.IsAsciiLetterLower) || !tag.Any(char.IsAsciiDigit))
            throw new Exception("Mixed letters and digits required");
        tags.Add(tag);
    }
    if (tags.Count < 2) throw new Exception("Tag did not vary");
}
Console.WriteLine("PASS offline · mixed six-character tags and username length");

foreach (var scenario in new[] { "happy", "retry", "rate limit", "cancel", "webhook", "pending", "wrong child", "manual mode" })
{
    using var api = new FakeTelegram(scenario);
    using var http = new HttpClient(api);
    var telegram = new Telegram(http, scenario == "retry" ? "Benny" : "Asami");
    api.OnPoll = () => telegram.RetryName!.Invoke();
    string result;
    try
    {
        result = await telegram.Check(FakeTelegram.Manager, _ => scenario != "cancel",
            api.Open, _ => { }, CancellationToken.None);
    }
    catch (ProbeError error) { result = error.Message; }

    bool passed = scenario switch
    {
        "happy" => result.StartsWith("PASS Telegram") && api.Acknowledged && api.Enabled,
        "retry" => result.StartsWith("PASS Telegram") && api.Acknowledged && api.Previous != api.Suggested &&
            api.Previous != null && telegram.RetryName == null,
        "rate limit" => result.Contains("HTTP 429") && result.Contains("Retry after 37s") && api.Suggested == null,
        "cancel" => result.Contains("cancelled") && !api.Enabled && api.Suggested == null,
        "webhook" => result.Contains("webhook") && !api.Enabled,
        "pending" => result.Contains("pending") && !api.Enabled,
        "wrong child" => result.Contains("identity") && !api.Acknowledged,
        "manual mode" => result.Contains("Bot Management Mode") && api.Suggested == null,
        _ => false
    };
    if (!passed) throw new Exception("Failed: " + scenario);
    Console.WriteLine("PASS offline · " + scenario);
}

sealed class FakeTelegram(string scenario) : HttpMessageHandler
{
    public const string Manager = "11111:mock_for_offline_test_only";
    const string Child = "22222:mock_for_offline_test_only";
    public bool Enabled, Acknowledged;
    public string? Suggested, Previous;
    public Action? OnPoll;

    public void Open(Uri uri)
    {
        var role = scenario == "retry" ? "Benny" : "Asami";
        if (!Enabled || !Regex.IsMatch(uri.AbsoluteUri, $@"^https://t\.me/newbot/manager_bot/{role}_[a-z0-9]{{6}}_bot\?name={role}$"))
            throw new Exception("Unexpected link");
        Previous = Suggested;
        Suggested = uri.Segments.Last();
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri!;
        if (uri.Host != "api.telegram.org" || request.Method != HttpMethod.Post)
            throw new Exception("Unexpected endpoint");
        var data = await request.Content!.ReadFromJsonAsync<JsonNode>(ct);
        if (scenario == "rate limit")
            return new(System.Net.HttpStatusCode.TooManyRequests) { Content = JsonContent.Create(new { parameters = new { retry_after = 37 } }) };
        if (scenario == "manual mode" && uri.AbsolutePath.EndsWith("/setMySettings"))
            return new(System.Net.HttpStatusCode.NotFound);
        object result = uri.AbsolutePath switch
        {
            "/bot" + Manager + "/getMe" => new { username = "manager_bot", can_manage_bots = Enabled },
            "/bot" + Manager + "/getWebhookInfo" => new { url = scenario == "webhook" ? "configured" : "", pending_update_count = scenario == "pending" ? 1 : 0 },
            "/bot" + Manager + "/setMySettings" => Enabled = (bool)data!["can_manage_bots"]!,
            "/bot" + Manager + "/getUpdates" when (string?)data!["allowed_updates"]?[0] == "managed_bot" => Updates((long)data["offset"]!),
            "/bot" + Manager + "/getManagedBotToken" when (long)data!["user_id"]! == 22222 => Child,
            "/bot" + Child + "/getMe" => new { id = scenario == "wrong child" ? 99999 : 22222, username = Suggested },
            _ => throw new Exception("Unexpected request")
        };
        return new() { Content = JsonContent.Create(new { ok = true, result }) };
    }

    object[] Updates(long offset)
    {
        if (offset == 0 && scenario == "retry") OnPoll!();
        if (offset == 0 && Suggested != null)
            return [
                new { update_id = 70, managed_bot = new { bot = new { id = 33333, username = Previous ?? "unrelated_bot" } } },
                new { update_id = 71, managed_bot = new { bot = new { id = 22222, username = Suggested } } }
            ];
        if (offset != 72 || Acknowledged) throw new Exception("Unexpected acknowledgement");
        Acknowledged = true;
        return [];
    }
}
