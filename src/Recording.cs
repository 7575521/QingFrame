using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace QingFrame {
internal sealed class Recording:Form {
    readonly Rectangle area;
    readonly Action<Bitmap,Rectangle,bool> capture;
    readonly Options options;
    readonly Stopwatch clock=new Stopwatch();
    readonly object gate=new object();
    readonly Timer display=new Timer{Interval=200};
    readonly Tile pause,stop;
    Point dragStart;
    bool dragging;
    volatile bool paused,ending,ready;
    public Action<string,string> Done;
    public static Size Fit(Size area,int limit){
        double scale=Math.Min(1,Math.Min(limit*16.0/(9*area.Width),limit/(double)area.Height));
        return new Size(Math.Max(32,((int)(area.Width*scale))&~1),Math.Max(32,((int)(area.Height*scale))&~1));
    }
    public Recording(Rectangle area,Options options,Action<Bitmap,Rectangle,bool> source=null){
        capture=source??Desktop.Frame;
        this.area=area;this.options=options;Text="轻帧 · 正在录制";Icon=Ui.Logo;TopMost=true;ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(290,50);BackColor=Ui.Night;DoubleBuffered=true;Ui.SetRound(this,12);
        Rectangle work=Screen.FromRectangle(area).WorkingArea;
        int x=Desktop.Clamp(area.Right-Width,work.Left+8,work.Right-Width-8);
        int y=area.Bottom+9;
        if(y+Height>=work.Bottom)y=area.Top-Height-9;
        if(y<work.Top)y=work.Top+10;
        Location=new Point(x,y);
        pause=Ui.Button(this,"暂停",116,7,70,36,Pause,4);
        stop=Ui.Button(this,"停止",189,7,94,36,Stop,3,"\uE71A");
        pause.Enabled=false;display.Tick+=delegate{Invalidate(new Rectangle(0,0,114,Height));};
        display.Start();
    }
    protected override async void OnShown(EventArgs e){
        base.OnShown(e);
        Desktop.SetWindowDisplayAffinity(Handle,0x11);
        Update();
        string result=null,error=null;
        try{result=await Task.Run(()=>WriteMovie());}
        catch(Exception ex){error="录制未完成，请检查保存目录、可用空间和编码组件。\r\n"+ex.Message;}
        finally{
            display.Stop();display.Dispose();
            if(!IsDisposed){Hide();Dispose();}
            if(Done!=null)Done(result,error);
        }
    }
    long Ticks{get{lock(gate)return clock.Elapsed.Ticks;}}
    string WriteMovie(){
        var path=options.NewPath(".mp4");
        var tmp=Path.Combine(options.Folder,Path.GetFileNameWithoutExtension(path)+".writing.mp4");
        var target=Fit(area.Size,options.Limit);
        long dt=10000000L/options.Rate;long next=0,previous=-1;
        int frames=0;
        try{
            using(var movie=new Movie(tmp,target,options.Rate))
            using(var current=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppRgb))
            using(var scaled=target==area.Size?null:new Bitmap(target.Width,target.Height,PixelFormat.Format32bppRgb)){
                lock(gate)clock.Start();
                ready=true;
                BeginInvoke(new Action(()=>{if(!ending)pause.Enabled=true;}));
                while(!ending||frames==0){
                    if(paused&&!ending){System.Threading.Thread.Sleep(30);continue;}
                    long now=Ticks;
                    if(now<next && frames!=0){System.Threading.Thread.Sleep((int)Math.Max(1,Math.Min(15,(next-now)/10000)));continue;}
                    long ts=frames==0?0:Math.Max(previous+1,now);
                    capture(current,area,options.Pointer);
                    if(scaled!=null)using(var g=Graphics.FromImage(scaled)){
                        g.CompositingMode=CompositingMode.SourceCopy;
                        g.InterpolationMode=InterpolationMode.Bilinear;
                        g.DrawImage(current,new Rectangle(Point.Empty,target),0,0,current.Width,current.Height,GraphicsUnit.Pixel);
                    }
                    movie.Frame(scaled??current,ts,dt);frames++;previous=ts;
                    next+=dt;
                    if(next<now)next=now+dt;
                }
            }
            File.Move(tmp,path);return path;
        }catch{
            if(frames==0){try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
            throw;
        }
    }
    void Pause(){
        if(!ready||ending)return;
        lock(gate){
            if(paused){clock.Start();paused=false;}else{paused=true;clock.Stop();}
        }
        pause.Text=paused?"继续":"暂停";Text=paused?"轻帧 · 已暂停":"轻帧 · 正在录制";Invalidate();
    }
    public void Stop(){
        if(ending)return;
        ending=true;pause.Enabled=stop.Enabled=false;stop.Text="保存中";stop.Glyph="";Invalidate();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Stop();}
        base.OnFormClosing(e);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var brush=new SolidBrush(paused?Color.Gold:Color.FromArgb(255,87,105)))g.FillEllipse(brush,14,20,10,10);
        var time=TimeSpan.FromTicks(Ticks);
        string caption=ready?((int)time.TotalHours).ToString("00")+time.ToString(@"\:mm\:ss"):"准备中";
        Ui.Text(g,caption,Ui.Bold,Color.White,new Rectangle(28,0,84,50),true);
    }
    protected override void OnMouseDown(MouseEventArgs e){dragStart=e.Location;dragging=true;Capture=true;}
    protected override void OnMouseMove(MouseEventArgs e){if(dragging)Location=new Point(Left+e.X-dragStart.X,Top+e.Y-dragStart.Y);}
    protected override void OnMouseUp(MouseEventArgs e){Capture=false;dragging=false;}
}
}
