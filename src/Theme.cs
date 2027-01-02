using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingFrame {
internal static class Ui {
    public static readonly Color Ink=Color.FromArgb(27,37,63),Sub=Color.FromArgb(90,107,132),
        Border=Color.FromArgb(222,229,239),Background=Color.FromArgb(244,247,252),
        Blue=Color.FromArgb(48,82,219),Soft=Color.FromArgb(231,237,255),Mint=Color.FromArgb(79,235,193),
        Night=Color.FromArgb(25,35,57),Red=Color.FromArgb(214,54,73);
    public static readonly Font Body=Font(10),Tiny=Font(9),Bold=Font(10,true),Title=Font(15,true),Caption=Font(11,true),Symbol=new Font("Segoe MDL2 Assets",12);
    public static readonly Icon Logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    public static Font Font(float size,bool bold=false){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
    public static GraphicsPath Shape(Rectangle r,int radius){
        var p=new GraphicsPath();radius=Math.Max(0,Math.Min(radius,Math.Min(r.Width,r.Height)/2));if(radius==0){p.AddRectangle(r);return p;}int d=2*radius;
        p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Round(Graphics g,Rectangle r,int radius,Color fill,Color? line=null){
        if(r.Width<=0||r.Height<=0)return;var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        using(var shape=Shape(r,radius))using(var brush=new SolidBrush(fill)){
            g.FillPath(brush,shape);
            if(line.HasValue)using(var pen=new Pen(line.Value))g.DrawPath(pen,shape);
        }
        g.Restore(state);
    }
    public static void Text(Graphics g,string s,Font f,Color color,Rectangle rect,bool center=false){
        TextRenderer.DrawText(g,s,f,rect,color,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|
            TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    public static Label Label(Control parent,string content,int x,int y,int w,int h,Font f,Color c){
        var label=new Label{Text=content,Font=f,ForeColor=c,TextAlign=ContentAlignment.MiddleLeft,Bounds=new Rectangle(x,y,w,h),BackColor=Color.Transparent,UseMnemonic=false};
        parent.Controls.Add(label);return label;
    }
    public static Tile Button(Control parent,string text,int x,int y,int w,int h,Action click,int style=0,string glyph="",Color? surface=null){
        var b=new Tile(){Text=text,Bounds=new Rectangle(x,y,w,h),Style=style,Glyph=glyph,BackColor=surface??parent.BackColor};
        b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
    }
    public static void Error(string s){MessageBox.Show(s,"轻帧",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    public static void SetRound(Form f,int radius){
        using(var p=Shape(f.ClientRectangle,radius)){
            var old=f.Region;f.Region=new Region(p);if(old!=null)old.Dispose();
        }
    }
}


internal sealed class Motion:IDisposable {
    readonly Timer timer=new Timer{Interval=16};
    readonly Control owner;
    bool disposed;
    readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
    float start,end;
    public float Value{get;private set;}
    public Motion(Control c){owner=c;timer.Tick+=delegate{
        float t=Math.Min(1f,watch.ElapsedMilliseconds/145f);
        Value=start+(end-start)*(1-(1-t)*(1-t)*(1-t));owner.Invalidate();if(t>=1)timer.Stop();
    };}
    public void Set(float v,bool immediate=false){
        if(disposed)return;
        if(immediate||!owner.IsHandleCreated||!owner.Visible){start=end=Value=v;timer.Stop();owner.Invalidate();return;}
        if(end==v&&(timer.Enabled||Value==v))return;
        start=Value;end=v;watch.Restart();timer.Start();
    }
    public static Color Mix(Color a,Color b,float t){return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));}
    public void Dispose(){if(disposed)return;disposed=true;timer.Dispose();}
}
internal class Tile:Button {
    public int Style;public string Glyph="";public ToolIcon? VectorIcon {get;set;}
    bool hover,press;
    readonly Motion motion;
    public Tile(){
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;Font=Ui.Bold;UseMnemonic=false;
        motion=new Motion(this);
    }
    void Animate(){if(motion!=null)motion.Set(!Enabled?0:press?1:hover?.65f:0);}
    protected override void OnMouseEnter(EventArgs e){hover=true;Animate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=press=false;Animate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left)press=true;Animate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){press=false;Animate();base.OnMouseUp(e);}
    protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){press=false;Animate();}base.OnMouseCaptureChanged(e);}
    protected override void OnEnabledChanged(EventArgs e){Animate();Invalidate();base.OnEnabledChanged(e);}
    protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){press=false;Animate();Invalidate();base.OnLostFocus(e);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space){press=true;Animate();}base.OnKeyDown(e);}
    protected override void OnKeyUp(KeyEventArgs e){if(e.KeyCode==Keys.Space){press=false;Animate();}base.OnKeyUp(e);}
    protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(BackColor);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);float t=motion.Value;
        Color bg=Style==1?Ui.Blue:Style==2?Ui.Soft:Style==3?Ui.Red:Style==4?Ui.Night:Color.White;
        Color fg=(Style==1||Style==3||Style==4)?Color.White:Style==2?Ui.Blue:Ui.Ink;
        Color line=Style==0?Ui.Border:bg;
        if(!Enabled){fg=Ui.Sub;bg=line=Ui.Border;}
        else{bg=Motion.Mix(bg,Style==0?Ui.Soft:ControlPaint.Dark(bg,.28f),t);line=Style==0?Motion.Mix(Ui.Border,Ui.Blue,t):bg;}
        int inset=press?2:1,r=Math.Max(4,Height/5);
        Ui.Round(g,new Rectangle(inset,inset,Width-inset*2-1,Height-inset*2-1),r,bg,line);
        var area=ClientRectangle;
        if(VectorIcon.HasValue){
            int d=Math.Max(1,Math.Min(24,Math.Min(Width,Height)-12));
            ToolIcons.Draw(g,VectorIcon.Value,new Rectangle((Width-d)/2,(Height-d)/2,d,d),fg);
        }else if(Glyph.Length>0){
            int gw=Math.Max(22,Height/2);int x=Math.Max(0,(Width-gw-TextRenderer.MeasureText(Text,Font).Width)/2);
            Ui.Text(g,Glyph,Ui.Symbol,fg,new Rectangle(x,0,gw,Height),true);area.X+=gw;area.Width-=gw;
        }
        if(!VectorIcon.HasValue)Ui.Text(g,Text,Font,fg,area,true);
        if(Focused&&ShowFocusCues){using(var path=Ui.Shape(Rectangle.Inflate(ClientRectangle,-5,-5),Math.Max(2,r-3)))
        using(var pen=new Pen(Style==0?Ui.Blue:Color.White)){g.SmoothingMode=SmoothingMode.AntiAlias;pen.DashStyle=DashStyle.Dot;g.DrawPath(pen,path);}}
    }
    protected override void Dispose(bool disposing){if(disposing&&motion!=null)motion.Dispose();base.Dispose(disposing);}
}
internal class Switch:Control {
    bool value;
    readonly Motion motion;
    public bool Checked{get{return value;}set{if(this.value==value)return;this.value=value;motion.Set(value?1:0);AccessibilityNotifyClients(AccessibleEvents.StateChange,-1);}}
    public Switch(){
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        Size=new Size(44,26);Cursor=Cursors.Hand;BackColor=Color.White;TabStop=true;AccessibleRole=AccessibleRole.CheckButton;motion=new Motion(this);
    }
    protected override void OnClick(EventArgs e){Focus();Checked=!Checked;base.OnClick(e);}
    protected override bool IsInputKey(Keys k){return (k&Keys.KeyCode)==Keys.Enter||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space||e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Checked=!Checked;}base.OnKeyDown(e);}
    protected override void OnVisibleChanged(EventArgs e){if(motion!=null&&Visible)motion.Set(value?1:0,true);base.OnVisibleChanged(e);}
    protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
    protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(BackColor);}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);
        int h=Math.Max(10,Height-4),w=Width-4,d=h-6;
        Ui.Round(g,new Rectangle(2,2,w,h),h/2,Motion.Mix(Color.FromArgb(180,191,210),Ui.Blue,motion.Value),Focused&&ShowFocusCues?Ui.Ink:(Color?)null);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.FillEllipse(Brushes.White,5+(w-6-d)*motion.Value,5,d,d);
    }
    protected override void Dispose(bool disposing){if(disposing&&motion!=null)motion.Dispose();base.Dispose(disposing);}
}
internal class HotField:Control {
    public int Binding;
    public string Hint="";
    public HotField(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;Font=Ui.Bold;BackColor=Color.White;}
    protected override void OnClick(EventArgs e){Focus();base.OnClick(e);}
    protected override void OnGotFocus(EventArgs e){Hint="按下新快捷键";Invalidate();base.OnGotFocus(e);}
    protected override void OnLostFocus(EventArgs e){Hint="";Invalidate();base.OnLostFocus(e);}
    protected override bool IsInputKey(Keys k){return (k&Keys.KeyCode)!=Keys.Tab&&(k&Keys.KeyCode)!=Keys.Escape;}
    protected override void OnKeyDown(KeyEventArgs e){
        e.SuppressKeyPress=true;int k=Options.Normalize((int)e.KeyData);
        if(Options.Valid(k)){Binding=k;Hint="";}
        else if(e.KeyCode!=Keys.ShiftKey&&e.KeyCode!=Keys.ControlKey&&e.KeyCode!=Keys.Menu)Hint="请组合 Ctrl / Alt 与字符键";
        Invalidate();
    }
    protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(BackColor);}
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);Ui.Round(e.Graphics,new Rectangle(1,1,Width-3,Height-3),Math.Max(4,Height/5),Focused?Ui.Soft:Ui.Background,Focused?Ui.Blue:Ui.Border);Ui.Text(e.Graphics,Hint.Length>0?Hint:Options.Display(Binding),Font,Ui.Blue,ClientRectangle,true);}
}
}
