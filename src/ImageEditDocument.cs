using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace QingFrame {
internal enum MarkTool { Pen, Line, Arrow, Box, Ellipse, Text, Crop, Move }

// Editing coordinates are always original image pixels, never display pixels.
internal abstract class ImageEdit {
    public abstract Bitmap Apply(Bitmap image);
    public virtual void ApplyText(List<TextAnnotation> text,Size before,Size after){}
}
internal sealed class ImageMark : ImageEdit {
    readonly MarkTool tool;
    readonly PointF[] points;
    readonly Color color;
    readonly float width;
    readonly string text;
    public ImageMark(MarkTool tool,PointF[] points,Color color,float width,string text){
        if(points==null||points.Length==0)throw new ArgumentException("Empty mark");
        this.tool=tool;this.points=(PointF[])points.Clone();this.color=color;this.width=width;this.text=text??"";
    }
    public static RectangleF Bounds(PointF a,PointF b){
        return RectangleF.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
    }
    public void Draw(Graphics g){
        var state=g.Save();
        try{
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.CompositingMode=CompositingMode.SourceOver;
            var a=points[0];var b=points[points.Length-1];
            using(var p=new Pen(color,width)){
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                switch(tool){
                case MarkTool.Pen:
                    if(points.Length==1||a==b&&points.Length==2){
                        using(var fill=new SolidBrush(color))g.FillEllipse(fill,a.X-width/2,a.Y-width/2,width,width);
                    }else g.DrawLines(p,points);
                    break;
                case MarkTool.Line:g.DrawLine(p,a,b);break;
                case MarkTool.Arrow:
                    float dx=b.X-a.X,dy=b.Y-a.Y;
                    float len=(float)Math.Sqrt(dx*dx+dy*dy);
                    if(len<.1f)break;
                    float head=Math.Min(len*.78f,Math.Max(12,width*4.5f));
                    float ux=dx/len,uy=dy/len;
                    var neck=new PointF(b.X-ux*head,b.Y-uy*head);
                    // One closed, filled outline: shaft and head cannot separate during
                    // antialiasing, zoom preview, rotation, or history replay.
                    float shaft=Math.Min(width*.5f,head*.3f),halfHead=Math.Max(shaft*1.7f,head*.48f);
                    using(var path=new GraphicsPath())using(var br=new SolidBrush(color)){
                        path.AddPolygon(new[]{new PointF(a.X-uy*shaft,a.Y+ux*shaft),
                            new PointF(neck.X-uy*shaft,neck.Y+ux*shaft),
                            new PointF(neck.X-uy*halfHead,neck.Y+ux*halfHead),b,
                            new PointF(neck.X+uy*halfHead,neck.Y-ux*halfHead),
                            new PointF(neck.X+uy*shaft,neck.Y-ux*shaft),
                            new PointF(a.X+uy*shaft,a.Y-ux*shaft)});
                        g.FillPath(br,path);
                    }
                    break;
                case MarkTool.Box:
                    var box=Bounds(a,b);g.DrawRectangle(p,box.X,box.Y,box.Width,box.Height);break;
                case MarkTool.Ellipse:
                    var ellipse=Bounds(a,b);if(ellipse.Width>0&&ellipse.Height>0)g.DrawEllipse(p,ellipse);break;
                case MarkTool.Text:
                    if(text.Length>0){
                        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                        using(var font=new Font("Microsoft YaHei UI",Math.Max(12,width*4),FontStyle.Regular,GraphicsUnit.Pixel))
                        using(var brush=new SolidBrush(color))g.DrawString(text,font,brush,a);
                    }
                    break;
                }
            }
        }finally{g.Restore(state);}
    }
    public override Bitmap Apply(Bitmap image){using(var g=Graphics.FromImage(image))Draw(g);return image;}
}
internal sealed class ImageCrop : ImageEdit {
    readonly Rectangle area;
    public ImageCrop(Rectangle area){this.area=area;}
    public override Bitmap Apply(Bitmap image){
        var r=Rectangle.Intersect(area,new Rectangle(Point.Empty,image.Size));
        if(r.Width<1||r.Height<1)throw new ArgumentException("裁切范围不能为空。");
        return image.Clone(r,PixelFormat.Format32bppArgb);
    }
    public override void ApplyText(List<TextAnnotation> text,Size before,Size after){
        var r=Rectangle.Intersect(area,new Rectangle(Point.Empty,before));
        for(int i=text.Count-1;i>=0;i--){
            var t=text[i].Copy();t.ClipTo(r);t.Center=new PointF(t.Center.X-r.X,t.Center.Y-r.Y);
            text[i]=t;
        }
    }
}
internal sealed class ImageRotate : ImageEdit {
    readonly double angle;
    public ImageRotate(double angle){this.angle=angle;}
    public static Size OutputSize(Size size,double angle){
        double a=angle%360;if(a<0)a+=360;
        if(Math.Abs(a)<.0001||Math.Abs(a-180)<.0001)return size;
        if(Math.Abs(a-90)<.0001||Math.Abs(a-270)<.0001)return new Size(size.Height,size.Width);
        double rad=a*Math.PI/180,cs=Math.Abs(Math.Cos(rad)),sn=Math.Abs(Math.Sin(rad));
        return new Size((int)Math.Ceiling(size.Width*cs+size.Height*sn),(int)Math.Ceiling(size.Width*sn+size.Height*cs));
    }
    public override Bitmap Apply(Bitmap image){
        double a=angle%360;if(a<0)a+=360;
        if(Math.Abs(a)<.0001)return image;
        if(Math.Abs(a-90)<.0001||Math.Abs(a-180)<.0001||Math.Abs(a-270)<.0001){
            var result=ImageDocument.Clone(image);
            result.RotateFlip(a<91?RotateFlipType.Rotate90FlipNone:a<181?RotateFlipType.Rotate180FlipNone:RotateFlipType.Rotate270FlipNone);
            return result;
        }
        var size=OutputSize(image.Size,a);int w=size.Width,h=size.Height;
        ImageDocument.Validate(w,h);
        var output=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        try{
            using(var g=Graphics.FromImage(output)){
                g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceCopy;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.TranslateTransform(w/2f,h/2f);g.RotateTransform((float)a);
                g.DrawImage(image,new RectangleF(-image.Width/2f,-image.Height/2f,image.Width,image.Height),
                    new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel);
            }
            return output;
        }catch{output.Dispose();throw;}
    }
    public override void ApplyText(List<TextAnnotation> text,Size before,Size after){
        double r=angle*Math.PI/180,cs=Math.Cos(r),sn=Math.Sin(r);
        for(int i=0;i<text.Count;i++){
            var t=text[i].Copy();double x=t.Center.X-before.Width/2.0,y=t.Center.Y-before.Height/2.0;
            t.Center=new PointF((float)(after.Width/2.0+x*cs-y*sn),(float)(after.Height/2.0+x*sn+y*cs));
            t.Angle=(t.Angle+(float)angle)%360;text[i]=t;
        }
    }
}

// Only two long-lived full-size bitmaps. Undo/redo replay small operation objects,
// rather than storing dozens of full-screen snapshots on low-memory machines.
internal sealed class ImageDocument : IDisposable {
    readonly Bitmap original;
    Bitmap current;
    readonly List<ImageEdit> history=new List<ImageEdit>();
    List<TextAnnotation> texts=new List<TextAnnotation>();
    sealed class Checkpoint : IDisposable {
        public int Step; public Bitmap Bitmap; public List<TextAnnotation> Texts;
        public long Bytes{get{return (long)Bitmap.Width*Bitmap.Height*4;}}
        public void Dispose(){Bitmap.Dispose();}
    }
    readonly List<Checkpoint> checkpoints=new List<Checkpoint>();
    const long CheckpointBudget=64L*1024*1024;
    int cursor;
    bool disposed;
    public Bitmap Image {get{return current;}}
    public IList<TextAnnotation> Texts {get{return texts.AsReadOnly();}}
    public bool CanUndo {get{return cursor>0;}}
    public bool CanRedo {get{return cursor<history.Count;}}
    public bool Changed {get{return cursor>0;}}
    public int Revision {get;private set;}
    public ImageDocument(Bitmap source){
        Validate(source.Width,source.Height);
        original=Clone(source);
        try{current=Clone(original);}catch{original.Dispose();throw;}
    }
    public static void Validate(int w,int h){
        if(w<1||h<1||w>16384||h>16384||(long)w*h>48000000L)
            throw new ArgumentException("图片过大（最大 16384 边长、4800 万像素），请先缩小或裁切。");
    }
    public static Bitmap Clone(Bitmap source){
        Validate(source.Width,source.Height);
        var result=new Bitmap(source.Width,source.Height,PixelFormat.Format32bppArgb);
        try{
            using(var g=Graphics.FromImage(result)){
                g.CompositingMode=CompositingMode.SourceCopy;
                g.DrawImage(source,new Rectangle(Point.Empty,source.Size),new Rectangle(Point.Empty,source.Size),GraphicsUnit.Pixel);
            }
            return result;
        }catch{result.Dispose();throw;}
    }
    public void Add(ImageEdit edit){
        if(edit==null)throw new ArgumentNullException("edit");
        if(cursor>=512)throw new InvalidOperationException("本次编辑已达到 512 步，请先保存再打开继续编辑。");
        var before=current.Size;
        Bitmap next=edit.Apply(current);
        edit.ApplyText(texts,before,next.Size);
        if(next!=current){current.Dispose();current=next;}
        if(cursor<history.Count){
            history.RemoveRange(cursor,history.Count-cursor);
            for(int i=checkpoints.Count-1;i>=0;i--)if(checkpoints[i].Step>cursor){checkpoints[i].Dispose();checkpoints.RemoveAt(i);}
        }
        history.Add(edit);cursor++;Revision++;SaveCheckpoint();
    }
    public void Undo(){if(CanUndo)Replay(cursor-1);}
    public void Redo(){
        if(!CanRedo)return;
        var before=current.Size;var edit=history[cursor];var next=edit.Apply(current);
        edit.ApplyText(texts,before,next.Size);if(next!=current){current.Dispose();current=next;}
        cursor++;Revision++;
    }
    void SaveCheckpoint(){
        if(cursor%12!=0)return;
        long bytes=(long)current.Width*current.Height*4;
        if(bytes>CheckpointBudget)return;
        long used=0;foreach(var c in checkpoints)used+=c.Bytes;
        while(checkpoints.Count>0&&(checkpoints.Count>=4||used+bytes>CheckpointBudget)){
            used-=checkpoints[0].Bytes;checkpoints[0].Dispose();checkpoints.RemoveAt(0);
        }
        try{checkpoints.Add(new Checkpoint{Step=cursor,Bitmap=Clone(current),Texts=CopyTexts(texts)});}
        catch(OutOfMemoryException){} // Optional speed cache; history itself remains valid.
    }
    static List<TextAnnotation> CopyTexts(IEnumerable<TextAnnotation> source){
        var result=new List<TextAnnotation>();foreach(var t in source)result.Add(t.Copy());return result;
    }
    void Replay(int target){
        Checkpoint cp=null;foreach(var c in checkpoints)if(c.Step<=target&&(cp==null||c.Step>cp.Step))cp=c;
        Bitmap next=Clone(cp==null?original:cp.Bitmap);
        var restored=cp==null?new List<TextAnnotation>():CopyTexts(cp.Texts);
        try{
            for(int i=cp==null?0:cp.Step;i<target;i++){
                var before=next.Size;
                Bitmap changed=history[i].Apply(next);
                history[i].ApplyText(restored,before,changed.Size);
                if(changed!=next){next.Dispose();next=changed;}
            }
        }catch{next.Dispose();throw;}
        current.Dispose();current=next;texts=restored;cursor=target;Revision++;
    }
    public Bitmap RenderOutput(){
        var result=Clone(current);
        try{using(var g=Graphics.FromImage(result))foreach(var t in texts)t.Draw(g,false);return result;}
        catch{result.Dispose();throw;}
    }
    public void Dispose(){if(disposed)return;disposed=true;foreach(var c in checkpoints)c.Dispose();checkpoints.Clear();current.Dispose();original.Dispose();}
}
}
