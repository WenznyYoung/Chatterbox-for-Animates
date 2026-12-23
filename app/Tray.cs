using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Forms=System.Windows.Forms;
using Point=System.Drawing.Point;

namespace Chatterbox;

public partial class MainWindow
{
    readonly Forms.ContextMenuStrip menu=new();
    readonly Forms.NotifyIcon tray=new();
    readonly Icon trayIcon=MakeIcon();
    bool exiting;

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    static Icon MakeIcon()
    {
        using var image=new Bitmap(64,64);
        using var g=Graphics.FromImage(image);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var ink=new SolidBrush(Color.FromArgb(16,24,32));
        using var green=new SolidBrush(Color.FromArgb(154,217,208));
        using var gold=new SolidBrush(Color.FromArgb(250,193,134));
        g.FillEllipse(ink,0,0,64,64);
        g.FillEllipse(green,6,10,37,31);
        g.FillPolygon(green,new Point[]{new(13,32),new(9,46),new(25,38)});
        g.FillEllipse(ink,20,21,42,36);
        g.FillEllipse(gold,24,25,34,28);
        g.FillPolygon(gold,new Point[]{new(49,41),new(54,57),new(38,49)});
        var handle=image.GetHicon();
        try {using var icon=System.Drawing.Icon.FromHandle(handle);return (Icon)icon.Clone();}
        finally {DestroyIcon(handle);}
    }

    internal void SaveIcon(Stream stream) => trayIcon.Save(stream);

    void SetupTray()
    {
        menu.Items.Add(T("Open","显示窗口","表示"),null,(_,_)=>RestoreWindow());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(T("Quit","退出程序","終了"),null,(_,_)=>ExitFromTray());
        tray.ContextMenuStrip=menu;
        tray.Icon=trayIcon;
        tray.Text="Chatterbox for Animates";
        tray.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Left) RestoreWindow();};
        Icon=Imaging.CreateBitmapSourceFromHIcon(trayIcon.Handle,Int32Rect.Empty,
            System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
        Logo.Source=Icon;
        tray.Visible=true;
    }

    internal void RestoreWindow()
    {
        if(exiting) return;
        if(!IsVisible) Show();
        WindowState=WindowState.Normal;
        Activate();
    }

    internal void AllowShutdown()=>exiting=true;

    internal void ExitFromTray()
    {
        AllowShutdown();
        running?.Cancel();
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if(exiting) return;
        e.Cancel=true;
        Hide();
    }

    void DisposeTray()
    {
        tray.Visible=false;
        tray.Dispose();
        menu.Dispose();
        trayIcon.Dispose();
    }
}
