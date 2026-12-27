using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace QingFrame {
internal sealed class EditCanvas : Control {
    readonly ImageDocument doc;
    readonly List<PointF> points=new List<PointF>();
    bool drawing;
    PointF start,end;
    Rectangle crop;
    Bitmap preview;
    int previewRevision=-1;
    public MarkTool Tool=MarkTool.Pen;
    public Color MarkColor=Color.FromArgb(235,65,80);
    public float MarkWidth=4;
    public string MarkText="";
    public Action<ImageEdit> Commit;
    public Action StateChanged;
    public Rectangle CropArea {get{return crop;}}
    public EditCanvas(ImageDocument doc){
        this.doc=doc;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        BackColor=Ui.Night;TabStop=true;Cursor=Cursors.Cross;
    }
    public RectangleF PictureBounds {
        get{
            float w=Math.Max(1,ClientSize.Width-32),h=Math.Max(1,ClientSize.Height-32);
            float scale=Math.Min(1,Math.Min(w/doc.Image.Width,h/doc.Image.Height));
            float iw=doc.Image.Width*scale,ih=doc.Image.Height*scale;
            return new RectangleF((ClientSize.Width-iw)/2,(ClientSize.Height-ih)/2,iw,ih);
        }
    }
    public PointF ToImage(Point p){
        var b=PictureBounds;
        return new PointF(Math.Max(0,Math.Min(doc.Image.Width,(p.X-b.X)*doc.Image.Width/b.Width)),
            Math.Max(0,Math.Min(doc.Image.Height,(p.Y-b.Y)*doc.Image.Height/b.Height)));
    }
    public Rectangle DragArea(PointF a,PointF b){
        var r=ImageMark.Bounds(a,b);
        if(r.Width<1||r.Height<1)return Rectangle.Empty;
        return Rectangle.Intersect(Rectangle.FromLTRB((int)Math.Floor(r.Left),(int)Math.Floor(r.Top),
            (int)Math.Ceiling(r.Right),(int)Math.Ceiling(r.Bottom)),new Rectangle(Point.Empty,doc.Image.Size));
    }
    public void ResetGesture(){
        drawing=false;points.Clear();crop=Rectangle.Empty;
        if(Capture)Capture=false;Invalidate();Notify();
    }
    void Notify(){if(StateChanged!=null)StateChanged();}
    ImageMark CurrentMark(){
        return new ImageMark(Tool,Tool==MarkTool.Pen?points.ToArray():new[]{start,end},MarkColor,MarkWidth,MarkText);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button==MouseButtons.Right){ResetGesture();return;}
        if(e.Button!=MouseButtons.Left||!PictureBounds.Contains(e.Location))return;
        Focus();crop=Rectangle.Empty;start=end=ToImage(e.Location);
        points.Clear();points.Add(start);drawing=true;Capture=true;Notify();Invalidate();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);if(!drawing)return;
        end=ToImage(e.Location);
        if(Tool==MarkTool.Pen){
            var prev=points[points.Count-1];float dx=end.X-prev.X,dy=end.Y-prev.Y;
            if(dx*dx+dy*dy>=.25f){
                // Sample in image coordinates; cap pathological strokes without unbounded memory.
                if(points.Count<16384)points.Add(end);else points[points.Count-1]=end;
            }
        }
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        base.OnMouseUp(e);
        if(e.Button!=MouseButtons.Left||!drawing)return;
        end=ToImage(e.Location);if(Tool==MarkTool.Pen&&end!=points[points.Count-1])points.Add(end);
        ImageMark mark=null;drawing=false;
        if(Tool==MarkTool.Crop)crop=DragArea(start,end);
        else if(Tool==MarkTool.Pen||Tool==MarkTool.Text&&MarkText.Length>0||Tool!=MarkTool.Text&&start!=end)mark=CurrentMark();
        points.Clear();Capture=false;Invalidate();
        if(mark!=null&&Commit!=null)Commit(mark);Notify();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);if(drawing&&!Capture){drawing=false;points.Clear();Invalidate();Notify();}
    }
    Bitmap PreviewFor(RectangleF rect){
        int w=Math.Max(1,(int)Math.Round(rect.Width)),h=Math.Max(1,(int)Math.Round(rect.Height));
        if(w==doc.Image.Width&&h==doc.Image.Height){
            if(preview!=null){preview.Dispose();preview=null;}return doc.Image;
        }
        if(preview!=null&&previewRevision==doc.Revision&&preview.Width==w&&preview.Height==h)return preview;
        var next=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        try{
            using(var g=Graphics.FromImage(next)){
                g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(doc.Image,new Rectangle(0,0,w,h),new Rectangle(Point.Empty,doc.Image.Size),GraphicsUnit.Pixel);
            }
        }catch{next.Dispose();throw;}
        if(preview!=null)preview.Dispose();preview=next;previewRevision=doc.Revision;return preview;
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.Clear(BackColor);var b=PictureBounds;
        var before=g.Save();g.SetClip(b);
        g.FillRectangle(Brushes.White,b);
        using(var grey=new SolidBrush(Color.FromArgb(218,224,232))){
            for(int y=0;y<b.Height;y+=12)for(int x=0;x<b.Width;x+=12)
                if(((x+y)/12)%2==0)g.FillRectangle(grey,b.X+x,b.Y+y,12,12);
        }
        var bitmap=PreviewFor(b);
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        g.DrawImage(bitmap,b,new RectangleF(0,0,bitmap.Width,bitmap.Height),GraphicsUnit.Pixel);
        if(drawing&&Tool!=MarkTool.Crop&&points.Count>0){
            var s=g.Save();g.TranslateTransform(b.X,b.Y);
            g.ScaleTransform(b.Width/doc.Image.Width,b.Height/doc.Image.Height);
            CurrentMark().Draw(g);g.Restore(s);
        }
        if(Tool==MarkTool.Crop&&(drawing||!crop.IsEmpty)){
            var r=drawing?DragArea(start,end):crop;
            var rc=new RectangleF(b.X+r.X*b.Width/doc.Image.Width,b.Y+r.Y*b.Height/doc.Image.Height,
                r.Width*b.Width/doc.Image.Width,r.Height*b.Height/doc.Image.Height);
            var s=g.Save();g.ExcludeClip(Rectangle.Round(rc));
            using(var shade=new SolidBrush(Color.FromArgb(145,12,20,40)))g.FillRectangle(shade,b);
            g.Restore(s);
            using(var p=new Pen(Ui.Mint,2))g.DrawRectangle(p,rc.X,rc.Y,rc.Width,rc.Height);
        }
        g.Restore(before);
        using(var border=new Pen(Color.FromArgb(100,125,155)))g.DrawRectangle(border,b.X-1,b.Y-1,b.Width+1,b.Height+1);
    }
    protected override void Dispose(bool disposing){if(disposing&&preview!=null){preview.Dispose();preview=null;}base.Dispose(disposing);}
}

internal sealed class ImageEditor : Form {
    readonly ImageDocument doc;
    readonly EditCanvas canvas;
    readonly Func<IWin32Window,Bitmap,bool,bool,bool> exporter;
    readonly Dictionary<MarkTool,Tile> tools=new Dictionary<MarkTool,Tile>();
    readonly Tile undo,redo,cropButton;
    readonly NumericUpDown angle,width;
    readonly TextBox words;
    readonly Label status;
    readonly Panel swatch;
    bool finished;
    public ImageEditor(Bitmap source,Func<IWin32Window,Bitmap,bool,bool,bool> exporter){
        this.exporter=exporter;doc=new ImageDocument(source);
        try{
            Text="轻帧 · 图片编辑";Icon=Ui.Logo;BackColor=Ui.Background;Font=Ui.Body;
            StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;KeyPreview=true;
            var work=Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize=new Size(Math.Min(1050,Math.Max(360,work.Width-55)),Math.Min(760,Math.Max(320,work.Height-100)));
            MinimumSize=new Size(Math.Min(740,work.Width),Math.Min(460,work.Height));
            canvas=new EditCanvas(doc){Dock=DockStyle.Fill};canvas.Commit=Apply;canvas.StateChanged=RefreshTools;
            Controls.Add(canvas);
            var footer=new Panel{Dock=DockStyle.Bottom,Height=36,BackColor=Ui.Background};
            status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,8,0),
                AutoEllipsis=true,Font=Ui.Tiny,ForeColor=Ui.Sub};
            footer.Controls.Add(status);Controls.Add(footer);
            var second=Bar();
            undo=Button(second,"撤销",64,()=>Undo());
            redo=Button(second,"重做",64,()=>Redo());
            Button(second,"左转90°",86,()=>Rotate(-90));
            Button(second,"右转90°",86,()=>Rotate(90));
            BarLabel(second,"角度");
            angle=new NumericUpDown{Minimum=-180,Maximum=180,DecimalPlaces=1,Increment=1,Width=70,Height=30,
                Font=Ui.Body,Margin=new Padding(2,6,2,3),TextAlign=HorizontalAlignment.Right};
            second.Controls.Add(angle);
            Button(second,"应用旋转",86,()=>Rotate((double)angle.Value),2);
            cropButton=Button(second,"应用裁切",86,()=>ApplyCrop(),2);
            Button(second,"复制",65,()=>Export(true,false),1);
            Button(second,"保存",65,()=>Export(false,false),1);
            Button(second,"另存为",72,()=>Export(false,true));
            Controls.Add(second);
            var first=Bar();
            foreach(var tool in new[]{MarkTool.Pen,MarkTool.Line,MarkTool.Arrow,MarkTool.Box,MarkTool.Ellipse,MarkTool.Text,MarkTool.Crop}){
                var item=tool;
                tools[item]=Button(first,ToolName(item),61,()=>SelectTool(item),item==MarkTool.Pen?1:0);
            }
            BarLabel(first,"颜色");
            swatch=new Panel{Size=new Size(23,23),BackColor=canvas.MarkColor,BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(2,6,1,3)};
            first.Controls.Add(swatch);Button(first,"选择",54,()=>ChooseColor());
            BarLabel(first,"粗细");
            width=new NumericUpDown{Minimum=1,Maximum=32,Value=4,Width=53,Height=30,Font=Ui.Body,Margin=new Padding(2,6,2,3)};
            width.ValueChanged+=delegate{canvas.MarkWidth=(float)width.Value;canvas.Invalidate();};first.Controls.Add(width);
            words=new TextBox{Width=190,MaxLength=256,Font=Ui.Body,Margin=new Padding(2,6,2,3),Enabled=false,AccessibleName="标注文字"};
            words.TextChanged+=delegate{canvas.MarkText=words.Text;canvas.Invalidate();};first.Controls.Add(words);
            Controls.Add(first);
            RefreshTools();
        }catch{doc.Dispose();throw;}
    }
    FlowLayoutPanel Bar(){
        return new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
            FlowDirection=FlowDirection.LeftToRight,WrapContents=true,BackColor=Color.White,Padding=new Padding(6,2,6,2)};
    }
    static void BarLabel(FlowLayoutPanel bar,string title){
        var l=new Label{Text=title,AutoSize=true,TextAlign=ContentAlignment.MiddleCenter,Font=Ui.Tiny,
            ForeColor=Ui.Sub,Margin=new Padding(6,10,1,0)};bar.Controls.Add(l);
    }
    Tile Button(FlowLayoutPanel bar,string title,int w,Action action,int style=0){
        var b=new Tile{Text=title,Style=style,Width=w,Height=36,BackColor=bar.BackColor,Margin=new Padding(2,2,2,2)};
        b.Click+=delegate{action();};bar.Controls.Add(b);return b;
    }
    static string ToolName(MarkTool t){
        switch(t){case MarkTool.Pen:return "画笔";case MarkTool.Line:return "直线";case MarkTool.Arrow:return "箭头";
            case MarkTool.Box:return "矩形";case MarkTool.Ellipse:return "椭圆";case MarkTool.Text:return "文字";default:return "裁切";}
    }
    void SelectTool(MarkTool tool){
        canvas.ResetGesture();canvas.Tool=tool;words.Enabled=tool==MarkTool.Text;
        RefreshTools();if(tool==MarkTool.Text)words.Focus();else canvas.Focus();
    }
    void ChooseColor(){
        using(var dialog=new ColorDialog{Color=canvas.MarkColor,FullOpen=true}){
            if(dialog.ShowDialog(this)==DialogResult.OK){canvas.MarkColor=dialog.Color;swatch.BackColor=dialog.Color;canvas.Invalidate();}
        }
    }
    void RefreshTools(){
        if(status==null||undo==null||redo==null||cropButton==null)return;
        foreach(var kv in tools){kv.Value.Style=kv.Key==canvas.Tool?1:0;kv.Value.Invalidate();}
        undo.Enabled=doc.CanUndo;redo.Enabled=doc.CanRedo;
        cropButton.Enabled=canvas.Tool==MarkTool.Crop&&canvas.CropArea.Width>0&&canvas.CropArea.Height>0;
        string hint=canvas.Tool==MarkTool.Text?"输入文字后点击图片放置；粗细控制字号":
            canvas.Tool==MarkTool.Crop?(canvas.CropArea.IsEmpty?"拖动选择保留范围":"保留 "+canvas.CropArea.Width+" × "+canvas.CropArea.Height+" px，按 Enter 或应用裁切"):
            "按住鼠标左键绘制";
        status.Text=doc.Image.Width+" × "+doc.Image.Height+" px   |   "+ToolName(canvas.Tool)+" · "+hint+
            "   |   Ctrl+Z 撤销 · Ctrl+Y 重做";
        canvas.Invalidate();
    }
    void Apply(ImageEdit edit){
        try{doc.Add(edit);canvas.ResetGesture();RefreshTools();}
        catch(Exception ex){Ui.Error(ex.Message);}
    }
    void ApplyCrop(){var r=canvas.CropArea;if(r.Width>0&&r.Height>0)Apply(new ImageCrop(r));}
    void Rotate(double degrees){if(Math.Abs(degrees)>.0001)Apply(new ImageRotate(degrees));}
    void Undo(){try{doc.Undo();canvas.ResetGesture();RefreshTools();}catch(Exception ex){Ui.Error(ex.Message);}}
    void Redo(){try{doc.Redo();canvas.ResetGesture();RefreshTools();}catch(Exception ex){Ui.Error(ex.Message);}}
    void Export(bool copy,bool asFile){
        try{
            if(exporter(this,doc.Image,copy,asFile)){finished=true;DialogResult=DialogResult.OK;Close();}
        }catch(Exception ex){Ui.Error("输出失败：\r\n"+ex.Message);}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
        if(keyData==Keys.Escape){if(!canvas.CropArea.IsEmpty){canvas.ResetGesture();return true;}Close();return true;}
        if(words.Focused||angle.ContainsFocus||width.ContainsFocus)return base.ProcessCmdKey(ref msg,keyData);
        if(keyData==(Keys.Control|Keys.Z)){Undo();return true;}
        if(keyData==(Keys.Control|Keys.Y)||keyData==(Keys.Control|Keys.Shift|Keys.Z)){Redo();return true;}
        if(keyData==(Keys.Control|Keys.C)){Export(true,false);return true;}
        if(keyData==(Keys.Control|Keys.S)){Export(false,true);return true;}
        if(keyData==Keys.Enter&&canvas.Tool==MarkTool.Crop){ApplyCrop();return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){
        if(!finished&&doc.Changed&&e.CloseReason==CloseReason.UserClosing&&
            MessageBox.Show(this,"尚未输出编辑结果，确定放弃修改？","轻帧",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)e.Cancel=true;
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing){if(disposing&&doc!=null)doc.Dispose();base.Dispose(disposing);}
}
}
