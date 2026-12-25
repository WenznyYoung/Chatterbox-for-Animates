using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;
using Android.Text;
using Android.Window;
using Color = Android.Graphics.Color;
using Layout = Android.Widget.LinearLayout.LayoutParams;
using static Chatterbox.Program;

namespace Chatterbox;

[Activity(Name="io.github.wenznyyoung.chatterbox.MainActivity", MainLauncher=true, Exported=true,
    LaunchMode=LaunchMode.SingleTask, WindowSoftInputMode=SoftInput.AdjustResize,
    ConfigurationChanges=ConfigChanges.Orientation|ConfigChanges.ScreenSize)]
public sealed partial class MainActivity : Activity
{
    enum Page { Manager, Pick, Connect, Invite, Home, Room, Account, Nicknames }
    Page page;
    LinearLayout root=null!, body=null!;
    ScrollView scroll=null!;
    TextView? status;
    CancellationTokenSource? operation;
    Setup? setup;
    readonly List<string> selection=[];
    int index;
    string note="";
    bool blocked, displayedRunning, waitingPermission;
    Action? back;
    string Bg => Profile.LightMode ? "#F6F9F8" : "#101D25";
    string Surface => Profile.LightMode ? "#E3EEEC" : "#20343E";
    string Ink => Profile.LightMode ? "#102633" : "#F3FAFC";
    string Quiet => Profile.LightMode ? "#466172" : "#ADC3CB";
    string Mint => Profile.LightMode ? "#006D5A" : "#8CE2CB";
    string Alert => Profile.LightMode ? "#904307" : "#FFBE82";
    const string Orange="#FFBE82";
    int Dp(int value) => (int)(Resources!.DisplayMetrics!.Density*value+.5f);
    GradientDrawable Shape(string color,int radius=16)
    {
        var shape=new GradientDrawable();
        shape.SetColor(Color.ParseColor(color));
        shape.SetCornerRadius(Dp(radius));
        return shape;
    }

    TView Add<TView>(TView view,int gap=8,LinearLayout? parent=null,int width=-1,float weight=0) where TView:View
    {
        (parent??body).AddView(view,new Layout(width,-2,weight){TopMargin=Dp(gap)});
        return view;
    }

    LinearLayout Horizontal()
    {
        var row=new LinearLayout(this);
        row.SetGravity(GravityFlags.CenterVertical);
        return row;
    }
    LinearLayout Row(int gap=8) => Add(Horizontal(),gap);

    TextView Label(string text,int size=16,string? color=null,int gap=8,LinearLayout? row=null)
    {
        var v=Add(new TextView(this){Text=text,TextSize=size},gap,row,row==null?-1:0,row==null?0:1);
        v.SetTextColor(Color.ParseColor(color??Quiet));
        v.SetLineSpacing(Dp(3),1);
        if(size>=18) v.SetTypeface(Typeface.Default,TypefaceStyle.Bold);
        return v;
    }
    Button Btn(string text,Action action,LinearLayout? row=null,bool primary=false,bool flat=false)
    {
        var color=primary?"#142630":Mint;
        var fill=primary?Orange:flat?Bg:Surface;
        var ripple=Android.Content.Res.ColorStateList.ValueOf(Color.ParseColor("#3375BEAD"));
        var b=Add(new Button(this){Text=text,TextSize=primary?16:14,
            Background=new RippleDrawable(ripple,Shape(fill,primary?26:16),null)},row==null?10:0,row,row==null?-1:-2);
        b.SetAllCaps(false);
        b.SetMinHeight(Dp(primary?54:48));
        b.SetMinimumWidth(Dp(48));
        b.SetMinWidth(Dp(48));
        b.SetPadding(Dp(12),Dp(8),Dp(12),Dp(8));
        b.SetTextColor(Color.ParseColor(color));
        b.StateListAnimator=null;
        b.Click+=(_,_)=>Guard(action);
        return b;
    }

    Button Primary(string text,Action action)
    {
        var b=Btn(text,action,root,true);
        b.LayoutParameters=new Layout(-1,-2){TopMargin=Dp(12),BottomMargin=Dp(12)};
        return b;
    }

    EditText Field(string value,string hint,int limit,bool secret=false,bool multi=false)
    {
        var input=InputTypes.ClassText | (secret?InputTypes.TextVariationPassword:multi?InputTypes.TextFlagMultiLine:0);
        var v=Add(new EditText(this){InputType=input,Hint=hint,Text=value,TextSize=16,
            SaveEnabled=false,Background=Shape(Surface),ImportantForAutofill=ImportantForAutofill.No});
        v.SetTextColor(Color.ParseColor(Ink));
        v.SetHintTextColor(Color.ParseColor(Quiet));
        v.SetPadding(Dp(16),Dp(14),Dp(16),Dp(14));
        v.SetFilters([new InputFilterLengthFilter(limit)]);
        v.SetMinHeight(Dp(54));
        return v;
    }

    CheckBox Toggle(string title,bool value,Action<bool> change)
    {
        var box=Add(new CheckBox(this){Text=title,TextSize=16,Checked=value},6);
        box.SetTextColor(Color.ParseColor(Ink));
        box.ButtonTintList=Android.Content.Res.ColorStateList.ValueOf(Color.ParseColor(Mint));
        box.SetMinHeight(Dp(48));
        box.CheckedChange+=(_,e)=>Guard(()=>change(e.IsChecked));
        return box;
    }
    void Guard(Action action)
    {
        try { action(); }
        catch(ActivityNotFoundException) { Toast.MakeText(this,T("Install a browser or Telegram","请安装浏览器或 Telegram","ブラウザか Telegram をインストールしてください"),ToastLength.Long)!.Show(); }
        catch(Exception) { Toast.MakeText(this,T("Could not complete action. Check device storage.","操作失败，请检查本机存储。","操作できません。空き容量を確認してください。"),ToastLength.Long)!.Show(); }
    }

    void Confirm(string text,Action action) =>
        new AlertDialog.Builder(this)!.SetMessage(text)!.SetNegativeButton(T("Cancel","取消","キャンセル"),(_,_)=>{})!
            .SetPositiveButton(T("Confirm","确认","確認"),(_,_)=>Guard(action))!.Show();

    [System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
    sealed class BackHandler(MainActivity host):Java.Lang.Object,IOnBackInvokedCallback
    {
        public void OnBackInvoked() => host.GoBack();
    }
    public override void OnBackPressed() => GoBack();
    void GoBack()
    {
        if(back!=null) Guard(back);
        else MoveTaskToBack(true);
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
#if !EMULATOR_CHECK
        Window!.AddFlags(WindowManagerFlags.Secure);
#endif
        if(OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0,new BackHandler(this));
        root=new LinearLayout(this){Orientation=Orientation.Vertical};
        var frame=new FrameLayout(this);
        frame.SetFitsSystemWindows(true);
        frame.AddView(root,new FrameLayout.LayoutParams(-1,-1,GravityFlags.CenterHorizontal));
        frame.LayoutChange+=(_,e)=>{
            int margin=Math.Max(Dp(22),(e.Right-e.Left-Dp(540))/2);
            root.SetPadding(margin,Dp(6),margin,0);
        };
        scroll=new ScrollView(this);
        body=new LinearLayout(this){Orientation=Orientation.Vertical};
        body.SetPadding(0,0,0,Dp(20));
        scroll.AddView(body);
        SetContentView(frame);
        try
        {
            if(!RelayService.Running) Profile=Store.Load<Account>("account")??new Account();
            page=Profile.Manager==null?Page.Manager:Profile.Groups.Count>0?Page.Home:Page.Pick;
            if(page==Page.Pick)
            {
                selection.AddRange(Profile.Bots.Keys.Concat(Profile.Pending.Keys).Distinct());
                if(savedInstanceState?.GetStringArray("choices") is { Length:>0 } saved)
                {
                    selection.Clear();
                    selection.AddRange(saved.Where(Animates.Roles.ContainsKey));
                    if(savedInstanceState.GetBoolean("continue")) page=Page.Connect;
                }
            }
        }
        catch { blocked=true; }
#if EMULATOR_CHECK
        Profile.Language=0;
#endif
        Draw();
#if EMULATOR_CHECK
        _=ExerciseWizard();
#endif
    }
    protected override void OnSaveInstanceState(Bundle state)
    {
        state.PutStringArray("choices",selection.ToArray());
        state.PutBoolean("continue",page is Page.Connect or Page.Invite);
        base.OnSaveInstanceState(state);
    }
    protected override void OnStart()
    {
        base.OnStart();
#if EMULATOR_CHECK
        RelayService.Visible=true;
#endif
        RelayService.Changed+=Refresh;
        Refresh();
    }
    protected override void OnStop()
    {
#if EMULATOR_CHECK
        RelayService.Visible=false;
#endif
        RelayService.Changed-=Refresh;
        base.OnStop();
    }
    protected override void OnDestroy()
    {
        operation?.Cancel();
        base.OnDestroy();
    }

    void Refresh()
    {
        if(page!=Page.Home || operation!=null || blocked) return;
        if(displayedRunning!=RelayService.Running) { Draw(); return; }
        if(status!=null) status.Text=StatusText();
    }

    void Go(Page target)
    {
        page=target;
        note="";
        Draw();
    }

    void Draw()
    {
        if(IsDestroyed) return;
        root.RemoveAllViews();
        body.RemoveAllViews();
        ((View)root.Parent!).SetBackgroundColor(Color.ParseColor(Bg));
        root.SetBackgroundColor(Color.ParseColor(Bg));
        displayedRunning=RelayService.Running;
        status=null;
        back=null;
        var top=Add(Horizontal(),0,root);
        var mark=new ImageView(this);
        mark.SetImageResource(Resource.Drawable.mark);
        top.AddView(mark,new Layout(Dp(36),Dp(36)){RightMargin=Dp(9)});
        var brand=Add(new LinearLayout(this){Orientation=Orientation.Vertical},0,top,0,1);
        foreach(var item in new[]{Label("Chatterbox",20,Ink,0,brand),Label(Animates.AppVersion,12,Quiet,0,brand)})
            item.LayoutParameters=new Layout(-1,-2);
        if(!blocked && operation==null && page!=Page.Room)
        {
            Btn(Profile.LightMode?"☾":"☀",()=>{ Profile.LightMode=!Profile.LightMode; Save(); Draw(); },top,flat:true)
                .ContentDescription=T("Toggle theme","切换主题","テーマを切り替え");
            Btn(new[]{"EN","中文","日本語"}[Profile.Language],()=>{
                new AlertDialog.Builder(this)!.SetItems(new[]{"English","简体中文","日本語"},(_,e)=>Guard(()=>{
                    Profile.Language=e.Which; Save(); Draw();
                }))!.Show();
            },top,flat:true);
        }
        root.AddView(scroll,new Layout(-1,0,1));
        if(blocked)
        {
            Label(T("Local data unreadable. Clear app data in Android settings to start over.","本地数据不可读，请在系统设置中清除应用数据后重试。","端末のデータを読み込めません。設定からアプリデータを消去してください。"),16,Alert,24);
            return;
        }
        if(operation!=null)
        {
            Label(note,22,Ink,32);
            Add(new ProgressBar(this),24);
            back=()=>operation?.Cancel();
            Primary(T("Cancel","取消","キャンセル"),back);
        }
        else
        {
            if(note!="") Label(note,16,Alert,16);
            switch(page)
            {
                case Page.Manager: Manager(); break;
                case Page.Pick: Pick(); break;
                case Page.Connect: Connect(); break;
                case Page.Invite: Invite(); break;
                case Page.Home: Home(); break;
                case Page.Room: Room(Profile.Groups[index]); break;
                case Page.Account: AccountPage(); break;
                case Page.Nicknames: NicknamePage(); break;
            }
            if(back!=null) Btn("←  "+T("Back","返回","戻る"),back,flat:true);
        }
        scroll.ScrollTo(0,0);
    }
}
