using Android.Graphics;
using Android.Views;
using static Chatterbox.Program;

namespace Chatterbox;

public sealed partial class MainActivity
{
    void DelayControl(Group draft)
    {
        var text=Label("",16,Ink,16);
        void Update() => text.Text=T("Bubble interval","气泡间隔","吹き出しの間隔")+
            $"   {draft.MinDelayMs/1000.0:0.0} – {draft.MaxDelayMs/1000.0:0.0} s";
        Update();
        var range=Add(new DelayRange(this,draft,Update));
        range.SetMinimumHeight(Dp(52));
        range.ContentDescription=T("Drag either end to adjust the interval","拖动两端调节气泡间隔","両端をドラッグして間隔を調整");
    }

    sealed class DelayRange(MainActivity owner,Group draft,Action changed): View(owner)
    {
        readonly Paint brush=new(PaintFlags.AntiAlias);
        bool low;
        float Margin => owner.Dp(22);
        float Position(int ms) => Margin+(Width-2*Margin)*ms/Group.DelayCeiling;
        protected override void OnDraw(Canvas canvas)
        {
            float y=Height/2f, left=Position(draft.MinDelayMs),right=Position(draft.MaxDelayMs);
            brush.StrokeWidth=owner.Dp(5);
            brush.Color=Color.ParseColor(owner.Surface);
            canvas.DrawLine(Margin,y,Width-Margin,y,brush);
            brush.Color=Color.ParseColor(owner.Mint);
            canvas.DrawLine(left,y,right,y,brush);
            canvas.DrawCircle(left,y,owner.Dp(10),brush);
            canvas.DrawCircle(right,y,owner.Dp(10),brush);
        }
        public override bool OnTouchEvent(MotionEvent? e)
        {
            if(e==null || Width<=Margin*2) return false;
            float x=e.GetX();
            if(e.Action==MotionEventActions.Down)
            {
                Parent!.RequestDisallowInterceptTouchEvent(true);
                low=x<(Position(draft.MinDelayMs)+Position(draft.MaxDelayMs))/2;
            }
            if(e.Action is MotionEventActions.Up or MotionEventActions.Cancel)
                Parent!.RequestDisallowInterceptTouchEvent(false);
            if(e.Action is MotionEventActions.Down or MotionEventActions.Move)
            {
                int value=(int)Math.Round((x-Margin)/(Width-2*Margin)*20)*100;
                if(low) draft.MinDelayMs=Math.Min(draft.MaxDelayMs,value);
                else draft.MaxDelayMs=Math.Max(draft.MinDelayMs,value);
                changed();
                Invalidate();
            }
            return true;
        }
    }
}
