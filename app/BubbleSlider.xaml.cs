using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chatterbox;

// Two native sliders share one rail, keeping both ends keyboard and screen reader accessible.
// A single value uses just the upper thumb.
public partial class BubbleSlider : UserControl
{
    readonly bool range;
    readonly Action<int,int> changed;
    Slider? dragging;
    double anchor;
    bool adjusting;

    internal BubbleSlider(string title, int limit, Action<int> update)
        : this(null,title,1,limit,(_,value)=>update(value)) {}

    internal BubbleSlider(string? lowLabel, string highLabel, int low, int high, Action<int,int> update)
    {
        InitializeComponent();
        changed = update;
        range = lowLabel != null;
        foreach (var slider in new[]{ Low, High })
        {
            slider.Minimum = range ? 0 : 1;
            slider.Maximum = range ? Group.DelayCeiling / 1000.0 : Group.MaxLimit;
            slider.SmallChange = slider.TickFrequency = range ? 0.1 : 1;
            slider.LargeChange = range ? 0.5 : 5;
        }
        if (range) AutomationProperties.SetName(Low,lowLabel!);
        else Low.Visibility = Visibility.Collapsed;
        AutomationProperties.SetName(High,highLabel);
        Low.Value = range ? Math.Min(low,high)/1000.0 : 1;
        High.Value = range ? Math.Max(low,high)/1000.0 : high;
        Low.ValueChanged += Update;
        High.ValueChanged += Update;
        Paint();
    }

    void Paint()
    {
        Before.Width = new GridLength(Low.Value - Low.Minimum, GridUnitType.Star);
        Active.Width = new GridLength(High.Value - Low.Value, GridUnitType.Star);
        After.Width = new GridLength(High.Maximum - High.Value, GridUnitType.Star);
    }

    void Update(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (adjusting) return;
        adjusting = true;
        try
        {
            var slider = (Slider)sender;
            double snapped = slider.Minimum + Math.Round((e.NewValue-slider.Minimum)/slider.TickFrequency)*slider.TickFrequency;
            slider.Value = slider == Low ? Math.Min(snapped,High.Value) : Math.Max(snapped,Low.Value);
            Paint();
            if (Math.Abs(e.OldValue-slider.Value) > 0.00001)
                changed((int)Math.Round(Low.Value*1000),(int)Math.Round(High.Value*(range ? 1000 : 1)));
        }
        finally { adjusting = false; }
    }

    double ValueAt(MouseEventArgs e)
    {
        double ratio = (e.GetPosition(Surface).X-11)/Math.Max(1,Surface.ActualWidth-22);
        return High.Minimum + Math.Clamp(ratio,0,1)*(High.Maximum-High.Minimum);
    }

    void StartDrag(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (!Surface.CaptureMouse()) return;
        anchor = ValueAt(e);
        if (range && Low.Value == High.Value && Math.Abs(anchor-Low.Value) < High.TickFrequency/2)
        {
            // Coincident thumbs: wait for the direction before choosing which end moves.
            dragging = null;
            return;
        }
        dragging = range && Math.Abs(anchor-Low.Value) < Math.Abs(anchor-High.Value) ? Low : High;
        dragging.Focus();
        dragging.Value = anchor;
    }

    void Drag(object sender, MouseEventArgs e)
    {
        if (!Surface.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
        double value = ValueAt(e);
        if (dragging == null)
        {
            if (Math.Abs(value-anchor)<0.00001) return;
            dragging = value < anchor ? Low : High;
            dragging.Focus();
        }
        dragging.Value = value;
        e.Handled = true;
    }

    void EndDrag(object sender, MouseButtonEventArgs e)
    {
        if (!Surface.IsMouseCaptured) return;
        Surface.ReleaseMouseCapture();
        e.Handled = true;
    }

    void LostDrag(object sender, MouseEventArgs e) => dragging = null;
}
