using Android.App;
using Android.Content;

namespace Chatterbox;

static class Program
{
    public static Vault Store { get; } = new(Application.Context.NoBackupFilesDir!.AbsolutePath);
    public static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        { Timeout=TimeSpan.FromSeconds(40) };

    public static void Open(Uri uri)
    {
        var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(uri.AbsoluteUri));
        intent.AddFlags(ActivityFlags.NewTask);
        Application.Context.StartActivity(intent);
    }
}
