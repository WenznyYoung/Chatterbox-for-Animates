using System.Buffers.Binary;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net.Http.Headers;

namespace Chatterbox;

enum PhotoResult { Skipped, Existing, Uploaded, Failed }

sealed class LocalAvatars(string localAppData)
{
    readonly string install = Path.Combine(localAppData,"AnimateApp","current");
    public string Folder => Path.Combine(install,"WebUI","assets","icons");
    public bool Available => File.Exists(Path.Combine(install,"Animates.exe")) &&
        Animates.Roles.Keys.Any(name=>Icon(name)!=null);

    // Fixed filenames only. Do not search caches, fall back to generic images or read a user-supplied path.
    internal string? Icon(string name)
    {
        if (!Animates.Roles.TryGetValue(name,out var slug)) return null;
        var path = Path.Combine(Folder,"char-"+slug+".png");
        return File.Exists(path) ? path : null;
    }

    static byte[] Jpeg(string path)
    {
        using var input = File.OpenRead(path);
        if (input.Length is < 33 or > 4194304) throw new InvalidDataException();
        Span<byte> header = stackalloc byte[24];
        input.ReadExactly(header);
        if (BinaryPrimitives.ReadUInt64BigEndian(header)!=0x89504E470D0A1A0AUL ||
            !header[12..16].SequenceEqual("IHDR"u8) ||
            BinaryPrimitives.ReadUInt32BigEndian(header[16..]) is 0 or > 2048 ||
            BinaryPrimitives.ReadUInt32BigEndian(header[20..]) is 0 or > 2048)
            throw new InvalidDataException();
        input.Position=0;
        using var image = Image.FromStream(input,false,true);
        const int size=512;
        int side = Math.Min(image.Width,image.Height);
        using var bitmap = new Bitmap(size,size,PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.FromArgb(239,246,246));
            graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(image,new Rectangle(0,0,size,size),
                (image.Width-side)/2,(image.Height-side)/2,side,side,GraphicsUnit.Pixel);
        }
        using var output = new MemoryStream();
        bitmap.Save(output,ImageFormat.Jpeg);
        return output.ToArray();
    }

    public async Task<PhotoResult> Fill(Account account, string name, HttpClient http, CancellationToken ct)
    {
        if (!account.UseLocalAvatars || !Available) return PhotoResult.Skipped;
        if (Icon(name) is not string file || !account.Bots.TryGetValue(name,out var bot) ||
            bot.Id <= 0 || bot.Id==account.Manager?.Id || bot.Token.Length==0) return PhotoResult.Failed;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var token = timeout.Token;
        var api = new Telegram(http,name);
        try
        {
            token.ThrowIfCancellationRequested();
            var me = await api.Call(bot.Token,"getMe",new {},token);
            if ((long?)me["id"]!=bot.Id) return PhotoResult.Failed;
            var photos = await api.Call(bot.Token,"getUserProfilePhotos",new { user_id=bot.Id,limit=1 },token);
            if ((int?)photos["total_count"] > 0) return PhotoResult.Existing;
            // A missing, ambiguous or failed check must never be treated as an empty avatar.
            if ((int?)photos["total_count"]!=0 || photos["photos"] is not JsonArray { Count:0 })
                return PhotoResult.Failed;
            byte[] jpg = await Task.Run(()=>Jpeg(file),token);
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(JsonSerializer.Serialize(new {type="static",photo="attach://avatar"})),"photo");
            var upload = new ByteArrayContent(jpg);
            upload.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(upload,"avatar","avatar.jpg");
            token.ThrowIfCancellationRequested();
            var result = await api.Call(bot.Token,"setMyProfilePhoto",form,token);
            return (bool?)result==true ? PhotoResult.Uploaded : PhotoResult.Failed;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        // An optional photo must never invalidate a successfully configured bot.
        catch (Exception) { return PhotoResult.Failed; }
    }
}
