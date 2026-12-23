using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Chatterbox;

// Telegram file IDs belong to the listening bot. Only the bytes are shared within a turn.
sealed class ChatPhoto(byte[] bytes, string mediaType) : IDisposable
{
    internal const int Max = 4 * 1024 * 1024;
    static readonly HttpClient Uploads = new(new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false })
        { Timeout=TimeSpan.FromSeconds(40) };

    public static bool IsImage(JsonNode? message) =>
        message?["photo"] is JsonArray { Count: > 0 } ||
        (string?)message?["document"]?["mime_type"] is "image/jpeg" or "image/png" or "image/webp";

    public static string SelectFile(JsonNode msg)
    {
        if (msg["media_group_id"] != null) throw new ProbeError("Single photo only");
        var file = msg["photo"] is JsonArray sizes
            ? sizes.Where(x => x?["file_id"] != null && ((long?)x["file_size"] ?? 0) <= Max)
                .OrderByDescending(x => ((long?)x?["width"] ?? 0) * ((long?)x?["height"] ?? 0)).FirstOrDefault()
            : msg["document"];
        if (file == null || (long?)file["file_size"] > Max) throw new ProbeError("Photo exceeds 4 MiB");
        return (string?)file["file_id"] ?? throw new ProbeError("Missing photo");
    }

    internal static async Task<ChatPhoto> Read(HttpClient http, Bot listener, JsonNode file, CancellationToken ct)
    {
        string path=(string?)file["file_path"] ?? "";
        if (!Regex.IsMatch(path,@"\A(?:photos|documents)/[A-Za-z0-9_-]+\.[A-Za-z0-9]{1,8}\z"))
            throw new ProbeError("Telegram · invalid photo path");
        if ((long?)file["file_size"] > Max) throw new ProbeError("Photo exceeds 4 MiB");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(40));
        using var result = await http.GetAsync($"https://api.telegram.org/file/bot{listener.Token}/{path}",
            HttpCompletionOption.ResponseHeadersRead,timeout.Token);
        if (!result.IsSuccessStatusCode) throw new ProbeError("Telegram · photo download failed");
        if (result.Content.Headers.ContentLength > Max) throw new ProbeError("Photo exceeds 4 MiB");
        await using var stream=await result.Content.ReadAsStreamAsync(timeout.Token);
        using var buffer=new MemoryStream();
        var chunk=new byte[65536];
        try
        {
            int count;
            while ((count=await stream.ReadAsync(chunk,timeout.Token))>0)
            {
                if (buffer.Length+count>Max) throw new ProbeError("Photo exceeds 4 MiB");
                buffer.Write(chunk,0,count);
            }
            string type=TypeOf(buffer.GetBuffer().AsSpan(0,(int)buffer.Length));
            return new ChatPhoto(buffer.ToArray(),type);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(chunk);
            CryptographicOperations.ZeroMemory(buffer.GetBuffer());
        }
    }

    static string TypeOf(ReadOnlySpan<byte> data)
    {
        if (data.Length>=12 && data[0]==255 && data[1]==216 && data[2]==255) return "image/jpeg";
        if (data.StartsWith(new byte[]{137,80,78,71,13,10,26,10})) return "image/png";
        if (data.Length>=12 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8)) return "image/webp";
        throw new ProbeError("Use JPEG, PNG or WebP");
    }

    internal async Task<string> Upload(McpClient client, HttpClient? testClient, CancellationToken ct)
    {
        var result = await client.CallToolAsync("prepare_image",new Dictionary<string,object?> { ["source"]="upload" },cancellationToken:ct);
        var raw=result.StructuredContent?.GetRawText() ?? result.Content.OfType<TextContentBlock>().FirstOrDefault()?.Text;
        var p=JsonNode.Parse(raw ?? "{}");
        if (result.IsError==true || (string?)p?["status"]!="upload_required")
            throw new ProbeError((string?)p?["status"] switch {
                "paid_plan_required"=>"Animates · paid plan required",
                "rate_limited"=>"Animates · rate limited",
                _=>"Animates · photo preparation failed"
            });
        if (p?["image_id"]?.GetValue<string>() is not { Length: > 0 } id ||
            !Uri.TryCreate((string?)p["upload_url"],UriKind.Absolute,out var uri) ||
            uri.Scheme!="https" || uri.Host!="upload.imagedelivery.net" || !uri.IsDefaultPort || uri.UserInfo.Length!=0 ||
            p["accepted_types"] is not JsonArray types || !types.Any(t=>(string?)t==mediaType) ||
            (long?)p["max_bytes"] is not long limit || bytes.Length>limit || bytes.Length>Max)
            throw new ProbeError("Animates · unsupported photo upload");

        // Use the provided multipart filename only. Never execute the remote command.
        var match=Regex.Match((string?)p["upload_command"] ?? "",@"\bfilename=([A-Za-z0-9_-][A-Za-z0-9._-]{0,150})(?=['"";\s]|\z)");
        if (!match.Success) throw new ProbeError("Animates · missing photo filename");
        using var form=new MultipartFormDataContent();
        var content=new ByteArrayContent(bytes);
        content.Headers.ContentType=new(mediaType);
        content.Headers.ContentDisposition=new System.Net.Http.Headers.ContentDispositionHeaderValue("form-data")
            {Name="\"file\"",FileName="\""+match.Groups[1].Value+"\""};
        var boundary=form.Headers.ContentType!.Parameters.Single();
        boundary.Value=boundary.Value!.Trim('"');
        form.Add(content);
        using var response=await (testClient ?? Uploads).PostAsync(uri,form,ct);
        if (!response.IsSuccessStatusCode || JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))?["success"]?.GetValue<bool>()!=true)
            throw new ProbeError("Animates · photo upload failed");
        return id;
    }

    public void Dispose() => CryptographicOperations.ZeroMemory(bytes);
}
