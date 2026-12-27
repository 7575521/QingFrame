using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace QingFrame {
internal sealed class EditCanvas : Control {
    readonly ImageDocument doc;
    readonly EditViewport viewport=new EditViewport();
    readonly List<PointF> points=new List<PointF>();
    bool drawing,panning,mapDragging,space,endingText;
    Point lastMouse;
    PointF start,end;
    Rectangle crop;
    Bitmap preview,mini;
    int previewRevision=-1,miniRevision=-1;
    float rotationPreview;
    Guid selected=Guid.Empty;
    TextAnnotation draft,gestureOriginal;
    int textGesture;
    TextBox input;
    Font inputFont;
    public MarkTool Tool=MarkTool.Pen;
    public Color MarkColor=Color.FromArgb(235,65,80);
    public float MarkWidth=4;
    public bool ShowMiniMap=true;
    public Action<ImageEdit> Commit;
    public Action StateChanged;
    public Rectangle CropArea{get{return crop;}}
    public bool IsTyping{get{return input!=null;}}
    public float ZoomScale{get{LayoutView();return viewport.Scale;}}
    public TextAnnotation SelectedText {
        get{
            if(draft!=null)return draft;
            foreach(var t in doc.Texts)if(t.Id==selected)return t;
            return null;
        }
    }
    public EditCanvas(ImageDocument doc){
        this.doc=doc;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|
            ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        BackColor=Ui.Night;TabStop=true;Cursor=Cursors.Cross;
    }
    void LayoutView(){viewport.Layout(doc.Image.Size,ClientSize);}
    public RectangleF PictureBounds{get{LayoutView();return viewport.Bounds;}}
    public PointF ToImage(Point p){LayoutView();return viewport.ToImage(p,true);}
    PointF ToWorld(Point p){LayoutView();return viewport.ToImage(p,false);}
    public Rectangle DragArea(PointF a,PointF b){
        var r=ImageMark.Bounds(a,b);if(r.Width<1||r.Height<1)return Rectangle.Empty;
        return Rectangle.Intersect(Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),
            (int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom)),new Rectangle(Point.Empty,doc.Image.Size));
    }
    public void Fit(){FinishTextInput(true);LayoutView();viewport.Fit();Invalidate();Notify();}
    public void ZoomAt(Point p,int delta){
        if(drawing||textGesture!=0||rotationPreview!=0)return;
        FinishTextInput(true);LayoutView();viewport.Zoom(p,delta);Invalidate();Notify();
    }
    public void SetRotationPreview(float angle){
        if(rotationPreview==0&&angle!=0){FinishTextInput(true);ClearSelection();ResetGesture();}
        rotationPreview=angle;Invalidate();
    }
    public void ResetGesture(){
        drawing=panning=mapDragging=false;textGesture=0;gestureOriginal=null;points.Clear();crop=Rectangle.Empty;
        if(Capture)Capture=false;Invalidate();Notify();
    }
    public void ClearSelection(){draft=null;selected=Guid.Empty;textGesture=0;gestureOriginal=null;Invalidate();}
    public void AfterDocumentChange(bool changedSize){
        ResetGesture();ClearSelection();if(changedSize){LayoutView();viewport.Fit();}Invalidate();Notify();
    }
    void Notify(){if(StateChanged!=null)StateChanged();}
    ImageMark CurrentMark(){return new ImageMark(Tool,Tool==MarkTool.Pen?points.ToArray():new[]{start,end},MarkColor,MarkWidth,"");}
    void Submit(ImageEdit edit){if(Commit!=null)Commit(edit);Invalidate();Notify();}
    public void NewText(){
        FinishTextInput(true);ResetGesture();ClearSelection();Tool=MarkTool.Text;
        draft=new TextAnnotation{Center=new PointF(doc.Image.Width/2f,doc.Image.Height/2f),
            Color=MarkColor,Size=Math.Max(22,MarkWidth*6)};
        selected=draft.Id;LayoutView();
        PointF c=viewport.ToView(draft.Center);
        if(!ClientRectangle.Contains(Point.Round(c)))viewport.Center(draft.Center);
        Invalidate();Notify();
    }
    bool Existing(Guid id){foreach(var t in doc.Texts)if(t.Id==id)return true;return false;}
    void CommitText(TextAnnotation item){
        if(item==null)return;
        selected=item.Id;
        if(string.IsNullOrWhiteSpace(item.Text)){
            if(Existing(item.Id)){draft=null;Submit(new ImageTextChange(item.Id));selected=Guid.Empty;}
            else draft=item;
        }else{draft=null;Submit(new ImageTextChange(item));}
        Invalidate();Notify();
    }
    public void DeleteText(){
        FinishTextInput(true);var t=SelectedText;if(t==null)return;
        if(Existing(t.Id))Submit(new ImageTextChange(t.Id));ClearSelection();Notify();
    }
    public void ChangeTextColor(Color color){
        MarkColor=color;var t=SelectedText;
        if(Tool==MarkTool.Text&&t!=null){var copy=t.Copy();copy.Color=color;CommitText(copy);}
        Invalidate();
    }
    public void ChooseTextFont(IWin32Window owner){
        FinishTextInput(true);var t=SelectedText;if(t==null)return;
        using(var initial=t.MakeFont())using(var d=new FontDialog{Font=initial,ShowColor=false,FontMustExist=true}){
            if(d.ShowDialog(owner)!=DialogResult.OK)return;
            var copy=t.Copy();copy.Family=d.Font.FontFamily.Name;copy.Style=d.Font.Style;
            copy.Size=Math.Max(6,Math.Min(512,d.Font.SizeInPoints*96f/72f));CommitText(copy);
        }
    }
    RectangleF TextBounds(TextAnnotation t){using(var g=CreateGraphics())return t.Bounds(g,true);}
    public bool HitText(TextAnnotation t,Point point){
        if(t==null)return false;
        return TextBounds(t).Contains(t.Local(ToWorld(point)));
    }
    PointF TextHandle(TextAnnotation t,bool rotate){
        var r=TextBounds(t);return viewport.ToView(t.World(rotate?new PointF(0,r.Top-28/viewport.Scale):new PointF(r.Right,r.Bottom)));
    }
    static float Distance(PointF a,PointF b){float dx=a.X-b.X,dy=a.Y-b.Y;return (float)Math.Sqrt(dx*dx+dy*dy);}
    TextAnnotation TextAt(Point p){
        if(draft!=null&&HitText(draft,p))return draft;
        for(int i=doc.Texts.Count-1;i>=0;i--)if(HitText(doc.Texts[i],p))return doc.Texts[i];
        return null;
    }
    void BeginTextInput(TextAnnotation text){
        if(text==null)return;
        FinishTextInput(true);draft=text.Copy();selected=text.Id;
        LayoutView();var b=TextBounds(draft);var pt=viewport.ToView(draft.Center);
        int w=Math.Min(Math.Max(120,ClientSize.Width-16),Math.Max(160,(int)(b.Width*viewport.Scale+35)));
        int h=Math.Min(Math.Max(48,ClientSize.Height-16),Math.Max(48,(int)(b.Height*viewport.Scale+12)));
        inputFont=draft.MakeFont(Math.Max(.3f,Math.Min(3,viewport.Scale)));
        input=new TextBox{Multiline=true,AcceptsReturn=true,ScrollBars=ScrollBars.Vertical,Font=inputFont,
            Text=draft.Text,ForeColor=draft.Color,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,
            Bounds=new Rectangle(Math.Max(4,Math.Min(ClientSize.Width-w-4,(int)(pt.X-w/2f))),
                Math.Max(4,Math.Min(ClientSize.Height-h-4,(int)(pt.Y-h/2f))),w,h),AccessibleName="编辑标注文字"};
        input.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;FinishTextInput(false);Focus();}
            else if(e.KeyCode==Keys.Enter&&e.Control){e.SuppressKeyPress=true;FinishTextInput(true);Focus();}
        };
        input.LostFocus+=delegate{FinishTextInput(true);};
        Controls.Add(input);input.BringToFront();input.Focus();input.SelectAll();Invalidate();Notify();
    }
    public void FinishTextInput(bool save){
        if(input==null||endingText)return;endingText=true;
        var box=input;input=null;var font=inputFont;inputFont=null;
        var edited=draft==null?null:draft.Copy();
        if(edited!=null&&save)edited.Text=box.Text;
        Controls.Remove(box);box.Dispose();if(font!=null)font.Dispose();
        endingText=false;
        if(edited!=null&&save)CommitText(edited);
        else if(draft!=null&&Existing(draft.Id))draft=null;
        Invalidate();Notify();
    }
    protected override bool IsInputKey(Keys keyData){
        if((keyData&Keys.KeyCode)==Keys.Space)return true;return base.IsInputKey(keyData);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyCode==Keys.Space&&!IsTyping){space=true;Cursor=Cursors.Hand;e.SuppressKeyPress=true;}
        base.OnKeyDown(e);
    }
    protected override void OnKeyUp(KeyEventArgs e){
        if(e.KeyCode==Keys.Space){space=false;Cursor=Tool==MarkTool.Move?Cursors.Hand:Cursors.Cross;e.SuppressKeyPress=true;}
        base.OnKeyUp(e);
    }
    protected override void OnLostFocus(EventArgs e){space=false;base.OnLostFocus(e);}
    protected override void OnMouseWheel(MouseEventArgs e){
        ZoomAt(e.Location,e.Delta);
        var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;
        base.OnMouseWheel(e);
    }
    Rectangle MiniBox(){
        if(!ShowMiniMap||rotationPreview!=0||ClientSize.Width<220||ClientSize.Height<170)return Rectangle.Empty;
        var b=PictureBounds;
        if(b.Width<=ClientSize.Width&&b.Height<=ClientSize.Height&&b.Left>=0&&b.Top>=0&&b.Right<=ClientSize.Width&&b.Bottom<=ClientSize.Height)return Rectangle.Empty;
        return new Rectangle(ClientSize.Width-184,ClientSize.Height-132,172,120);
    }
    RectangleF MiniPicture(Rectangle box){
        float s=Math.Min((box.Width-12)/(float)doc.Image.Width,(box.Height-12)/(float)doc.Image.Height);
        float w=doc.Image.Width*s,h=doc.Image.Height*s;return new RectangleF(box.X+(box.Width-w)/2,box.Y+(box.Height-h)/2,w,h);
    }
    public Rectangle MiniMapBounds{get{return MiniBox();}}
    void MoveMini(Point p){
        var map=MiniBox();if(map.IsEmpty)return;var b=MiniPicture(map);
        viewport.Center(new PointF(Math.Max(0,Math.Min(doc.Image.Width,(p.X-b.Left)*doc.Image.Width/b.Width)),
            Math.Max(0,Math.Min(doc.Image.Height,(p.Y-b.Top)*doc.Image.Height/b.Height))));Invalidate();Notify();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);if(rotationPreview!=0)return;
        if(e.Button==MouseButtons.Right){ResetGesture();if(Tool==MarkTool.Text)ClearSelection();return;}
        if(e.Button!=MouseButtons.Left&&e.Button!=MouseButtons.Middle)return;
        FinishTextInput(true);Focus();LayoutView();
        if(e.Button==MouseButtons.Left&&MiniBox().Contains(e.Location)){mapDragging=true;Capture=true;MoveMini(e.Location);return;}
        if(e.Button==MouseButtons.Middle||Tool==MarkTool.Move||space){
            panning=true;lastMouse=e.Location;Capture=true;Cursor=Cursors.Hand;return;
        }
        if(!PictureBounds.Contains(e.Location)&&Tool!=MarkTool.Text)return;
        if(Tool==MarkTool.Text){
            var t=SelectedText;
            if(t!=null&&Distance(TextHandle(t,true),e.Location)<12)textGesture=3;
            else if(t!=null&&Distance(TextHandle(t,false),e.Location)<12)textGesture=2;
            else {
                t=TextAt(e.Location);if(t==null){ClearSelection();Notify();return;}
                if(t.Text.Length==0){BeginTextInput(t);return;}textGesture=1;
            }
            gestureOriginal=t.Copy();draft=t.Copy();selected=t.Id;start=ToWorld(e.Location);Capture=true;Invalidate();Notify();return;
        }
        crop=Rectangle.Empty;start=end=ToImage(e.Location);points.Clear();points.Add(start);drawing=true;Capture=true;Invalidate();Notify();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);
        if(mapDragging){MoveMini(e.Location);return;}
        if(panning){viewport.Pan(e.X-lastMouse.X,e.Y-lastMouse.Y);lastMouse=e.Location;Invalidate();Notify();return;}
        if(textGesture!=0&&draft!=null&&gestureOriginal!=null){
            var q=ToWorld(e.Location);
            if(textGesture==1)draft.Center=new PointF(gestureOriginal.Center.X+q.X-start.X,gestureOriginal.Center.Y+q.Y-start.Y);
            else if(textGesture==2){
                float from=Math.Max(.1f,Distance(start,gestureOriginal.Center));
                draft.Size=Math.Max(6,Math.Min(512,gestureOriginal.Size*Distance(q,gestureOriginal.Center)/from));
            }else{
                double a=Math.Atan2(start.Y-gestureOriginal.Center.Y,start.X-gestureOriginal.Center.X);
                double b=Math.Atan2(q.Y-gestureOriginal.Center.Y,q.X-gestureOriginal.Center.X);
                draft.Angle=gestureOriginal.Angle+(float)((b-a)*180/Math.PI);
            }
            Invalidate();return;
        }
        if(!drawing)return;end=ToImage(e.Location);
        if(Tool==MarkTool.Pen){
            var prev=points[points.Count-1];if(Distance(end,prev)>=.5f){
                if(points.Count<16384)points.Add(end);else points[points.Count-1]=end;
            }
        }
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(mapDragging||panning){mapDragging=panning=false;Capture=false;Notify();return;}
        if(e.Button!=MouseButtons.Left)return;
        if(textGesture!=0){
            OnMouseMove(e);var item=draft;var original=gestureOriginal;textGesture=0;gestureOriginal=null;Capture=false;
            if(item!=null&&original!=null&&(Distance(item.Center,original.Center)>.01f||
                Math.Abs(item.Size-original.Size)>.01f||Math.Abs(item.Angle-original.Angle)>.01f))CommitText(item);
            else if(item!=null&&Existing(item.Id))draft=null;
            Invalidate();Notify();return;
        }
        if(!drawing)return;
        end=ToImage(e.Location);if(Tool==MarkTool.Pen&&end!=points[points.Count-1])points.Add(end);
        ImageMark mark=null;drawing=false;
        if(Tool==MarkTool.Crop)crop=DragArea(start,end);
        else if(Tool==MarkTool.Pen||start!=end)mark=CurrentMark();
        points.Clear();Capture=false;Invalidate();if(mark!=null)Submit(mark);Notify();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){
        base.OnMouseDoubleClick(e);
        if(e.Button==MouseButtons.Left&&Tool==MarkTool.Text){
            var t=TextAt(e.Location);if(t!=null){textGesture=0;gestureOriginal=null;Capture=false;BeginTextInput(t);}
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(Capture)return;
        if(drawing||panning||mapDragging||textGesture!=0){
            drawing=panning=mapDragging=false;points.Clear();
            if(textGesture!=0&&gestureOriginal!=null)draft=Existing(gestureOriginal.Id)?null:gestureOriginal;
            textGesture=0;gestureOriginal=null;Invalidate();Notify();
        }
    }
    Bitmap Scaled(Bitmap previous,int w,int h){
        var next=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        try{
            using(var g=Graphics.FromImage(next)){
                g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(doc.Image,new Rectangle(0,0,w,h),new Rectangle(Point.Empty,doc.Image.Size),GraphicsUnit.Pixel);
            }
        }catch{next.Dispose();throw;}
        if(previous!=null)previous.Dispose();return next;
    }
    Bitmap PreviewFor(float scale){
        if(scale>=.95f||doc.Image.Width*scale>Math.Max(1,ClientSize.Width)*2f||doc.Image.Height*scale>Math.Max(1,ClientSize.Height)*2f)return doc.Image;
        int w=Math.Max(1,(int)(doc.Image.Width*scale+.5f)),h=Math.Max(1,(int)(doc.Image.Height*scale+.5f));
        if(preview!=null&&previewRevision==doc.Revision&&preview.Width==w&&preview.Height==h)return preview;
        preview=Scaled(preview,w,h);previewRevision=doc.Revision;return preview;
    }
    void Checker(Graphics g,RectangleF b){
        var visible=RectangleF.Intersect(b,ClientRectangle);
        if(visible.Width<=0||visible.Height<=0)return;
        g.FillRectangle(Brushes.White,visible);
        using(var grey=new SolidBrush(Color.FromArgb(218,224,232))){
            for(int y=(int)visible.Top;y<visible.Bottom;y+=12)for(int x=(int)visible.Left;x<visible.Right;x+=12)
                if(((x/12)+(y/12))%2==0)g.FillRectangle(grey,x,y,12,12);
        }
    }
    void DrawContent(Graphics g,float scale,bool showDraft){
        var bitmap=PreviewFor(scale);
        g.InterpolationMode=scale>1?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(bitmap,new RectangleF(0,0,doc.Image.Width,doc.Image.Height),
            new RectangleF(0,0,bitmap.Width,bitmap.Height),GraphicsUnit.Pixel);
        foreach(var t in doc.Texts)if(!showDraft||draft==null||draft.Id!=t.Id)t.Draw(g,false);
        if(showDraft&&draft!=null&&!IsTyping)draft.Draw(g,true);
        if(showDraft&&drawing&&Tool!=MarkTool.Crop&&points.Count>0)CurrentMark().Draw(g);
    }
    void DrawSelection(Graphics g){
        var t=SelectedText;if(Tool!=MarkTool.Text||t==null||IsTyping)return;
        var r=TextBounds(t);
        PointF[] ps={viewport.ToView(t.World(new PointF(r.Left,r.Top))),viewport.ToView(t.World(new PointF(r.Right,r.Top))),
            viewport.ToView(t.World(new PointF(r.Right,r.Bottom))),viewport.ToView(t.World(new PointF(r.Left,r.Bottom)))};
        var handle=TextHandle(t,true);var top=viewport.ToView(t.World(new PointF(0,r.Top)));
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var pen=new Pen(Ui.Mint,1.5f)){
            g.DrawPolygon(pen,ps);g.DrawLine(pen,top,handle);
            g.FillEllipse(Brushes.White,handle.X-5,handle.Y-5,10,10);g.DrawEllipse(pen,handle.X-5,handle.Y-5,10,10);
            var corner=ps[2];g.FillRectangle(Brushes.White,corner.X-5,corner.Y-5,10,10);g.DrawRectangle(pen,corner.X-5,corner.Y-5,10,10);
        }
    }
    void DrawMini(Graphics g){
        Rectangle box=MiniBox();if(box.IsEmpty)return;var b=MiniPicture(box);
        Ui.Round(g,box,7,Ui.Night,Color.FromArgb(110,132,161));
        int w=Math.Max(1,(int)b.Width),h=Math.Max(1,(int)b.Height);
        if(mini==null||miniRevision!=doc.Revision||mini.Width!=w||mini.Height!=h){mini=Scaled(mini,w,h);miniRevision=doc.Revision;}
        g.FillRectangle(Brushes.White,b);g.DrawImage(mini,b);
        var state=g.Save();g.SetClip(b);g.TranslateTransform(b.X,b.Y);g.ScaleTransform(b.Width/doc.Image.Width,b.Height/doc.Image.Height);
        foreach(var t in doc.Texts)t.Draw(g,false);g.Restore(state);
        var v=RectangleF.Intersect(PictureBounds,ClientRectangle);
        var map=new RectangleF(b.X+(v.X-PictureBounds.X)*b.Width/PictureBounds.Width,b.Y+(v.Y-PictureBounds.Y)*b.Height/PictureBounds.Height,
            v.Width*b.Width/PictureBounds.Width,v.Height*b.Height/PictureBounds.Height);
        using(var shade=new SolidBrush(Color.FromArgb(100,0,0,0))){
            var old=g.Save();g.ExcludeClip(Rectangle.Round(map));g.FillRectangle(shade,b);g.Restore(old);
        }
        using(var p=new Pen(Ui.Mint,2))g.DrawRectangle(p,map.X,map.Y,map.Width,map.Height);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);LayoutView();var b=PictureBounds;
        if(rotationPreview!=0){
            var size=ImageRotate.OutputSize(doc.Image.Size,rotationPreview);
            float s=EditViewport.FitScale(size,ClientSize);
            var bounds=new RectangleF((Width-size.Width*s)/2f,(Height-size.Height*s)/2f,size.Width*s,size.Height*s);
            var state=g.Save();g.SetClip(bounds);Checker(g,bounds);
            g.TranslateTransform(bounds.X+bounds.Width/2,bounds.Y+bounds.Height/2);
            g.ScaleTransform(s,s);g.RotateTransform(rotationPreview);g.TranslateTransform(-doc.Image.Width/2f,-doc.Image.Height/2f);
            DrawContent(g,s,false);g.Restore(state);return;
        }
        var before=g.Save();g.SetClip(b);Checker(g,b);
        var trans=g.Save();g.TranslateTransform(b.X,b.Y);g.ScaleTransform(viewport.Scale,viewport.Scale);
        DrawContent(g,viewport.Scale,true);g.Restore(trans);
        if(Tool==MarkTool.Crop&&(drawing||!crop.IsEmpty)){
            var r=drawing?DragArea(start,end):crop;var p=viewport.ToView(r.Location);
            var rc=new RectangleF(p.X,p.Y,r.Width*viewport.Scale,r.Height*viewport.Scale);
            var s=g.Save();g.ExcludeClip(Rectangle.Round(rc));
            using(var shade=new SolidBrush(Color.FromArgb(145,12,20,40)))g.FillRectangle(shade,RectangleF.Intersect(b,ClientRectangle));
            g.Restore(s);
            using(var pen=new Pen(Ui.Mint,2))g.DrawRectangle(pen,rc.X,rc.Y,rc.Width,rc.Height);
        }
        g.Restore(before);
        using(var border=new Pen(Color.FromArgb(100,125,155)))g.DrawRectangle(border,b.X-1,b.Y-1,b.Width+1,b.Height+1);
        DrawSelection(g);DrawMini(g);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            if(input!=null){endingText=true;var box=input;input=null;box.Dispose();}
            if(inputFont!=null){inputFont.Dispose();inputFont=null;}
            if(preview!=null){preview.Dispose();preview=null;}if(mini!=null){mini.Dispose();mini=null;}
        }base.Dispose(disposing);
    }
}

internal sealed class ImageEditor : Form {
    readonly ImageDocument doc;
    readonly EditCanvas canvas;
    readonly Func<IWin32Window,Bitmap,bool,bool,bool> exporter;
    readonly Dictionary<MarkTool,Tile> tools=new Dictionary<MarkTool,Tile>();
    readonly Tile undo,redo,cropButton,fontButton,deleteText;
    readonly NumericUpDown angle,width;
    readonly TrackBar rotation;
    readonly Timer rotateTimer=new Timer{Interval=420};
    readonly Label status;
    readonly Panel swatch;
    bool finished,angleSync,sliderDown,committingRotation,disposing;
    public ImageEditor(Bitmap source,Func<IWin32Window,Bitmap,bool,bool,bool> exporter,bool minimap=true){
        this.exporter=exporter;doc=new ImageDocument(source);
        try{
            Text="轻帧 · 图片编辑";Icon=Ui.Logo;BackColor=Ui.Background;Font=Ui.Body;
            StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.Dpi;KeyPreview=true;
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize=new Size(Math.Min(1120,Math.Max(360,work.Width-55)),Math.Min(760,Math.Max(320,work.Height-100)));
            MinimumSize=new Size(Math.Min(740,work.Width),Math.Min(460,work.Height));
            Location=new Point(work.X+(work.Width-Width)/2,work.Y+(work.Height-Height)/2);
            canvas=new EditCanvas(doc){Dock=DockStyle.Fill,ShowMiniMap=minimap};canvas.Commit=Apply;canvas.StateChanged=RefreshTools;Controls.Add(canvas);
            var footer=new Panel{Dock=DockStyle.Bottom,Height=36,BackColor=Ui.Background};
            status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,8,0),
                AutoEllipsis=true,Font=Ui.Tiny,ForeColor=Ui.Sub};footer.Controls.Add(status);Controls.Add(footer);
            var second=Bar();
            undo=Button(second,"撤销",61,Undo);redo=Button(second,"重做",61,Redo);
            Button(second,"左转90°",81,()=>Rotate(-90));Button(second,"右转90°",81,()=>Rotate(90));
            BarLabel(second,"旋转");
            rotation=new DetentTrackBar{Minimum=-1800,Maximum=1800,Value=0,TickStyle=TickStyle.BottomRight,TickFrequency=450,SmallChange=10,LargeChange=100,
                Width=190,Height=34,AutoSize=false,Margin=new Padding(1,3,1,3),AccessibleName="旋转角度滑块"};
            second.Controls.Add(rotation);
            angle=new NumericUpDown{Minimum=-180,Maximum=180,DecimalPlaces=1,Increment=1,Width=70,Height=30,
                Font=Ui.Body,Margin=new Padding(2,6,2,3),TextAlign=HorizontalAlignment.Right,AccessibleName="精确旋转角度"};
            second.Controls.Add(angle);
            rotation.MouseDown+=delegate{sliderDown=true;rotateTimer.Stop();};
            rotation.MouseUp+=delegate{sliderDown=false;CommitRotation();};
            rotation.MouseCaptureChanged+=delegate{if(sliderDown&&!rotation.Capture){sliderDown=false;CommitRotation();}};
            rotation.ValueChanged+=delegate{if(!angleSync){angleSync=true;angle.Value=rotation.Value/10m;angleSync=false;PreviewAngle();}};
            angle.ValueChanged+=delegate{if(!angleSync){angleSync=true;rotation.Value=(int)(angle.Value*10);angleSync=false;PreviewAngle();}};
            rotation.KeyUp+=delegate{if(!sliderDown)CommitRotation();};
            angle.KeyDown+=delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;CommitRotation();}};
            angle.LostFocus+=delegate{if(!sliderDown)CommitRotation();};
            rotateTimer.Tick+=delegate{rotateTimer.Stop();if(!sliderDown)CommitRotation();};
            cropButton=Button(second,"应用裁切",85,ApplyCrop,2);
            Button(second,"适应窗口",82,()=>{CommitRotation();canvas.Fit();});
            Button(second,"复制",60,()=>Export(true,false),1);
            Button(second,"保存",60,()=>Export(false,false),1);
            Button(second,"另存为",72,()=>Export(false,true));Controls.Add(second);
            var first=Bar();
            foreach(var tool in new[]{MarkTool.Move,MarkTool.Pen,MarkTool.Line,MarkTool.Arrow,MarkTool.Box,MarkTool.Ellipse,MarkTool.Text,MarkTool.Crop}){
                var item=tool;tools[item]=Button(first,ToolName(item),59,()=>SelectTool(item),item==MarkTool.Pen?1:0);
            }
            BarLabel(first,"颜色");
            swatch=new Panel{Size=new Size(23,23),BackColor=canvas.MarkColor,BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(2,6,1,3)};
            first.Controls.Add(swatch);Button(first,"选择",52,ChooseColor);
            BarLabel(first,"粗细");
            width=new NumericUpDown{Minimum=1,Maximum=32,Value=4,Width=50,Height=30,Font=Ui.Body,Margin=new Padding(2,6,2,3)};
            width.ValueChanged+=delegate{canvas.MarkWidth=(float)width.Value;canvas.Invalidate();};first.Controls.Add(width);
            fontButton=Button(first,"字体",58,()=>canvas.ChooseTextFont(this));
            deleteText=Button(first,"删除文字",82,()=>canvas.DeleteText());Controls.Add(first);
            RefreshTools();
        }catch{rotateTimer.Dispose();doc.Dispose();throw;}
    }
    FlowLayoutPanel Bar(){return new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
        FlowDirection=FlowDirection.LeftToRight,WrapContents=true,BackColor=Color.White,Padding=new Padding(6,2,6,2)};}
    static void BarLabel(FlowLayoutPanel bar,string title){
        bar.Controls.Add(new Label{Text=title,AutoSize=true,TextAlign=ContentAlignment.MiddleCenter,Font=Ui.Tiny,
            ForeColor=Ui.Sub,Margin=new Padding(6,10,1,0)});
    }
    Tile Button(FlowLayoutPanel bar,string title,int w,Action action,int style=0){
        var b=new Tile{Text=title,Style=style,Width=w,Height=36,BackColor=bar.BackColor,Margin=new Padding(2,2,2,2)};
        b.Click+=delegate{action();};bar.Controls.Add(b);return b;
    }
    static string ToolName(MarkTool t){
        switch(t){case MarkTool.Move:return "移动";case MarkTool.Pen:return "画笔";case MarkTool.Line:return "直线";
            case MarkTool.Arrow:return "箭头";case MarkTool.Box:return "矩形";case MarkTool.Ellipse:return "椭圆";
            case MarkTool.Text:return "文字";default:return "裁切";}
    }
    void SelectTool(MarkTool tool){
        CommitRotation();canvas.FinishTextInput(true);canvas.ResetGesture();canvas.ClearSelection();canvas.Tool=tool;
        if(tool==MarkTool.Text)canvas.NewText();
        canvas.Cursor=tool==MarkTool.Move?Cursors.Hand:Cursors.Cross;canvas.Focus();RefreshTools();
    }
    void ChooseColor(){
        CommitRotation();canvas.FinishTextInput(true);
        var t=canvas.SelectedText;
        using(var dialog=new ColorDialog{Color=t==null?canvas.MarkColor:t.Color,FullOpen=true}){
            if(dialog.ShowDialog(this)==DialogResult.OK){canvas.ChangeTextColor(dialog.Color);swatch.BackColor=dialog.Color;}
        }
    }
    void RefreshTools(){
        if(disposing||status==null||undo==null||redo==null||cropButton==null||fontButton==null||deleteText==null)return;
        foreach(var kv in tools){kv.Value.Style=kv.Key==canvas.Tool?1:0;kv.Value.Invalidate();}
        undo.Enabled=doc.CanUndo;redo.Enabled=doc.CanRedo;
        cropButton.Enabled=canvas.Tool==MarkTool.Crop&&canvas.CropArea.Width>0&&canvas.CropArea.Height>0;
        var t=canvas.SelectedText;fontButton.Enabled=deleteText.Enabled=canvas.Tool==MarkTool.Text&&t!=null;
        if(swatch!=null)swatch.BackColor=canvas.Tool==MarkTool.Text&&t!=null?t.Color:canvas.MarkColor;
        string hint=canvas.Tool==MarkTool.Text?(canvas.IsTyping?"Ctrl+Enter 完成输入 · Esc 取消":"点击占位文字 / 双击修改 · 拖动正文、方形缩放、圆点旋转"):
            canvas.Tool==MarkTool.Crop?(canvas.CropArea.IsEmpty?"拖动选择保留范围":"保留 "+canvas.CropArea.Width+" × "+canvas.CropArea.Height+" px，Enter 应用"):
            canvas.Tool==MarkTool.Move?"拖动移动画布":"按住左键绘制 · 空格 / 中键移动";
        status.Text=doc.Image.Width+" × "+doc.Image.Height+" px   |   "+Math.Round(canvas.ZoomScale*100)+"%   |   "+ToolName(canvas.Tool)+
            " · "+hint+"   |   滚轮缩放";
        canvas.Invalidate();
    }
    void PreviewAngle(){
        if(disposing||committingRotation)return;
        canvas.SetRotationPreview((float)angle.Value);
        status.Text="本次旋转 "+angle.Value.ToString("0.0")+"° · 松开滑块或停下输入后应用";
        rotateTimer.Stop();if(!sliderDown)rotateTimer.Start();
    }
    void CommitRotation(){
        if(disposing||committingRotation||angle==null||angleSync||sliderDown)return;
        rotateTimer.Stop();double value=(double)angle.Value;if(Math.Abs(value)<.0001)return;
        committingRotation=true;
        try{
            canvas.SetRotationPreview(0);ApplyCore(new ImageRotate(value));
            angleSync=true;angle.Value=0;rotation.Value=0;angleSync=false;
        }finally{committingRotation=false;RefreshTools();}
    }
    void ApplyCore(ImageEdit edit){
        Size old=doc.Image.Size;
        try{
            UseWaitCursor=true;doc.Add(edit);
            if(!(edit is ImageTextChange))canvas.AfterDocumentChange(old!=doc.Image.Size);
            RefreshTools();
        }catch(OutOfMemoryException){Ui.Error("图片过大或可用内存不足，请先裁切或缩小图片。");}
        catch(Exception ex){Ui.Error(ex.Message);}
        finally{UseWaitCursor=false;}
    }
    void Apply(ImageEdit edit){if(!committingRotation)CommitRotation();ApplyCore(edit);}
    void ApplyCrop(){CommitRotation();var r=canvas.CropArea;if(r.Width>0&&r.Height>0)ApplyCore(new ImageCrop(r));}
    void Rotate(double degrees){CommitRotation();canvas.FinishTextInput(true);ApplyCore(new ImageRotate(degrees));}
    void Undo(){CommitRotation();canvas.FinishTextInput(true);Size old=doc.Image.Size;
        try{UseWaitCursor=true;doc.Undo();canvas.AfterDocumentChange(old!=doc.Image.Size);RefreshTools();}
        catch(Exception ex){Ui.Error(ex.Message);}finally{UseWaitCursor=false;}}
    void Redo(){CommitRotation();canvas.FinishTextInput(true);Size old=doc.Image.Size;
        try{UseWaitCursor=true;doc.Redo();canvas.AfterDocumentChange(old!=doc.Image.Size);RefreshTools();}
        catch(Exception ex){Ui.Error(ex.Message);}finally{UseWaitCursor=false;}}
    void Export(bool copy,bool asFile){
        CommitRotation();canvas.FinishTextInput(true);
        try{
            bool ok;
            if(doc.Texts.Count==0)ok=exporter(this,doc.Image,copy,asFile);
            else using(var image=doc.RenderOutput())ok=exporter(this,image,copy,asFile);
            if(ok){finished=true;DialogResult=DialogResult.OK;Close();}
        }catch(Exception ex){Ui.Error("输出失败：\r\n"+ex.Message);}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
        if(canvas.IsTyping)return base.ProcessCmdKey(ref msg,keyData);
        if(keyData==Keys.Escape){
            if(angle.Value!=0){rotateTimer.Stop();angleSync=true;angle.Value=0;rotation.Value=0;angleSync=false;canvas.SetRotationPreview(0);RefreshTools();return true;}
            if(!canvas.CropArea.IsEmpty){canvas.ResetGesture();return true;}
            if(canvas.SelectedText!=null){canvas.ClearSelection();RefreshTools();return true;}
            Close();return true;
        }
        if(angle.ContainsFocus||width.ContainsFocus)return base.ProcessCmdKey(ref msg,keyData);
        if(keyData==(Keys.Control|Keys.Z)){Undo();return true;}
        if(keyData==(Keys.Control|Keys.Y)||keyData==(Keys.Control|Keys.Shift|Keys.Z)){Redo();return true;}
        if(keyData==(Keys.Control|Keys.C)){Export(true,false);return true;}
        if(keyData==(Keys.Control|Keys.S)){Export(false,false);return true;}
        if(keyData==(Keys.Control|Keys.Shift|Keys.S)){Export(false,true);return true;}
        if(keyData==Keys.Delete&&canvas.Tool==MarkTool.Text){canvas.DeleteText();return true;}
        if(keyData==Keys.Enter&&canvas.Tool==MarkTool.Crop){ApplyCrop();return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        CommitRotation();canvas.FinishTextInput(true);
        if(!finished&&doc.Changed&&e.CloseReason==CloseReason.UserClosing&&
            MessageBox.Show(this,"尚未输出编辑结果，确定放弃修改？","轻帧",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)e.Cancel=true;
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!this.disposing){this.disposing=true;rotateTimer.Dispose();}
        base.Dispose(disposing);if(disposing&&doc!=null)doc.Dispose();
    }
}
}
