using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

namespace QingFrame {
internal sealed class Selection:Form {
    readonly Rectangle screen;
    readonly Bitmap image;
    readonly List<Rectangle> windows;
    readonly bool align;
    readonly Mode mode;
    readonly Job[] actions;
    readonly string[] names;
    readonly int[] widths={50,50,50,50,50,50,50};
    readonly Options config;
    readonly Func<IWin32Window,Bitmap,bool,bool,bool> exporter;
    readonly ToolTip tips=new ToolTip{InitialDelay=450,ReshowDelay=100,AutoPopDelay=2500,ShowAlways=true};
    EditorSession editor;
    CaptureCursor reticle;
    internal bool UsesNativeReticle{get{return reticle!=null;}}
    Cursor SelectionCursor{get{return AssistVisible&&config.CaptureCrosshair&&reticle!=null?reticle.Value:Cursors.Cross;}}
    Bitmap readImage;
    public bool EditorExported{get;private set;}
    bool mouseInside=true;
    bool AssistEnabled{get{return config!=null&&mode==Mode.Shot&&(config.CaptureCrosshair||config.CaptureMagnifier);}}
    bool AssistVisible{get{return AssistEnabled&&mouseInside&&editor==null&&(!fixedArea||moving)&&!sliding;}}
    internal EditorSession InlineEditor{get{return editor;}}
    internal Bitmap TakeReadImage(){var result=readImage;readImage=null;return result;}
    Rectangle selected,start,anchor;
    Point down,mouse;
    bool fixedArea,dragged,moving;
    int edge,pressed=-1,hover=-1;
    bool sliding;
    int round;
    public int Radius {get{return Screenshot.Limit(selected,round);}}
    int MaxRadius {get{return Math.Min(128,Math.Min(selected.Width,selected.Height)/2);}}
    bool Corners {get{return mode!=Mode.Text;}}
    public Job Choice=Job.Cancel;
    public bool SaveAs;
    public Rectangle Area {get{var a=selected;a.Offset(screen.Location);return a;}}
    const int LeftEdge=1,RightEdge=2,TopEdge=4,BottomEdge=8;
    static readonly Color Accent=Color.FromArgb(75,237,198);
    public Selection(Rectangle rect,Bitmap source,List<Rectangle> windows,bool snap,Mode mode,Options config=null,
        Func<IWin32Window,Bitmap,bool,bool,bool> exporter=null){
        this.screen=rect;this.image=source;this.windows=windows;this.mode=mode;this.align=snap;this.config=config;this.exporter=exporter;
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;
        AutoScaleMode=AutoScaleMode.None;Bounds=rect;Cursor=Cursors.Cross;KeyPreview=true;DoubleBuffered=true;Text="轻帧 · 选择画面";
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.UserPaint,true);
        actions=mode==Mode.Video?new[]{Job.Record,Job.Copy,Job.Save,Job.Edit,Job.Read,Job.Full,Job.Cancel}:
            mode==Mode.Text?new[]{Job.Read,Job.Copy,Job.Save,Job.Edit,Job.Record,Job.Full,Job.Cancel}:
            new[]{Job.Copy,Job.Save,Job.Edit,Job.Read,Job.Record,Job.Full,Job.Cancel};
        names=Array.ConvertAll(actions,j=>j==Job.Copy?"复制":j==Job.Save?"保存":j==Job.Edit?"编辑":j==Job.Read?"提取文字":j==Job.Record?"开始录屏":j==Job.Full?"全屏":"×");
        names[0]+=" (Enter)";
        mouse=new Point(Cursor.Position.X-screen.Left,Cursor.Position.Y-screen.Top);
        selected=WindowAt(mouse);
        if(AssistEnabled&&config.CaptureCrosshair){reticle=CaptureCursor.TryCreate();Cursor=SelectionCursor;}
    }
    protected override void OnShown(EventArgs e){base.OnShown(e);Bounds=screen;Activate();Desktop.SetForegroundWindow(Handle);Focus();}
    Rectangle WindowAt(Point p){
        if(align && (ModifierKeys&Keys.Alt)==0)foreach(var w in windows)if(w.Contains(p))return w;
        return Rectangle.Empty;
    }
    static int SnapSide(int x,int a,int b){
        return Math.Abs(x-a)<=6?a:Math.Abs(x-b)<=6?b:x;
    }
    Point SnapPoint(Point p){
        if(!anchor.IsEmpty&&(ModifierKeys&Keys.Alt)==0)
            return new Point(SnapSide(p.X,anchor.Left,anchor.Right),SnapSide(p.Y,anchor.Top,anchor.Bottom));
        return p;
    }
    int Edge(Point p){
        if(!fixedArea||!Rectangle.Inflate(selected,6,6).Contains(p))return 0;
        int result=0;
        if(Math.Abs(p.X-selected.Left)<6)result|=LeftEdge;else if(Math.Abs(p.X-selected.Right)<6)result|=RightEdge;
        if(Math.Abs(p.Y-selected.Top)<6)result|=TopEdge;else if(Math.Abs(p.Y-selected.Bottom)<6)result|=BottomEdge;
        return result;
    }
    int BarWidth {get{int sum=12;foreach(int w in widths)sum+=w;return sum;}}
    Rectangle Bar(){
        var p=new Point(selected.Right-1,selected.Bottom-1);
        var work=Desktop.LocalWork(this,p);
        if(work.IsEmpty)work=ClientRectangle;
        int w=BarWidth,x=Desktop.Clamp(selected.Right-w,work.Left+6,work.Right-w-6);
        int height=Corners?83:47;
        int y=selected.Bottom+11;
        if(y+height+3>work.Bottom)y=selected.Top-height-11;
        if(y<work.Top+4)y=work.Bottom-height-10;
        return new Rectangle(x,Desktop.Clamp(y,work.Top+5,work.Bottom-height-5),w,height);
    }
    Rectangle Slider(){
        var b=Bar();return new Rectangle(b.Left+54,b.Top+53,Math.Max(1,b.Width-140),22);
    }
    bool SliderAt(Point p){return Corners&&fixedArea&&!moving&&p.Y>=Bar().Y+46&&Bar().Contains(p);}
    void SetRadius(Point p){
        var s=Slider();round=Desktop.Clamp((int)Math.Round((p.X-s.Left)*MaxRadius/(double)Math.Max(1,s.Width)),0,MaxRadius);
        Invalidate();
    }
    int ButtonAt(Point p){
        if(!fixedArea||moving)return -1;
        var b=Bar();if(!b.Contains(p)||p.Y>=b.Top+46)return -1;
        int x=b.Left+6;
        for(int i=0;i<widths.Length;i++){x+=widths[i];if(p.X<x)return i;}return -1;
    }
    Rectangle MonitorAt(Point p){
        var r=Screen.FromPoint(PointToScreen(p)).Bounds;r.Offset(-screen.Left,-screen.Top);
        return Rectangle.Intersect(ClientRectangle,r);
    }
    Rectangle WorkAt(Point p){var work=Desktop.LocalWork(this,p);return work.IsEmpty?ClientRectangle:work;}
    Rectangle HintBounds(Point p){
        var work=WorkAt(p);int width=Math.Min(544,work.Width);
        return new Rectangle(work.Left+(work.Width-width)/2,work.Top+20,width,42);
    }
    Rectangle DimensionTag(Point p,bool assist){
        if(selected.Width<1||selected.Height<1)return Rectangle.Empty;
        var work=WorkAt(p);
        var obstacle=moving?Rectangle.Empty:fixedArea?Bar():HintBounds(p);
        var lens=assist&&config!=null&&config.CaptureMagnifier?CaptureAssist.Lens(p,work):Rectangle.Empty;
        return InlineLayout.SizeTag(selected,work,obstacle,lens);
    }
    void InvalidateAssist(Point p){
        if(!AssistEnabled)return;
        if(config.CaptureMagnifier&&!selected.IsEmpty){Invalidate(DimensionTag(p,true));Invalidate(DimensionTag(p,false));}
        if(!config.CaptureMagnifier&&reticle!=null)return;
        if(config.CaptureCrosshair&&reticle==null){
            var cross=CaptureAssist.CrossBounds(p,MonitorAt(p));if(!cross.IsEmpty)Invalidate(cross);
        }
        if(config.CaptureMagnifier){var lens=CaptureAssist.Lens(p,WorkAt(p));if(!lens.IsEmpty)Invalidate(Rectangle.Inflate(lens,2,2));}
    }
    bool StartInline(){
        if(exporter==null||editor!=null||selected.Width<2||selected.Height<2)return false;
        // The frozen desktop remains the only screenshot source; neither tools nor assist UI can appear in output.
        try{
            ImageDocument.Validate(selected.Width,selected.Height);
            using(var source=Screenshot.Crop(image,selected,0)){
                var work=WorkAt(mouse);work.Inflate(-4,-4);
                if(work.Width<220||work.Height<160)work=ClientRectangle;
                editor=new EditorSession(this,source,exporter,config==null||config.EditorMiniMap,selected,work,
                    ()=>{EditorExported=true;},InlineAction);
                editor.Radius=round;
            }
            fixedArea=true;moving=false;hover=-1;pressed=-1;tips.Hide(this);Cursor=Cursors.Default;
            Invalidate();return true;
        }catch(Exception ex){Ui.Error("无法启动选区编辑：\r\n"+ex.Message);return false;}
    }
    void InlineAction(Job job,Bitmap result){
        if(job==Job.Read){
            readImage=ImageDocument.Clone(result);Choice=Job.Read;Close();return;
        }
        if(job==Job.Record){Choice=Job.Record;Close();return;}
        round=editor.Radius;var previous=editor;editor=null;previous.Dispose();
        Cursor=Cursors.Cross;Focus();hover=-1;fixedArea=true;
        if(job==Job.Full){Finish(Job.Full);return;}
        // Back to the same region — move/resize its handles, or press E to resume editing.
        Invalidate();
    }
    void Finish(Job job){
        if(job==Job.Cancel){Choice=job;Close();return;}
        if(job==Job.Full){
            var monitor=Screen.FromPoint(PointToScreen(mouse)).Bounds;
            monitor.Offset(-screen.Left,-screen.Top);
            selected=Rectangle.Intersect(monitor,ClientRectangle);fixedArea=true;hover=-1;Invalidate();if(mode==Mode.Shot)StartInline();return;
        }
        if(selected.Width<2 || selected.Height<2)return;
        if(job==Job.Edit&&exporter!=null){StartInline();return;}
        if(job==Job.Record&&(selected.Width<32||selected.Height<32)){
            Ui.Error("录屏区域至少为 32 × 32 像素，请拖动边框扩大选区。");return;
        }
        Choice=job;Close();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
        if(editor!=null)return editor.HandleKey(keyData)||base.ProcessCmdKey(ref msg,keyData);
        Keys code=keyData&Keys.KeyCode;
        if(code==Keys.Escape){Finish(Job.Cancel);return true;}
        if(moving)return base.ProcessCmdKey(ref msg,keyData);
        if(code==Keys.F || code==Keys.A && (keyData&Keys.Control)!=0){Finish(Job.Full);return true;}
        if(code==Keys.Enter){Finish(actions[0]);return true;}
        if(code==Keys.S){SaveAs=(keyData&Keys.Control)!=0;Finish(Job.Save);return true;}
        if(code==Keys.C){Finish(Job.Copy);return true;}
        if(code==Keys.E){Finish(Job.Edit);return true;}
        if(code==Keys.T){Finish(Job.Read);return true;}
        if(code==Keys.R){Finish(Job.Record);return true;}
        if(fixedArea && code>=Keys.Left && code<=Keys.Down){
            int step=(keyData&Keys.Shift)!=0?10:1;
            selected.X=Desktop.Clamp(selected.X+(code==Keys.Left?-step:code==Keys.Right?step:0),0,Width-selected.Width);
            selected.Y=Desktop.Clamp(selected.Y+(code==Keys.Up?-step:code==Keys.Down?step:0),0,Height-selected.Height);
            Invalidate();return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(editor!=null){if(e.Button==MouseButtons.Right)Close();return;}
        tips.Hide(this);
        if(e.Button==MouseButtons.Right){Finish(Job.Cancel);return;}
        if(e.Button!=MouseButtons.Left)return;
        mouse=e.Location;if(SliderAt(mouse)){sliding=true;Capture=true;SetRadius(mouse);return;}pressed=ButtonAt(mouse);
        if(pressed>=0)return;
        down=mouse;start=selected;edge=Edge(mouse);dragged=false;moving=true;Capture=true;
        anchor=WindowAt(mouse);
        Cursor=SelectionCursor;
        if(edge==0&&fixedArea&&selected.Contains(mouse))edge=16;
        if(edge==0){fixedArea=false;selected=anchor;}
        Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(editor!=null)return;
        var old=mouse;mouse=e.Location;mouseInside=true;
        if(AssistVisible&&old!=mouse){InvalidateAssist(old);InvalidateAssist(mouse);}
        if(sliding){SetRadius(mouse);return;}
        if(!moving){
            if(!fixedArea){
                if(Cursor!=SelectionCursor)Cursor=SelectionCursor;
                var w=WindowAt(mouse);
                if(w!=selected){selected=w;Invalidate();}return;
            }
            int i=ButtonAt(mouse);if(i!=hover){hover=i;Invalidate(Bar());tips.Hide(this);if(i>=0)tips.Show(names[i],this,mouse.X+12,mouse.Y+16,2200);}
            int k=Edge(mouse);
            Cursor=i>=0||SliderAt(mouse)?Cursors.Hand:k==5||k==10?Cursors.SizeNWSE:k==6||k==9?Cursors.SizeNESW:
                (k&3)!=0?Cursors.SizeWE:k!=0?Cursors.SizeNS:selected.Contains(mouse)?Cursors.SizeAll:Cursors.Cross;
            return;
        }
        if(Cursor!=SelectionCursor)Cursor=SelectionCursor;
        int dx=e.X-down.X,dy=e.Y-down.Y;
        if(!dragged&&Math.Abs(dx)<3&&Math.Abs(dy)<3)return;
        dragged=true;
        if(edge==16){
            selected=new Rectangle(Desktop.Clamp(start.X+dx,0,Width-start.Width),Desktop.Clamp(start.Y+dy,0,Height-start.Height),start.Width,start.Height);
        }else if(edge!=0){
            selected=Rectangle.FromLTRB((edge&1)!=0?Desktop.Clamp(e.X,0,start.Right-2):start.Left,
                (edge&4)!=0?Desktop.Clamp(e.Y,0,start.Bottom-2):start.Top,
                (edge&2)!=0?Desktop.Clamp(e.X,start.Left+2,Width):start.Right,
                (edge&8)!=0?Desktop.Clamp(e.Y,start.Top+2,Height):start.Bottom);
        }else{
            var a=SnapPoint(down);var b=SnapPoint(mouse);
            selected=Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)));
        }
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);mouseInside=false;InvalidateAssist(mouse);tips.Hide(this);}
    protected override void OnMouseUp(MouseEventArgs e){
        if(editor!=null||e.Button!=MouseButtons.Left)return;
        if(sliding){SetRadius(e.Location);sliding=false;Capture=false;return;}
        if(pressed>=0){
            int i=pressed;pressed=-1;if(i==ButtonAt(e.Location))Finish(actions[i]);return;
        }
        if(!moving)return;
        mouse=e.Location;moving=false;Capture=false;fixedArea=selected.Width>=2&&selected.Height>=2;
        Cursor=SelectionCursor;
        if(fixedArea&&mode==Mode.Text&&edge==0){Finish(Job.Read);return;}
        if(!fixedArea)selected=WindowAt(e.Location);
        Invalidate();
        if(fixedArea&&mode==Mode.Shot)StartInline();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){
        if(editor==null&&e.Button==MouseButtons.Left && selected.Contains(e.Location)&&ButtonAt(e.Location)<0&&!SliderAt(e.Location))Finish(actions[0]);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        var region=Rectangle.Intersect(e.ClipRectangle,ClientRectangle);
        g.DrawImage(image,region,region,GraphicsUnit.Pixel);
        var r=selected;
        using(var shade=new SolidBrush(Color.FromArgb(118,5,13,27))){
            var state=g.Save();
            if(editor==null&&r.Width>0&&r.Height>0){
                if(Radius==0)g.ExcludeClip(r);
                else using(var path=Ui.Shape(r,Radius))using(var cut=new Region(path))g.ExcludeClip(cut);
            }
            g.FillRectangle(shade,region);g.Restore(state);
        }
        if(editor!=null){using(var pen=new Pen(Accent,2))g.DrawRectangle(pen,Rectangle.Inflate(editor.Canvas.Bounds,1,1));return;}
        if(r.Width>=1 && r.Height>=1){
            if(Radius==0){using(var p=new Pen(Accent,2))g.DrawRectangle(p,r.X,r.Y,r.Width-1,r.Height-1);}
            else {
                var old=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var p=new Pen(Accent,2))using(var path=Ui.Shape(new Rectangle(r.X,r.Y,Math.Max(1,r.Width-1),Math.Max(1,r.Height-1)),Radius))g.DrawPath(p,path);
                g.Restore(old);
            }
            if(editor==null&&fixedArea&&!moving){
                int[] xs={r.Left,r.Left+r.Width/2,r.Right};int[] ys={r.Top,r.Top+r.Height/2,r.Bottom};
                using(var p=new Pen(Ui.Blue))foreach(int x in xs)foreach(int y in ys){
                    if(x==xs[1]&&y==ys[1])continue;
                    g.FillRectangle(Brushes.White,x-4,y-4,8,8);g.DrawRectangle(p,x-4,y-4,8,8);
                }
            }

        }
        if(AssistVisible&&config.CaptureCrosshair&&reticle==null)CaptureAssist.DrawCross(g,mouse,MonitorAt(mouse));
        if(fixedArea&&!moving){
            var b=Bar();Ui.Round(g,b,10,Ui.Night);
            int x=b.Left+6;
            for(int i=0;i<actions.Length;i++){
                var item=new Rectangle(x,b.Top+6,widths[i]-2,35);
                if(i==0||hover==i)Ui.Round(g,item,6,i==0?(hover==i?Color.White:Accent):Color.FromArgb(62,79,107));
                ToolIcons.Draw(g,ToolIcons.ForJob(actions[i]),new Rectangle(item.X+(item.Width-23)/2,item.Y+6,23,23),i==0?Ui.Night:Color.White);x+=widths[i];
            }
            if(Corners){
                var s=Slider();int track=s.Y+9,thumb=s.Left+(int)(s.Width*Radius/(double)Math.Max(1,MaxRadius));
                using(var p=new Pen(Color.FromArgb(73,91,119)))g.DrawLine(p,b.Left+10,b.Top+45,b.Right-10,b.Top+45);
                ToolIcons.Draw(g,ToolIcon.Radius,new Rectangle(b.Left+17,b.Top+52,22,22),Color.White);
                Ui.Round(g,new Rectangle(s.Left,track,s.Width,5),2,Color.FromArgb(77,93,121));
                if(thumb>s.Left)Ui.Round(g,new Rectangle(s.Left,track,thumb-s.Left,5),2,Accent);
                var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;using(var br=new SolidBrush(Accent))g.FillEllipse(br,thumb-7,track-4,14,14);g.Restore(state);
                Ui.Text(g,Radius==0?"直角 · 0 px":Radius+" px",Ui.Tiny,Color.White,new Rectangle(s.Right+10,b.Top+47,70,32),true);
            }
        }else if(!moving){

            string title=mode==Mode.Video?"录屏":mode==Mode.Text?"提取文字":"截图";
            var tips=HintBounds(mouse);
            Ui.Round(g,tips,11,Ui.Night);
            Ui.Text(g,title,Ui.Bold,Accent,new Rectangle(tips.X+5,tips.Y,82,42),true);
            Ui.Text(g,(align?"单击选窗口   ·   拖动框选   ·   Alt 自由框选":"拖动鼠标框选范围")+"   ·   F 全屏   ·   Esc 退出",Ui.Tiny,Color.White,new Rectangle(tips.X+85,tips.Y,Math.Max(1,tips.Width-94),42),true);
        }
        if(AssistVisible&&config.CaptureMagnifier)CaptureAssist.DrawLens(g,image,mouse,MonitorAt(mouse),CaptureAssist.Lens(mouse,WorkAt(mouse)),screen.Location);
        if(r.Width>=1&&r.Height>=1){
            var tag=DimensionTag(mouse,AssistVisible);
            Ui.Round(g,tag,6,Ui.Night);Ui.Text(g,r.Width+" × "+r.Height+" px",Ui.Tiny,Accent,tag,true);
        }
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(editor!=null&&e.CloseReason==CloseReason.UserClosing&&!editor.ConfirmDiscard())e.Cancel=true;
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing){if(editor!=null){editor.Dispose();editor=null;}if(readImage!=null){readImage.Dispose();readImage=null;}tips.Dispose();if(reticle!=null){Cursor=Cursors.Default;reticle.Dispose();reticle=null;}}
        base.Dispose(disposing);
    }
}
}
