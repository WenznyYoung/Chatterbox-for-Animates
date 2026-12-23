using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Chatterbox;
sealed class Telegram(HttpClient http, string character)
{
    public Action? RetryName { get; private set; }

    internal static string NewUsername(string character)
    {
        // Telegram limits usernames to 32 characters, including the 11-character suffix.
        if (!Regex.IsMatch(character, @"\A[A-Za-z][A-Za-z0-9]{0,20}\z"))
            throw new ProbeError("Telegram · choose a Companion with a valid username prefix.");
        string tag;
        do
        {
            tag = RandomNumberGenerator.GetString("abcdefghijklmnopqrstuvwxyz0123456789", 6);
        } while (!tag.Any(char.IsAsciiDigit) || !tag.Any(char.IsAsciiLetterLower));
        return $"{character}_{tag}_bot";
    }

    internal async Task<JsonNode> Call(string token, string method, object data, CancellationToken ct)
    {
        if (!Regex.IsMatch(token, @"\A[0-9]{5,20}:[A-Za-z0-9_-]{20,150}\z"))
            throw new ProbeError("Telegram: invalid Bot token format.");
        var endpoint = $"https://api.telegram.org/bot{token}/{method}";
        using var response = data is MultipartFormDataContent form
            ? await http.PostAsync(endpoint,form,ct)
            : await http.PostAsJsonAsync(endpoint,data,ct);
        if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
        {
            int? seconds = null;
            try
            {
                var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
                if (body?["parameters"]?["retry_after"] is JsonValue value && value.TryGetValue<int>(out var delay) && delay > 0)
                    seconds = delay;
            }
            catch (System.Text.Json.JsonException) { }
            throw new ProbeError($"Telegram · {method} · HTTP 429 · " +
                (seconds.HasValue ? $"Retry after {seconds}s" : "Please wait before retrying."));
        }
        if (method == "setMySettings" && (int)response.StatusCode is 400 or 404)
            throw new ProbeError("Telegram · enable Bot Management Mode in BotFather for the manager, then retry.");
        if (!response.IsSuccessStatusCode) throw new ProbeError($"Telegram · {method} · HTTP {(int)response.StatusCode}. " +
            ((int)response.StatusCode switch { 401 => "Check the manager token.", 409 => "Another client is polling.", _ => "Check bot settings." }));
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))?["result"] ?? throw new ProbeError("Telegram: unexpected response to " + method);
    }

    public async Task<string> Check(string token, Func<string, bool> approve, Action<Uri> open, Action<string> log, CancellationToken ct)
    {
        var me = await Call(token, "getMe", new { }, ct);
        string manager = (string)me["username"]!;
        if (!Regex.IsMatch(manager, @"\A[A-Za-z0-9_]{5,32}\z")) throw new ProbeError("Unexpected manager username.");
        var hook = await Call(token, "getWebhookInfo", new { }, ct);
        if (!string.IsNullOrEmpty((string?)hook["url"]))
            throw new ProbeError("Telegram · this bot has a webhook. Use a dedicated Manager Bot.");
        if ((int?)hook["pending_update_count"] > 0)
            throw new ProbeError("Telegram · pending updates. Use a dedicated bot or finish processing existing updates first.");
        if (!approve(manager)) return "Telegram · cancelled before configuration.";
        if ((bool?)me["can_manage_bots"] != true)
        {
            await Call(token, "setMySettings", new { can_manage_bots = true }, ct);
            me = await Call(token, "getMe", new { }, ct);
            if ((bool?)me["can_manage_bots"] != true) throw new ProbeError("Enable Bot Management Mode in BotFather and retry.");
        }
        string suggested = "";
        void OpenSuggestion()
        {
            ct.ThrowIfCancellationRequested();
            string next;
            do { next = NewUsername(character); } while (next == suggested);
            open(new Uri($"https://t.me/newbot/{manager}/{next}?name={character}"));
            suggested = next;
            log("Telegram · keep the suggested @username. If taken, use New username.");
        }
        RetryName = OpenSuggestion;
        OpenSuggestion();
        long offset = 0;
        while (true)
        {
            var updates = await Call(token, "getUpdates", new { offset, timeout = 15, allowed_updates = new[] { "managed_bot" } }, ct);
            foreach (var update in updates.AsArray())
            {
                offset = (long)update!["update_id"]! + 1;
                var bot = update["managed_bot"]?["bot"];
                if (!string.Equals((string?)bot?["username"], suggested, StringComparison.OrdinalIgnoreCase)) continue;
                RetryName = null;
                long id = (long)bot!["id"]!;
                log("Telegram · managed_bot received. Verifying child credentials…");
                string child = (string)(await Call(token, "getManagedBotToken", new { user_id = id }, ct))!;
                var identity = await Call(child, "getMe", new { }, ct);
                if ((long?)identity["id"] != id || !string.Equals((string?)identity["username"], suggested, StringComparison.OrdinalIgnoreCase))
                    throw new ProbeError("Telegram: unexpected managed bot identity.");
                // Confirm only updates up through the verified event so the manager can be reused.
                try { await Call(token, "getUpdates", new { offset, timeout = 0, limit = 1, allowed_updates = new[] { "managed_bot" } }, ct); }
                catch (Exception ex) when (ex is HttpRequestException or ProbeError or TaskCanceledException)
                {
                    log("Telegram · verification complete but the event may still be pending. Do not create a second bot.");
                }
                return "PASS Telegram · managed_bot, getManagedBotToken and child getMe verified.";
            }
        }
    }
}
