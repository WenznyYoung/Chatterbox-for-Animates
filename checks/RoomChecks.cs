using System.Text.Json;
using Chatterbox;

static class RoomChecks
{
    public static void Run()
    {
        var roles = new Dictionary<long, string> { [20001] = "Asami", [20002] = "Benny" };
        var first = new PrivateRoom(-10001, Guid.NewGuid(), 10001, "User", roles);
        var second = new PrivateRoom(-10002, Guid.NewGuid(), 10001, "User", roles);
        RoomCheck check = new(-10001, true, 3, new HashSet<long> { 10001, 20001, 20002 });
        var other = check with { ChatId = -10002 };
        var extra = check with { MemberCount = 4 };
        var unknown = check with { ConfirmedMembers = new HashSet<long> { 10001, 20001, 30001 } };
        foreach (var blocked in new RoomCheck?[] { null, other, extra, unknown, check with { IsPrivateGroup = false } })
            if (first.CanDeliver(blocked) || first.TurnContext(blocked, 10001, 20001, "test") != null)
                throw new Exception("Unverified room allowed");
        if (first.TurnContext(check, 20002, 20001, "loop") != null ||
            first.TurnContext(check, 30001, 20001, "guest") != null ||
            first.TurnContext(check, 10001, 30001, "unknown speaker") != null)
            throw new Exception("Unexpected participant allowed");

        const string message = "こんにちは\n你们好!";
        string prompt = first.TurnContext(check, 10001, 20002, message)!;
        using var json = JsonDocument.Parse(prompt.Split('\n', 2)[1]);
        var data = json.RootElement;
        if (data.GetProperty("currentSpeaker").GetString() != "Benny" ||
            data.GetProperty("human").GetString() != "User" ||
            data.GetProperty("characters")[0].GetString() != "Asami" ||
            data.GetProperty("messageFromHuman").GetString() != message ||
            data.TryGetProperty("history", out _) || prompt.Contains("-10001") ||
            first.TurnContext(check, 10001, 20002, message) != prompt ||
            second.TurnContext(other, 10001, 20002, message) == prompt)
            throw new Exception("Incorrect group context");
        Console.WriteLine("PASS offline · private membership, owner trigger and distinct room context");
    }
}
