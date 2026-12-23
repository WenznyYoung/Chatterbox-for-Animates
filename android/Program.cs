using Android.App;
using Android.Content;

namespace Chatterbox;

static class Program
{
    public static Vault Store { get; } = new(Application.Context.NoBackupFilesDir!.AbsolutePath);
    public static Account Profile { get; set; } = new();
    public static void Save() => Store.Save("account",Profile);
    public static Gateway Gateway => new(Profile,Http,Save);
    public static string T(string en,string zh,string ja) => Profile.Language switch { 1=>zh, 2=>ja, _=>en };
    public static bool Ready(string role) => Login.CanRefresh(Store,role);

#if EMULATOR_CHECK
    public static readonly HttpClient Http = new(new Emulator());
#else
    public static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        { Timeout=TimeSpan.FromSeconds(40) };

#endif
    public static void Open(Uri uri)
    {
#if EMULATOR_CHECK
        Emulator.Confirm(uri);
#else
        var intent = new Intent(Intent.ActionView, global::Android.Net.Uri.Parse(uri.AbsoluteUri));
        intent.AddFlags(ActivityFlags.NewTask);
        Application.Context.StartActivity(intent);
#endif
    }
}
