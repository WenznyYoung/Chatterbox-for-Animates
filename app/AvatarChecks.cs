using System.Drawing;
using System.Drawing.Imaging;
using System.Net;
using System.Net.Http.Json;

namespace Chatterbox;

static partial class Smoke
{
    static async Task<LocalAvatars> CheckAvatars(string root)
    {
        var source = new LocalAvatars(Path.Combine(root,"mock-install"));
        var api = new PhotoApi();
        using var http = new HttpClient(api);
        var account = new Account();
        account.Bots["Benny"]=new Bot(55511,"Benny_example_bot","55511:offline_companion_credential");
        Task<PhotoResult> Fill() => source.Fill(account,"Benny",http,CancellationToken.None);
        Check(account.UseLocalAvatars && !source.Available && await Fill()==PhotoResult.Skipped && api.Calls==0,
            "no install, no avatar requests");
        Directory.CreateDirectory(source.Folder);
        File.WriteAllBytes(Path.Combine(source.Folder,"..","..","..","Animates.exe"),Array.Empty<byte>());
        string file = Path.Combine(source.Folder,"char-raccoon.png");
        using (var png = new Bitmap(128,128))
        {
            using (var g=Graphics.FromImage(png)) g.Clear(Color.FromArgb(180,60,150,100));
            png.Save(file,ImageFormat.Png);
        }
        Check(source.Available && source.Icon("Benny")==file && source.Icon("Asami")==null && source.Icon("..")==null,
            "only known icons, including Benny mapped to raccoon");
        account.UseLocalAvatars=false;
        Check(await Fill()==PhotoResult.Skipped && api.Calls==0,"unchecked makes no avatar requests");
        account.UseLocalAvatars=true;
        api.Count=1;
        Check(await Fill()==PhotoResult.Existing && api.Uploads==0,"keep existing Telegram photo");
        api.Count=null;
        Check(await Fill()==PhotoResult.Failed && api.Uploads==0,"unknown profile does not trigger upload");
        api.Count=0;
        Check(await Fill()==PhotoResult.Uploaded && api.Uploads==1 && api.ValidForm,"empty profile receives one square JPEG by multipart");
        api.Reject=true;
        Check(await Fill()==PhotoResult.Failed && account.Bots["Benny"].Id==55511,"upload failure preserves configured bot");
        var sandbox = new Account();
        var fixture = new Fixture();
        using var client = new HttpClient(fixture);
        var gateway = new Gateway(sandbox,client,()=>{});
        await gateway.Setup(Fixture.Manager,_=>true,CancellationToken.None);
        var created = await gateway.Create("Benny",uri=>fixture.Pending=uri.Segments.Last(),CancellationToken.None,source);
        Check(created==PhotoResult.Uploaded && fixture.AvatarUploads==1 && fixture.PhotoChecks==1,
            "new bot receives an avatar after successful creation");
        await gateway.Configure("Benny",CancellationToken.None);
        Check(fixture.AvatarUploads==1 && fixture.PhotoChecks==1,"checking an existing bot never touches its photo");

        File.WriteAllText(file,"invalid");
        Check(await Fill()==PhotoResult.Failed && api.Uploads==2,"invalid icon skipped without upload");
        using (var sample = new Bitmap(64,64)) sample.Save(file,ImageFormat.Png);
        return source;
    }

    sealed class PhotoApi : HttpMessageHandler
    {
        public int Calls,Uploads;
        public int? Count;
        public bool ValidForm,Reject;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Calls++;
            var path=request.RequestUri!.AbsolutePath;
            if (!path.StartsWith("/bot55511:")) throw new InvalidOperationException("Wrong bot");
            object result;
            switch(path.Split('/').Last())
            {
                case "getMe": result=new {id=55511}; break;
                case "getUserProfilePhotos":
                    var args=await request.Content!.ReadFromJsonAsync<JsonNode>(ct);
                    if ((long?)args?["user_id"]!=55511) throw new InvalidOperationException("Wrong profile");
                    result=new {total_count=Count,photos=Array.Empty<object>()};
                    break;
                case "setMyProfilePhoto":
                    Uploads++;
                    if (Reject) return new(HttpStatusCode.BadRequest);
                    var form=(MultipartFormDataContent)request.Content!;
                    var photo=JsonNode.Parse(await form.First().ReadAsStringAsync(ct))!;
                    var file=form.Last();
                    using (var image=Image.FromStream(await file.ReadAsStreamAsync(ct)))
                        ValidForm=form.First().Headers.ContentDisposition?.Name?.Trim('"')=="photo" &&
                            (string?)photo["type"]=="static" && (string?)photo["photo"]=="attach://avatar" &&
                            file.Headers.ContentDisposition?.Name?.Trim('"')=="avatar" &&
                            file.Headers.ContentType?.MediaType=="image/jpeg" && image.RawFormat.Guid==ImageFormat.Jpeg.Guid &&
                            image.Width==512 && image.Height==512;
                    result=true;
                    break;
                default: throw new InvalidOperationException("Unexpected Telegram method");
            }
            return new(HttpStatusCode.OK) {Content=JsonContent.Create(new {ok=true,result})};
        }
    }
}
