using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace QingFrame {
// Units are tenths of a degree. Hysteresis keeps a detent stable instead of flickering.
internal sealed class AngleDetent {
    const int Step=450, Enter=40, Exit=75;
    int? held;
    public void Reset(){held=null;}
    public int Filter(int raw,bool bypass=false){
        if(bypass){Reset();return raw;}
        if(held.HasValue){
            if(Math.Abs(raw-held.Value)<=Exit)return held.Value;
            held=null;
        }
        int nearest=(int)Math.Round(raw/(double)Step,MidpointRounding.AwayFromZero)*Step;
        if(Math.Abs(raw-nearest)<=Enter){held=nearest;return nearest;}
        return raw;
    }
}

// Preserve the native trackbar's keyboard, visual theme and accessibility.
// Only left-mouse dragging is handled here, so snapping never affects direct numeric input.
internal sealed class DetentTrackBar : TrackBar {
    readonly AngleDetent detent=new AngleDetent();
    bool dragging;
    int pointerOffset;
    [StructLayout(LayoutKind.Sequential)]
    struct Rect {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern IntPtr SendRect(IntPtr window,int message,IntPtr wParam,ref Rect rect);
    const int GetThumbRect=0x419,GetChannelRect=0x41A;
    Rectangle ReadRect(int msg){
        var r=new Rect();SendRect(Handle,msg,IntPtr.Zero,ref r);
        return Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
    }
    internal int RawAt(int x){
        var track=ReadRect(GetChannelRect);
        double ratio=Math.Max(0,Math.Min(1,(x-track.Left)/(double)Math.Max(1,track.Width)));
        return Minimum+(int)Math.Round(ratio*(Maximum-Minimum));
    }
    internal int XAt(int raw){
        var track=ReadRect(GetChannelRect);
        return track.Left+(int)Math.Round(track.Width*(raw-Minimum)/(double)Math.Max(1,Maximum-Minimum));
    }
    void UpdateDrag(int x){
        int raw=RawAt(x-pointerOffset);
        Value=Math.Max(Minimum,Math.Min(Maximum,detent.Filter(raw,(ModifierKeys&Keys.Shift)!=0)));
    }
    protected override void WndProc(ref Message m){
        const int LeftDown=0x201,LeftUp=0x202,LeftDouble=0x203,MouseMove=0x200;
        if(m.Msg==LeftDown||m.Msg==LeftDouble){
            int x=unchecked((short)(long)m.LParam),y=unchecked((short)((long)m.LParam>>16));
            Focus();detent.Reset();dragging=true;
            var thumb=ReadRect(GetThumbRect);
            pointerOffset=thumb.Contains(x,y)?x-XAt(Value):0;
            Capture=true;OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,x,y,0));
            UpdateDrag(x);return;
        }
        if(m.Msg==MouseMove&&dragging){
            int x=unchecked((short)(long)m.LParam),y=unchecked((short)((long)m.LParam>>16));
            UpdateDrag(x);OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,x,y,0));return;
        }
        if(m.Msg==LeftUp&&dragging){
            int x=unchecked((short)(long)m.LParam),y=unchecked((short)((long)m.LParam>>16));
            UpdateDrag(x);dragging=false;detent.Reset();
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,x,y,0));Capture=false;return;
        }
        base.WndProc(ref m);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        if(!Capture){dragging=false;detent.Reset();}
        base.OnMouseCaptureChanged(e);
    }
}
}